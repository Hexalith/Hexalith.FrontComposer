#!/usr/bin/env python3
"""FrontComposer governed CI product checks (offline, integration, nightly)."""

from __future__ import annotations

import argparse
import ast
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
import importlib.util
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile


ROOT = Path(__file__).resolve().parents[1]
SOURCE_TOOLS_TESTS = "tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj"
CONTRACTS_PROJECT = "src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj"
CLI_PROJECT = "src/Hexalith.FrontComposer.Cli/Hexalith.FrontComposer.Cli.csproj"
SHELL_TESTS = "tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj"
BENCH_TESTS = "tests/Hexalith.FrontComposer.Shell.Tests.Bench/Hexalith.FrontComposer.Shell.Tests.Bench.csproj"
EVENTSTORE_ROOT = ROOT / "references/Hexalith.EventStore"
PROVIDER_TESTS_CSPROJ = (
    "references/Hexalith.EventStore/tests/"
    "Hexalith.EventStore.ProviderVerification.Tests/"
    "Hexalith.EventStore.ProviderVerification.Tests.csproj"
)
PROVIDER_APP_CSPROJ = (
    "references/Hexalith.EventStore/tests/"
    "Hexalith.EventStore.ProviderVerification/"
    "Hexalith.EventStore.ProviderVerification.csproj"
)
PYTHON_PRODUCT_SUITES = (
    "tests/eng/test_pack_release_packages.py",
    "tests/eng/test_adopter_proof.py",
    "tests/eng/test_dependency_graph.py",
    "tests/eng/test_stryker_compat.py",
    "tests/eng/test_mutation_triage.py",
    "tests/eng/test_mutation_artifact_publication.py",
    "tests/eng/test_trace_mutation_run.py",
    "tests/eng/test_validate_contract_artifacts.py",
    "tests/eng/test_validate_consumer_package_references.py",
    "tests/eng/test_apphost_dependency_modes.py",
    "tests/eng/test_check_dotnet_tools_security.py",
)
DEBUG_GATED_CLASSES = (
    "Hexalith.FrontComposer.Shell.Tests.Components.Layout.FrontComposerShellTests",
    "Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcProjectionViewOverrideHostTests",
    "Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcProjectionTemplateHostTests",
    "Hexalith.FrontComposer.Shell.Tests.Components.Rendering.FcFieldSlotHostTests",
    "Hexalith.FrontComposer.Shell.Tests.Extensions.AddFrontComposerDevModeExtensionsTests",
)


def _test_env() -> dict[str, str]:
    env = os.environ.copy()
    env["DiffEngine_Disabled"] = "true"
    return env


def _write_summary(mode: str, steps: list[str]) -> None:
    destination = ROOT / "TestResults" / mode / "summary.json"
    destination.parent.mkdir(parents=True, exist_ok=True)
    payload = {
        "mode": mode,
        "status": "passed",
        "completed_at": datetime.now(timezone.utc).isoformat(),
        "steps": steps,
    }
    destination.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")


def _resolve_aspnetcore_11_runtime() -> str:
    listing = subprocess.run(
        ["dotnet", "--list-runtimes"],
        cwd=ROOT,
        text=True,
        capture_output=True,
        check=True,
    ).stdout
    versions = []
    for line in listing.splitlines():
        match = re.fullmatch(r"Microsoft\.AspNetCore\.App\s+(11\.0\.[0-9]+)\s+\[[^\r\n]+\]\s*", line)
        if match:
            versions.append(match.group(1))
    if not versions:
        raise RuntimeError("Adopter proof requires an installed Microsoft.AspNetCore.App 11.0 runtime.")
    return versions[-1]


def _run_buffered(
    label: str,
    args: list[str],
    *,
    cwd: Path = ROOT,
    env: dict[str, str] | None = None,
) -> tuple[str, subprocess.CompletedProcess[str]]:
    result = subprocess.run(
        args,
        cwd=cwd,
        env=env,
        text=True,
        capture_output=True,
        check=False,
    )
    return label, result


