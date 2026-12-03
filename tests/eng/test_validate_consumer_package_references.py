"""Verify that the package-reference smoke test owns only its per-run workspace."""

import contextlib
from concurrent.futures import ThreadPoolExecutor
import importlib.util
import io
import os
from pathlib import Path
import subprocess
import sys
import tempfile
from threading import Barrier
import unittest
from unittest import mock
import zipfile


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "validate-consumer-package-references.py"
SPEC = importlib.util.spec_from_file_location("validate_consumer_package_references", SCRIPT)
VALIDATOR = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(VALIDATOR)


class ConsumerSmokeWorkspaceTests(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name).resolve()
        self.feed = self.root / "feed"
        self.feed.mkdir()
        for package_id in VALIDATOR.PACKAGE_IDS:
            with zipfile.ZipFile(self.feed / f"{package_id}.1.2.3.nupkg", "w") as package:
                package.writestr(
                    f"{package_id}.nuspec",
                    f"<package><metadata><id>{package_id}</id><version>1.2.3</version></metadata></package>",
                )

    def test_default_workspace_is_created_under_tmpdir_and_removed(self) -> None:
        temp_base = self.root / "system-temp"
        temp_base.mkdir()
        observed: set[Path] = set()

        def fake_dotnet(_args: list[str], working_directory: Path) -> None:
            workspace = working_directory.parent
            observed.add(workspace)
            self.assertEqual(temp_base, workspace.parent)
            self.assertTrue((workspace / "NuGet.Config").is_file())
            for name in ("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props"):
                self.assertEqual("<Project />\n", (workspace / name).read_text(encoding="utf-8"))

        with (
            mock.patch.dict(os.environ, {"TMPDIR": str(temp_base)}),
            mock.patch.object(tempfile, "tempdir", None),
            mock.patch.object(sys, "argv", [str(SCRIPT), str(self.feed)]),
            mock.patch.object(VALIDATOR, "run_dotnet", side_effect=fake_dotnet),
            contextlib.redirect_stdout(io.StringIO()),
        ):
            self.assertEqual(0, VALIDATOR.main())

        self.assertEqual(1, len(observed))
        self.assertEqual([], list(temp_base.iterdir()))

    def test_concurrent_runs_keep_separate_workspaces_under_the_same_parent(self) -> None:
        work_parent = self.root / "work"
        work_parent.mkdir()
        retained = work_parent / "keep.txt"
        retained.write_text("not scratch data", encoding="utf-8")
        rendezvous = Barrier(2, timeout=10)
        observed: list[tuple[Path, Path]] = []

        def fake_dotnet(args: list[str], *, cwd: Path, check: bool, env: dict[str, str]) -> None:
            self.assertTrue(check)
            self.assertEqual("dotnet", args[0])
            self.assertEqual(cwd, Path(args[2]).parent)
            cache = Path(env["NUGET_PACKAGES"])
            self.assertEqual(cwd.parent / ".nuget" / "packages", cache)
            if args[1] == "restore" and cwd.name == "contracts-only-consumer":
                observed.append((cwd.parent, cache))
                cache.mkdir(parents=True)
                marker = cache / "restore-in-progress"
                marker.touch()
                rendezvous.wait()
                self.assertTrue(marker.is_file())
                self.assertTrue(retained.is_file())

        with (
            mock.patch.object(sys, "argv", [str(SCRIPT), str(self.feed), "--work-directory", str(work_parent)]),
            mock.patch.object(subprocess, "run", side_effect=fake_dotnet),
            contextlib.redirect_stdout(io.StringIO()),
            ThreadPoolExecutor(max_workers=2) as workers,
        ):
            first = workers.submit(VALIDATOR.main)
            second = workers.submit(VALIDATOR.main)
            self.assertEqual(0, first.result(timeout=15))
            self.assertEqual(0, second.result(timeout=15))

        self.assertEqual(2, len({workspace for workspace, _ in observed}))
        self.assertEqual(2, len({cache for _, cache in observed}))
        self.assertTrue(all(workspace.parent == work_parent for workspace, _ in observed))
        self.assertEqual([retained], list(work_parent.iterdir()))
        self.assertEqual("not scratch data", retained.read_text(encoding="utf-8"))

    def test_failed_build_removes_only_the_owned_workspace(self) -> None:
        work_parent = self.root / "work"
        work_parent.mkdir()
        retained = work_parent / "keep.txt"
        retained.touch()
        observed: list[Path] = []
        operations: list[str] = []

        def failing_dotnet(args: list[str], *, cwd: Path, check: bool, env: dict[str, str]) -> None:
            operation = args[1]
            operations.append(operation)
            workspace = cwd.parent
            observed.append(workspace)
            cache = Path(env["NUGET_PACKAGES"])
            if operation == "restore":
                cache.mkdir(parents=True)
                return

            self.assertTrue(cache.is_dir())
            (workspace / "build-scratch").mkdir()
            raise subprocess.CalledProcessError(2, args)

        with (
            mock.patch.object(sys, "argv", [str(SCRIPT), str(self.feed), "--work-directory", str(work_parent)]),
            mock.patch.object(subprocess, "run", side_effect=failing_dotnet),
            self.assertRaises(subprocess.CalledProcessError),
        ):
            VALIDATOR.main()

        self.assertEqual(["restore", "build"], operations)
        self.assertEqual(1, len(set(observed)))
        self.assertFalse(observed[0].exists())
        self.assertEqual([retained], list(work_parent.iterdir()))


if __name__ == "__main__":
    unittest.main()