def _emit_buffered_results(results: list[tuple[str, subprocess.CompletedProcess[str]]]) -> None:
    failures: list[str] = []
    for label, result in results:
        if result.stdout:
            sys.stdout.write(result.stdout)
        if result.stderr:
            sys.stderr.write(result.stderr)
        sys.stdout.flush()
        sys.stderr.flush()
        if result.returncode != 0:
            failures.append(f"{label} (exit {result.returncode})")
    if failures:
        raise RuntimeError("Parallel product check failed: " + ", ".join(failures))


def _run_cli_tool_smoke(nupkg_source: Path, package_version: str) -> None:
    with tempfile.TemporaryDirectory(prefix="fc-cli-smoke-") as scratch:
        scratch_path = Path(scratch)
        tool_home = scratch_path / "tool-home"
        fixture = scratch_path / "fixture"
        tool_home.mkdir()
        subprocess.run(["dotnet", "new", "tool-manifest", "--force", "--output", str(tool_home)], cwd=ROOT, check=True)
        subprocess.run(
            [
                "dotnet", "tool", "install", "Hexalith.FrontComposer.Cli",
                "--add-source", str(nupkg_source),
                "--version", package_version,
                "--ignore-failed-sources",
            ],
            cwd=tool_home,
            check=True,
        )
        generated_dir = fixture / "Acme.App/obj/Debug/net11.0/generated/HexalithFrontComposer"
        generated_dir.mkdir(parents=True)
        (fixture / "Acme.App/Acme.App.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk">\n'
            "  <PropertyGroup>\n"
            "    <TargetFramework>net11.0</TargetFramework>\n"
            "  </PropertyGroup>\n"
            "</Project>\n",
            encoding="utf-8",
        )
        (fixture / "Acme.App/Program.cs").write_text("services.AddFrontComposerDebugOverlay();\n", encoding="utf-8")
        (generated_dir / "Acme.Shipping.ShipmentProjection.g.razor.cs").write_text(
            "namespace Acme.Shipping { }\n",
            encoding="utf-8",
        )
        acme_csproj = str(fixture / "Acme.App/Acme.App.csproj")
        subprocess.run(["dotnet", "tool", "run", "frontcomposer", "--help"], cwd=tool_home, check=True)
        subprocess.run(
            [
                "dotnet", "tool", "run", "frontcomposer", "inspect",
                "--project", acme_csproj, "--configuration", "Debug", "--framework", "net11.0", "--format", "json",
            ],
            cwd=tool_home,
            check=True,
        )
        subprocess.run(
            [
                "dotnet", "tool", "run", "frontcomposer", "migrate",
                "--project", acme_csproj, "--from", "9.1.0", "--to", "9.2.0", "--dry-run", "--format", "json",
            ],
            cwd=tool_home,
            check=True,
        )
        subprocess.run(
            [
                "dotnet", "tool", "run", "frontcomposer", "migrate",
                "--project", acme_csproj, "--from", "9.1.0", "--to", "9.2.0", "--apply", "--format", "json",
            ],
            cwd=tool_home,
            check=True,
        )


def _python_product_tasks() -> list[tuple[str, list[str]]]:
    """Build balanced unittest commands, splitting the slowest dependency-graph suite by class."""
    dg_suite = "tests/eng/test_dependency_graph.py"
    tree = ast.parse((ROOT / dg_suite).read_text(encoding="utf-8-sig"), filename=dg_suite)
    dg_classes = [
        node.name
        for node in tree.body
        if isinstance(node, ast.ClassDef)
        and any(
            (isinstance(base, ast.Attribute) and base.attr == "TestCase")
            or (isinstance(base, ast.Name) and base.id == "TestCase")
            for base in node.bases
        )
    ]
    if len(dg_classes) < 8:
        raise RuntimeError(f"Expected >=8 TestCase classes in {dg_suite}; found {dg_classes}")

    heavy_classes = ("PolicyShapeTests", "ConsumerProjectionTests")
    tasks: list[tuple[str, list[str]]] = []
    for cls_name in heavy_classes:
        if cls_name in dg_classes:
            tasks.append((
                f"{dg_suite}::{cls_name}",
                [sys.executable, "-m", "unittest", f"tests.eng.test_dependency_graph.{cls_name}"],
            ))
    other_dg_classes = [cls_name for cls_name in dg_classes if cls_name not in heavy_classes]
    if other_dg_classes:
        tasks.append((
            f"{dg_suite}::other",
            [
                sys.executable, "-m", "unittest",
                *(f"tests.eng.test_dependency_graph.{cls_name}" for cls_name in other_dg_classes),
            ],
        ))

    priority_order = (
        "tests/eng/test_mutation_triage.py",
        "tests/eng/test_pack_release_packages.py",
        "tests/eng/test_stryker_compat.py",
    )
    remaining = [suite for suite in PYTHON_PRODUCT_SUITES if suite != dg_suite]
    ordered_remaining = [
        *[suite for suite in priority_order if suite in remaining],
        *[suite for suite in remaining if suite not in priority_order],
    ]
    for suite in ordered_remaining:
        tasks.append((suite, [sys.executable, "-m", "unittest", suite]))
    return tasks


def run_offline() -> None:
    completed: list[str] = []
    env = _test_env()

    # 1. Isolated SourceTools Performance tests first (zero concurrent CPU contention).
    subprocess.run(
        [
            "dotnet", "test", "--project", SOURCE_TOOLS_TESTS,
            "--configuration", "Release", "--no-build",
            "--filter-trait", "Category=Performance",
            "--results-directory", str(ROOT / "TestResults/offline/source-tools"),
            "--report-xunit-trx", "--report-xunit-trx-filename", "source-tools-performance.trx",
        ],
        cwd=ROOT,
        env=env,
        check=True,
    )

    # 2. Run non-Performance SourceTools.Tests concurrently with the isolated .NET tool security audit.
    with ThreadPoolExecutor(max_workers=2) as executor:
        source_tools_future = executor.submit(
            _run_buffered,
            "source-tools-default",
            [
                "dotnet", "test", "--project", SOURCE_TOOLS_TESTS,
                "--configuration", "Release", "--no-build",
                "--filter-not-trait", "Category=Performance",
                "--results-directory", str(ROOT / "TestResults/offline/source-tools"),
                "--report-xunit-trx", "--report-xunit-trx-filename", "source-tools-default.trx",
            ],
            env=env,
        )
        tool_audit_future = executor.submit(
            _run_buffered,
            "dotnet-tools-security-audit",
            [sys.executable, "eng/check_dotnet_tools_security.py", "--manifest", ".config/dotnet-tools.json", "--audit"],
        )
        _emit_buffered_results([source_tools_future.result(), tool_audit_future.result()])
    completed.append("source-tools-tests")

    # 3. Gate 1: Contracts netstandard2.0 isolation build (kept disjoint from Wave 3 docs-validation
    #    whose Prepare-DocFxReferences inspects Contracts/bin/Release/netstandard2.0/).
    subprocess.run(
        [
            "dotnet", "build", CONTRACTS_PROJECT,
            "-f", "netstandard2.0", "--configuration", "Release", "--no-restore",
        ],
        cwd=ROOT,
        check=True,
    )
    completed.append("contracts-netstandard20")

    # 4. Gates 2b and 2d concurrently: balanced product Python suites and DocFX documentation
    #    validation (-NoBuild reuses Stage 2).
    workers = min(4, os.cpu_count() or 4)
    wave_tasks: list[tuple[str, list[str]]] = [
        (
            "docs-validation",
            ["pwsh", "-NoProfile", "-NonInteractive", "-File", "eng/validate-docs.ps1", "-NoBuild"],
        ),
        *_python_product_tasks(),
    ]
    with ThreadPoolExecutor(max_workers=workers) as executor:
        futures = [
            executor.submit(_run_buffered, label, command)
            for label, command in wave_tasks
        ]
        _emit_buffered_results([future.result() for future in futures])
    completed.append("product-python-and-tool-audit")
    completed.append("docs-validation")

    # 5. Resolve authoritative published ApiCompat baseline.
    baseline = subprocess.run(
        [sys.executable, "eng/release_compatibility.py", "published-baseline"],
        cwd=ROOT,
        text=True,
        capture_output=True,
        check=True,
    ).stdout.strip()
    if not baseline:
        raise RuntimeError("Failed to resolve published package-validation baseline from eng/release_compatibility.py.")

    # 6. Unified 8-package ApiCompat pack + CLI smoke + Adopter Proof Kit + Consumer Validation.
    sys.path.insert(0, str(ROOT / "eng"))
    from release_compatibility import packable_library_projects  # noqa: PLC0415

    library_projects = [project.relative_to(ROOT).as_posix() for project in packable_library_projects(ROOT)]
    if len(library_projects) != 7:
        raise RuntimeError(f"Expected 7 packable libraries in eng/release-package-inventory.json; found {len(library_projects)}")
    candidate_sha = subprocess.run(
        ["git", "rev-parse", "HEAD"],
        cwd=ROOT,
        text=True,
        capture_output=True,
        check=True,
    ).stdout.strip()
    runtime_version = _resolve_aspnetcore_11_runtime()
    ci_package_version = "6.4.0-ci"

    with tempfile.TemporaryDirectory(prefix="fc-lib-apicompat-") as scratch:
        scratch_path = Path(scratch)
        nupkgs_validation = scratch_path / "nupkgs-validation"
        nupkgs_validation.mkdir(parents=True, exist_ok=True)
        with ThreadPoolExecutor(max_workers=2) as pack_executor:
            cli_pack_future = pack_executor.submit(
                _run_buffered,
                "pack-cli",
                [
                    "dotnet", "pack", CLI_PROJECT,
                    "--configuration", "Release", "--no-build",
                    "--output", str(nupkgs_validation),
                    f"-p:PackageVersion={ci_package_version}",
                    "-p:EnableFrontComposerPackageValidation=true",
                    f"-p:FrontComposerPackageValidationBaselineVersion={baseline}",
                    "-p:FrontComposerPackageValidationSkipBaseline=false",
                ],
            )
            plan_future = pack_executor.submit(
                _run_buffered,
                "pack-release-plan",
                [sys.executable, "scripts/pack-release-packages.py", "--plan", str(nupkgs_validation), "0.0.0-ci-test"],
            )
            for project in library_projects:
                name = Path(project).stem
                base_output = str(scratch_path / "lib-bin" / name / "bin") + os.sep
                subprocess.run(
                    [
                        "dotnet", "pack", project,
                        "--configuration", "Release", "--no-restore",
                        "--output", str(nupkgs_validation),
                        f"-p:Version={ci_package_version}",
                        f"-p:PackageVersion={ci_package_version}",
                        "-p:EnableFrontComposerPackageValidation=true",
                        f"-p:FrontComposerPackageValidationBaselineVersion={baseline}",
                        "-p:FrontComposerPackageValidationSkipBaseline=false",
                        f"-p:BaseOutputPath={base_output}",
                    ],
                    cwd=ROOT,
                    check=True,
                )
            _emit_buffered_results([cli_pack_future.result(), plan_future.result()])

        pack_spec = importlib.util.spec_from_file_location(
            "pack_release_packages",
            ROOT / "scripts/pack-release-packages.py",
        )
        if pack_spec is None or pack_spec.loader is None:
            raise RuntimeError("Failed to load scripts/pack-release-packages.py for output inventory validation.")
        pack_module = importlib.util.module_from_spec(pack_spec)
        pack_spec.loader.exec_module(pack_module)
        pack_module.validate_output_inventory(nupkgs_validation, ci_package_version)

        adopter_result = ROOT / "TestResults/offline/adopter-proof/result.json"
        adopter_result.parent.mkdir(parents=True, exist_ok=True)

        with ThreadPoolExecutor(max_workers=4) as executor:
            cli_future = executor.submit(_run_cli_tool_smoke, nupkgs_validation, ci_package_version)
            adopter_future = executor.submit(
                _run_buffered,
                "adopter-proof",
                [
                    sys.executable, "eng/adopter_proof.py",
                    "--candidate-sha", candidate_sha,
                    "--package-version", ci_package_version,
                    "--package-source", str(nupkgs_validation),
                    "--runtime-version", runtime_version,
                    "--eventstore-endpoint", "http://127.0.0.1:1",
                    "--result", str(adopter_result),
                ],
            )
            nuget_future = executor.submit(
                _run_buffered,
                "validate-nuget-packages",
                [sys.executable, "scripts/validate-nuget-packages.py", str(nupkgs_validation)],
            )
            consumer_future = executor.submit(
                _run_buffered,
                "validate-consumer-package-references",
                [sys.executable, "scripts/validate-consumer-package-references.py", str(nupkgs_validation)],
            )
            cli_future.result()
            _emit_buffered_results([adopter_future.result(), nuget_future.result(), consumer_future.result()])

    completed.append("cli-tool-smoke")
    completed.append("library-apicompat-and-adopter-proof")
    completed.append("package-and-consumer-validation")

    _write_summary("offline", completed)


def _run_eventstore_provider_verification() -> None:
    subprocess.run(
        ["dotnet", "restore", PROVIDER_TESTS_CSPROJ, "-p:Configuration=Release"],
        cwd=ROOT,
        check=True,
    )
    subprocess.run(
        ["dotnet", "build", PROVIDER_TESTS_CSPROJ, "--configuration", "Release", "--no-restore"],
        cwd=ROOT,
        check=True,
    )
    provider_test_tfm = subprocess.run(
        ["dotnet", "msbuild", PROVIDER_TESTS_CSPROJ, "-p:Configuration=Release", "-getProperty:TargetFramework", "-nologo"],
        cwd=ROOT,
        text=True,
        capture_output=True,
        check=True,
    ).stdout.strip()
    provider_app_tfm = subprocess.run(
        ["dotnet", "msbuild", PROVIDER_APP_CSPROJ, "-p:Configuration=Release", "-getProperty:TargetFramework", "-nologo"],
        cwd=ROOT,
        text=True,
        capture_output=True,
        check=True,
    ).stdout.strip()

    source_pact_dir = ROOT / "tests/Hexalith.FrontComposer.Shell.Tests/Pact"
    staged_pact_dir = EVENTSTORE_ROOT / "references/Hexalith.FrontComposer/tests/Hexalith.FrontComposer.Shell.Tests/Pact"
    staged_pact_dir.mkdir(parents=True, exist_ok=True)
    staged_files: list[Path] = []
    try:
        pact_jsons = sorted(source_pact_dir.glob("*.json"))
        if len(pact_jsons) != 6:
            raise RuntimeError(f"Expected 6 pact JSON files in {source_pact_dir}; found {len(pact_jsons)}")
        for pact_file in pact_jsons:
            destination = staged_pact_dir / pact_file.name
            shutil.copyfile(pact_file, destination)
            staged_files.append(destination)

        subprocess.run(
            [
                "dotnet",
                f"tests/Hexalith.EventStore.ProviderVerification.Tests/bin/Release/{provider_test_tfm}/Hexalith.EventStore.ProviderVerification.Tests.dll",
            ],
            cwd=EVENTSTORE_ROOT,
            check=True,
        )

        contracts_artifacts = ROOT / "artifacts/contracts"
        contracts_artifacts.mkdir(parents=True, exist_ok=True)
        provider_report = contracts_artifacts / "provider-verification.json"
        if provider_report.exists():
            provider_report.unlink()

        subprocess.run(
            [
                "dotnet",
                str(
                    EVENTSTORE_ROOT
                    / f"tests/Hexalith.EventStore.ProviderVerification/bin/Release/{provider_app_tfm}/Hexalith.EventStore.ProviderVerification.dll"
                ),
                "--verification-mode", "live-compatibility",
                "--pact-directory", str(source_pact_dir),
                "--manifest", str(source_pact_dir / "interaction-manifest.json"),
                "--provider-state-catalog", str(source_pact_dir / "provider-state-catalog.json"),
                "--report-output", str(provider_report),
            ],
            cwd=EVENTSTORE_ROOT,
            check=True,
        )
        if not provider_report.is_file() or provider_report.stat().st_size == 0:
            raise RuntimeError("Missing or empty provider-verification.json report.")
    finally:
        for staged in staged_files:
            if staged.exists():
                staged.unlink()

    subprocess.run(
        ["pwsh", "-NoProfile", "-NonInteractive", "-File", "eng/validate-contract-artifacts.ps1", "-RequireProviderVerification"],
        cwd=ROOT,
        check=True,
    )
    subprocess.run(
        ["git", "diff", "--exit-code", "--", "tests/Hexalith.FrontComposer.Shell.Tests/Pact"],
        cwd=ROOT,
        check=True,
    )


def _run_debug_gated_shell_tests(env: dict[str, str]) -> None:
    subprocess.run(
        [
            "dotnet", "build", SHELL_TESTS,
            "--configuration", "Debug", "--no-restore",
            "-p:UseHexalithProjectReferences=false",
        ],
        cwd=ROOT,
        check=True,
    )
    filter_args: list[str] = []
    for class_name in DEBUG_GATED_CLASSES:
        filter_args.extend(["--filter-class", class_name])
    subprocess.run(
        [
            "dotnet", "test", "--project", SHELL_TESTS,
            "--configuration", "Debug", "--no-build",
            *filter_args,
            "--results-directory", str(ROOT / "TestResults/integration/debug-gated"),
            "--report-xunit-trx",
        ],
        cwd=ROOT,
        env=env,
        check=True,
    )


def run_integration() -> None:
    env = _test_env()

    # Run independent EventStore provider verification concurrently with DEBUG-gated Shell tests.
    with ThreadPoolExecutor(max_workers=2) as executor:
        provider_future = executor.submit(_run_eventstore_provider_verification)
        debug_future = executor.submit(_run_debug_gated_shell_tests, env)
        provider_future.result()
        debug_future.result()

    _write_summary("integration", ["eventstore-provider-verification", "debug-gated-shell-tests"])


def run_nightly() -> None:
    completed: list[str] = []
    env = _test_env()

    # 1. Delegated Shell.Tests.Bench benchmark contract tests.
    subprocess.run(
        [
            "dotnet", "test", "--project", BENCH_TESTS,
            "--configuration", "Release", "--no-build",
            "--filter-trait", "Category=Performance",
            "--filter-method", "*BenchmarkHarnessTests*",
            "--results-directory", str(ROOT / "TestResults/nightly/bench"),
            "--report-xunit-trx", "--report-xunit-trx-filename", "benchmark-results.trx",
            "--no-artifact-post-processing",
        ],
        cwd=ROOT,
        env=env,
        check=True,
    )
    completed.append("shell-benchmark-contract-tests")

    # 2. Embedded v1 LLM benchmark contract validation and budget-gated dry run.
    (ROOT / "artifacts/benchmark").mkdir(parents=True, exist_ok=True)
    subprocess.run(
        [
            sys.executable, "eng/llm_benchmark.py", "validate-prompt-set",
            "--root", ".", "--output", "artifacts/benchmark/prompt-set.json",
        ],
        cwd=ROOT,
        check=True,
    )
    budget = subprocess.run(
        [
            sys.executable, "eng/llm_benchmark.py", "budget-status",
            "--budget", ".github/benchmark-budget.json",
            "--output", "artifacts/benchmark/budget.json",
        ],
        cwd=ROOT,
        check=False,
    )
    if budget.returncode not in (0, 2):
        raise RuntimeError(f"eng/llm_benchmark.py budget-status exited {budget.returncode}")
    run_result = subprocess.run(
        [
            sys.executable, "eng/llm_benchmark.py", "run-benchmark",
            "--root", ".", "--budget-artifact", "artifacts/benchmark/budget.json",
            "--output", "artifacts/benchmark/run-summary.json",
        ],
        cwd=ROOT,
        check=False,
    )
    if run_result.returncode not in (0, 2):
        raise RuntimeError(f"eng/llm_benchmark.py run-benchmark exited {run_result.returncode}")
    summary_file = ROOT / "artifacts/benchmark/run-summary.json"
    if not summary_file.is_file():
        raise RuntimeError("Missing required benchmark run-summary artifact: artifacts/benchmark/run-summary.json")
    completed.append("llm-benchmark-dry-run")

    _write_summary("nightly", completed)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("offline", "integration", "nightly"))
    args = parser.parse_args()
    if args.mode == "offline":
        run_offline()
    elif args.mode == "integration":
        run_integration()
    else:
        run_nightly()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
