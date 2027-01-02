"""Evaluate real AppHost edges to keep Memories source and package modes coherent."""

from __future__ import annotations

import json
from pathlib import Path
import subprocess
import tempfile
import unittest
import xml.etree.ElementTree as ET


ROOT = Path(__file__).resolve().parents[2]
APPHOST = ROOT / "src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj"
UI = ROOT / "src/Hexalith.FrontComposer.UI/Hexalith.FrontComposer.UI.csproj"
TENANTS_UI = ROOT / "references/Hexalith.Tenants/src/Hexalith.Tenants.UI/Hexalith.Tenants.UI.csproj"
PARTIES_UI = ROOT / "references/Hexalith.Parties/src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj"
EVENTSTORE_ASPIRE = "Hexalith.EventStore.Aspire"
EVENTSTORE_SOURCE_ROOT = ROOT / "references/Hexalith.EventStore"
MEMORIES_IDS = {"Hexalith.Memories.Contracts", "Hexalith.Memories.Client.Rest"}
FRONTCOMPOSER_IDS = {"Hexalith.FrontComposer.Contracts", "Hexalith.FrontComposer.Shell", "Hexalith.FrontComposer.SourceTools"}


def evaluate(project: Path, configuration: str | None, properties: dict[str, str] | None = None) -> dict:
    command = [
        "dotnet", "msbuild", str(project), "-nologo",
        "-getProperty:HexalithMemoriesFromSource,ProjectAssetsFile,RestoreUseStaticGraphEvaluation,FrontComposerCallerHookObserved,"
        "HexalithEventStoreVersion,HexalithMcpCliVersion,HexalithFrontComposerFromSource,Version",
        "-getItem:ProjectReference,PackageReference,Compile",
    ]
    if configuration is not None:
        command.append(f"-p:Configuration={configuration}")
    command.extend(f"-p:{key}={value}" for key, value in (properties or {}).items())
    result = subprocess.run(command, cwd=ROOT, capture_output=True, text=True, timeout=90)
    if result.returncode:
        raise AssertionError(f"MSBuild evaluation failed: {result.stdout}\n{result.stderr}")
    return json.loads(result.stdout)


def is_eventstore_identity(identity: str) -> bool:
    normalized = identity.casefold()
    return normalized == "hexalith.eventstore" or normalized.startswith("hexalith.eventstore.")


def module_reference(evaluation: dict, project: Path = TENANTS_UI) -> dict:
    return next(
        item for item in evaluation["Items"]["ProjectReference"]
        if Path(item["FullPath"]) == project
    )


def forwarded_properties(reference: dict) -> dict[str, str]:
    return dict(
        entry.split("=", 1)
        for entry in reference.get("AdditionalProperties", "").split(";") if entry
    )


class AppHostDependencyModeTests(unittest.TestCase):
    def test_source_build_drops_only_published_frontcomposer_web_endpoints(self) -> None:
        # Packaged SDK props put the request route in Include and the physical file in AssetFile.
        route = "_content/Hexalith.FrontComposer.Shell/css/fc-density.css"
        numbered_route = "_content/Hexalith.FrontComposer.Shell/2026/logo.svg"
        source_path = "/checkout/hexalith.frontcomposer/src/Hexalith.FrontComposer.Shell/wwwroot/css/fc-density.css"
        year_checkout = "/checkout/hexalith.frontcomposer.shell/2026/wwwroot/css/fc-density.css"
        packaged_path = "/job/cache/hexalith.frontcomposer.shell/5.0.0/staticwebassets/css/fc-density.css"
        windows_path = r"C:\Packages\HEXALITH.FRONTCOMPOSER.SHELL\5.0.0\staticwebassets\windows.js"
        other_package_path = "/job/cache/adopter.theme/1.0.0/staticwebassets/css/adopter.css"
        similar_package = "Hexalith.FrontComposerThemes"
        assets = [
            (packaged_path, "Package", "Hexalith.FrontComposer.Shell"),
            (windows_path, "Package", "HEXALITH.FRONTCOMPOSER.SHELL"),
            (source_path, "Project", "Hexalith.FrontComposer.Shell"),
            (year_checkout, "Project", "Hexalith.FrontComposer.Shell"),
            (other_package_path, "Package", similar_package),
        ]
        endpoints = [
            (route, packaged_path, "", "packaged"),
            (route, source_path, "", "source"),
            (route, source_path, "", "source-selector-variant"),
            ("windows.js", windows_path.replace("\\", "/"), "", "windows"),
            ("identified.js", "/cache/asset.js", "hExAlItH.fRoNtCoMpOsEr.Shell", "identified"),
            (numbered_route, source_path, "", "numbered-route"),
            ("year-checkout.css", year_checkout, "", "year-checkout"),
            ("adopter.css", other_package_path, similar_package, "unrelated"),
        ]
        targets = UI.with_name("DropPublishedFrontComposerAssemblies.targets")
        project = ET.Element("Project")
        items = ET.SubElement(project, "ItemGroup")
        for identity, source_type, source_id in assets:
            asset = ET.SubElement(items, "StaticWebAsset", Include=identity)
            ET.SubElement(asset, "SourceType").text = source_type
            ET.SubElement(asset, "SourceId").text = source_id
        for identity, asset, package, selectors in endpoints:
            endpoint = ET.SubElement(items, "StaticWebAssetEndpoint", Include=identity)
            ET.SubElement(endpoint, "AssetFile").text = asset
            if package:
                ET.SubElement(endpoint, "NuGetPackageId").text = package
            ET.SubElement(endpoint, "Selectors").text = selectors
        ET.SubElement(project, "Import", Project=str(targets))
        with tempfile.TemporaryDirectory(prefix="frontcomposer-static-assets-") as directory:
            probe = Path(directory) / "probe.proj"
            ET.ElementTree(project).write(probe, encoding="utf-8")
            result = subprocess.run(
                ["dotnet", "msbuild", str(probe), "-nologo", "-t:FrontComposerUiDropPublishedFrontComposerStaticWebAssets",
                 "-getItem:StaticWebAsset,StaticWebAssetEndpoint"],
                cwd=ROOT, capture_output=True, text=True, timeout=30,
            )
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        remaining = json.loads(result.stdout)["Items"]
        self.assertEqual(
            [item["Identity"] for item in remaining["StaticWebAsset"]],
            [source_path, year_checkout, other_package_path],
        )
        self.assertEqual(
            [(item["Identity"], item["AssetFile"], item.get("NuGetPackageId", ""), item["Selectors"]) for item in remaining["StaticWebAssetEndpoint"]],
            [(route, source_path, "", "source"),
             (route, source_path, "", "source-selector-variant"),
             (numbered_route, source_path, "", "numbered-route"),
             ("year-checkout.css", year_checkout, "", "year-checkout"),
             ("adopter.css", other_package_path, similar_package, "unrelated")],
        )

    def assert_restored_eventstore_version(
        self, artifacts: str, expected: str, *, expected_type: str | None = None
    ) -> None:
        resolved = set()
        for assets in Path(artifacts).rglob("project.assets.json"):
            graph = json.loads(assets.read_text())
            for library, item in graph["libraries"].items():
                if is_eventstore_identity(library.rsplit("/", 1)[0]):
                    resolved.add(library)
                    if expected_type is not None:
                        self.assertEqual(item.get("type"), expected_type, f"{assets}: {library}")
                elif expected_type == "package" and item.get("type") == "project":
                    # NuGet stores project library paths relative to the owning project, not the assets file.
                    owner = Path(graph["project"]["restore"]["projectPath"]).parent
                    project = (owner / (item.get("msbuildProject") or item["path"])).resolve()
                    self.assertFalse(project.is_relative_to(EVENTSTORE_SOURCE_ROOT.resolve()),
                                     f"{assets}: {library} resolves to EventStore source: {project}")
        self.assertTrue(resolved, "The AppHost restore must include EventStore")
        self.assertEqual({library.rsplit("/", 1)[1] for library in resolved}, {expected}, sorted(resolved))

    def test_release_restore_rejects_eventstore_project_with_renamed_package_id(self) -> None:
        selected = "1.2.3"
        with tempfile.TemporaryDirectory(prefix="frontcomposer-renamed-eventstore-") as artifacts:
            assets = Path(artifacts) / "project.assets.json"
            for field in ("msbuildProject", "path"):
                with self.subTest(field=field):
                    assets.write_text(json.dumps({
                        "project": {"restore": {"projectPath": str(APPHOST)}},
                        "libraries": {
                            f"{EVENTSTORE_ASPIRE}/{selected}": {"type": "package"},
                            "Renamed.Projection/1.0.0": {
                                "type": "project",
                                field: "../../references/Hexalith.EventStore/src/Renamed.Project.csproj",
                            },
                        },
                    }))
                    self.assert_restored_eventstore_version(artifacts, selected)
                    with self.assertRaisesRegex(AssertionError, r"Renamed\.Projection/1\.0\.0 resolves to EventStore source"):
                        self.assert_restored_eventstore_version(artifacts, selected, expected_type="package")

    def test_restore_rejects_explicit_eventstore_downgrade(self) -> None:
        with tempfile.TemporaryDirectory(prefix="frontcomposer-eventstore-downgrade-") as artifacts:
            result = subprocess.run(
                ["dotnet", "restore", str(APPHOST), "--artifacts-path", artifacts, "-p:Configuration=Release",
                 "-p:HexalithEventStoreVersion=4.2.0", "-m:1", "--nologo"],
                cwd=ROOT, capture_output=True, text=True, timeout=240,
            )
            self.assertNotEqual(result.returncode, 0)
            selected = evaluate(APPHOST, "Release")["Properties"]["HexalithEventStoreVersion"]
            self.assertIn(f"FrontComposer requires EventStore {selected}. Selected version: '4.2.0'.", result.stdout + result.stderr)

    def test_package_wrapper_keeps_standalone_pins_out_of_an_umbrella_catalog(self) -> None:
        with tempfile.TemporaryDirectory(prefix="frontcomposer-catalog-authority-") as directory:
            workspace = Path(directory)
            owner = workspace / "FrontComposer"
            owner.mkdir()
            wrapper = owner / "Directory.Packages.props"
            wrapper.write_bytes((ROOT / wrapper.name).read_bytes())
            standalone = owner / "references/Hexalith.Builds/Props/Directory.Packages.props"
            umbrella = workspace / "Hexalith.Builds/Props/Directory.Packages.props"
            versions = (
                ("HexalithCommonsVersion", "Hexalith.Commons", "3.0.10", "3.1.0"),
                ("HexalithConversationsVersion", "Hexalith.Conversations.Client", "2.6.1", "2.6.2"),
                ("HexalithPolymorphicSerializationsVersion", "Hexalith.PolymorphicSerializations", "2.0.7", "2.1.0"),
                ("HexalithMemoriesVersion", "Hexalith.Memories.Contracts", "4.6.0", "4.4.1"),
                ("HexalithTenantsVersion", "Hexalith.Tenants.Contracts", "8.2.6", "8.3.0"),
                ("HexalithPartiesVersion", "Hexalith.Parties.Contracts", "4.2.0", "4.3.0"),
                ("HexalithEventStoreVersion", "Hexalith.EventStore.Contracts", "8.0.0", "7.4.0"),
                ("HexalithMcpCliVersion", "Hexalith.McpCli.Abstractions", "6.0.6", "6.1.0"),
            )

            for catalog in (standalone, umbrella):
                project = ET.Element("Project")
                properties = ET.SubElement(project, "PropertyGroup")
                ET.SubElement(properties, "HexalithVersionsLoaded").text = "true"
                packages = ET.SubElement(project, "ItemGroup")
                for prop, identity, _, external in versions:
                    version = "8.0.0" if catalog == standalone and prop == "HexalithEventStoreVersion" else external
                    ET.SubElement(properties, prop, Condition=f"'$({prop})' == ''").text = version
                    ET.SubElement(packages, "PackageVersion", Include=identity, Version=f"$({prop})")
                catalog.parent.mkdir(parents=True)
                ET.ElementTree(project).write(catalog, encoding="utf-8")

            def evaluate_versions(*properties: str) -> dict[str, str]:
                result = subprocess.run(
                    ["dotnet", "msbuild", str(wrapper), "-nologo", "-getItem:PackageVersion", *properties],
                    cwd=ROOT, capture_output=True, text=True, timeout=30,
                )
                self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
                return {item["Identity"]: item["Version"]
                        for item in json.loads(result.stdout)["Items"]["PackageVersion"]}

            self.assertEqual(evaluate_versions(), {identity: local for _, identity, local, _ in versions})
            expected = {identity: external for _, identity, _, external in versions}
            self.assertEqual(evaluate_versions(f"-p:Hexalith1BuildPackageProps={umbrella}"), expected)
            standalone.unlink()
            self.assertEqual(evaluate_versions(), expected)

    def test_eventstore_guard_checks_the_catalog_independently_of_forwarded_versions(self) -> None:
        with tempfile.TemporaryDirectory(prefix="frontcomposer-catalog-") as directory:
            workspace = Path(directory)
            owner = workspace / "FrontComposer"
            owner.mkdir()
            for name in ("Directory.Packages.props", "Directory.Build.targets"):
                (owner / name).write_bytes((ROOT / name).read_bytes())
            probe = owner / "guard.proj"
            probe.write_text('<Project><PropertyGroup><FrontComposerRoot>true</FrontComposerRoot></PropertyGroup>'
                             '<Import Project="Directory.Packages.props"/><Import Project="Directory.Build.targets"/></Project>')

            def catalog(path: Path, version: str) -> None:
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text('<Project><PropertyGroup><HexalithEventStoreVersion Condition="false">4.2.0</HexalithEventStoreVersion>'
                                f"""<HexalithEventStoreVersion Condition="'$(HexalithEventStoreVersion)' == ''">{version}</HexalithEventStoreVersion>"""
                                "<HexalithVersionsLoaded>true</HexalithVersionsLoaded></PropertyGroup></Project>")

            def check(selected: str, allowed: bool) -> None:
                result = subprocess.run(["dotnet", "msbuild", str(probe), "-nologo",
                                         "-t:ValidateFrontComposerEventStoreVersion", f"-p:HexalithEventStoreVersion={selected}"],
                                        cwd=owner, capture_output=True, text=True, timeout=30)
                self.assertEqual(result.returncode == 0, allowed, result.stdout + result.stderr)

            sibling = workspace / "Hexalith.Builds/Props/Directory.Packages.props"
            catalog(sibling, "5.5.1")
            check("5.5.1", True)
            check("5.4.0", False)
            catalog(sibling, "5.5.2")
            check("5.5.2", True)
            check("5.5.1", False)
            catalog(sibling, "5.6.0")
            check("5.6.0", True)
            check("5.5.2", False)
            catalog(sibling, "5.7.0")
            check("5.7.0", True)
            check("5.6.0", False)
            catalog(sibling, "5.7.1")
            check("5.7.1", True)
            check("5.7.0", False)
            catalog(sibling, "5.8.0")
            check("5.8.0", True)
            check("5.7.1", False)
            catalog(sibling, "6.0.0")
            check("6.0.0", True)
            check("5.8.0", False)
            catalog(sibling, "7.0.1")
            check("7.0.1", True)
            check("6.0.0", False)
            catalog(sibling, "7.1.0")
            check("7.1.0", True)
            check("7.0.1", False)
            catalog(sibling, "7.4.0")
            check("7.4.0", True)
            check("7.1.0", False)
            catalog(sibling, "7.5.0")
            check("7.5.0", False)
            check("7.5.1", False)
            catalog(sibling, "7.5.1")
            check("7.5.1", True)
            check("7.5.0", False)
            check("7.4.0", False)
            check("7.6.0", False)
            catalog(sibling, "7.6.0")
            check("7.6.0", True)
            check("7.5.1", False)
            check("7.7.0", False)
            catalog(sibling, "7.7.0")
            check("7.7.0", True)
            check("7.6.0", False)
            check("8.0.0", False)
            catalog(sibling, "8.0.0")
            check("8.0.0", True)
            check("7.7.0", False)
            check("8.1.0", False)
            catalog(sibling, "8.1.0")
            check("8.1.0", True)
            check("8.0.0", False)
            check("8.2.0", False)
            catalog(sibling, "8.2.0")
            check("8.2.0", True)
            check("8.1.0", False)
            check("8.0.0", False)
            check("8.2.2", False)
            catalog(sibling, "8.2.2")
            check("8.2.2", True)
            check("8.2.0", False)
            check("8.1.0", False)
            check("8.0.0", False)
            for unqualified in ("8.1.0-preview.1", "8.1.0.0", "8.1.1", "8.2.0-preview.1", "8.2.0.0", "8.2.1", "8.2.2-preview.1", "8.2.2.0", "8.2.3", "8.3.0"):
                catalog(sibling, unqualified)
                check(unqualified, False)
            catalog(sibling, "8.0.1")
            check("8.0.1", False)
            catalog(sibling, "7.7.1")
            check("7.7.1", False)
            catalog(sibling, "7.6.1")
            check("7.6.1", False)
            catalog(sibling, "7.5.2")
            check("7.5.2", False)
            catalog(sibling, "6.0.1")
            check("6.0.1", False)
            sibling.write_text("<Project />")
            check("5.4.0", False)
            standalone = owner / "references/Hexalith.Builds/Props/Directory.Packages.props"
            catalog(standalone, "5.4.0")
            check("5.4.0", False)
            check("7.5.1", False)
            catalog(standalone, "7.5.1")
            check("7.5.1", False)
            catalog(standalone, "7.6.0")
            check("7.6.0", False)
            catalog(standalone, "7.7.0")
            check("7.7.0", False)
            catalog(standalone, "8.1.1")
            check("8.1.1", False)
            for unqualified in ("8.2.0-preview.1", "8.2.0.0", "8.2.1", "8.2.2-preview.1", "8.2.2.0", "8.2.3", "8.3.0"):
                catalog(standalone, unqualified)
                check(unqualified, False)
            catalog(standalone, "8.2.2")
            check("8.2.2", True)
            check("8.2.0", False)
            check("8.1.0", False)
            check("8.0.0", False)
            catalog(standalone, "8.2.0")
            check("8.2.2", False)
            check("8.2.0", True)
            check("8.1.0", False)
            check("8.0.0", False)
            catalog(standalone, "8.1.0")
            check("8.2.2", False)
            check("8.2.0", False)
            check("8.1.0", True)
            check("8.0.0", False)
            catalog(standalone, "8.0.0")
            check("8.2.2", False)
            check("8.2.0", False)
            check("8.1.0", False)
            check("7.7.0", False)
            check("7.6.0", False)
            check("7.5.1", False)
            check("5.5.1", False)
            check("5.5.2", False)
            check("5.6.0", False)
            check("5.7.0", False)
            check("5.7.1", False)
            check("5.8.0", False)
            check("7.4.0", False)
            check("7.5.0", False)
            check("8.0.0", True)
            check("7.1.0", False)
            check("7.0.1", False)
            check("6.0.0", False)
            catalog(sibling, "7.4.0")
            mixed = subprocess.run(
                ["dotnet", "msbuild", str(probe), "-nologo", "-t:ValidateFrontComposerEventStoreVersion",
                 f"-p:Hexalith1BuildPackageProps={sibling}"],
                cwd=owner, capture_output=True, text=True, timeout=30)
            self.assertNotEqual(mixed.returncode, 0)
            self.assertIn("FrontComposer requires EventStore 8.0.0. Selected version: '7.4.0'.", mixed.stdout + mixed.stderr)

            nested = owner / "references/Hexalith.Commons"
            nested.mkdir(parents=True)
            (nested / "Directory.Packages.props").write_bytes((owner / "Directory.Packages.props").read_bytes())
            nested_probe = nested / "guard.proj"
            nested_probe.write_text(
                '<Project><PropertyGroup><FrontComposerRoot>true</FrontComposerRoot></PropertyGroup>'
                '<Import Project="Directory.Packages.props"/>'
                '<Import Project="../../Directory.Build.targets"/></Project>')
            nested_result = subprocess.run(
                ["dotnet", "msbuild", str(nested_probe), "-nologo",
                 "-t:ValidateFrontComposerEventStoreVersion", "-p:HexalithEventStoreVersion=8.0.0"],
                cwd=nested, capture_output=True, text=True, timeout=30)
            self.assertEqual(nested_result.returncode, 0, nested_result.stdout + nested_result.stderr)

    def test_release_restores_only_the_selected_eventstore_version(self) -> None:
        with tempfile.TemporaryDirectory(prefix="frontcomposer-eventstore-release-") as artifacts:
            host = evaluate(APPHOST, "Release", {"ArtifactsPath": artifacts})
            selected = host["Properties"]["HexalithEventStoreVersion"]
            self.assertTrue(selected, "The Release AppHost must select an EventStore catalog version")
            packages = [item["Identity"] for item in host["Items"]["PackageReference"]
                        if is_eventstore_identity(item["Identity"])]
            self.assertEqual([package.casefold() for package in packages], [EVENTSTORE_ASPIRE.casefold()], packages)
            projects = [Path(item["FullPath"]) for item in host["Items"]["ProjectReference"]]
            self.assertEqual([project for project in projects if project.is_relative_to(EVENTSTORE_SOURCE_ROOT)
                              or is_eventstore_identity(project.stem)], [], "Release must not reference EventStore source")

            result = subprocess.run(
                ["dotnet", "restore", str(APPHOST), "--artifacts-path", artifacts, "-p:Configuration=Release", "-m:1", "--nologo"],
                cwd=ROOT, capture_output=True, text=True, timeout=240,
            )
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assert_restored_eventstore_version(artifacts, selected, expected_type="package")
            host_assets = Path(host["Properties"]["ProjectAssetsFile"])
            libraries = json.loads(host_assets.read_text())["libraries"]
            self.assertIn(f"{EVENTSTORE_ASPIRE}/{selected}".casefold(), {library.casefold() for library in libraries})

    def test_catalog_owner_is_only_referenced_by_opted_in_debug_source_verification(self) -> None:
        sample = EVENTSTORE_SOURCE_ROOT / "samples/Hexalith.EventStore.Sample/Hexalith.EventStore.Sample.csproj"
        enabled = {"FrontComposerVerification__Enabled": "true"}
        for configuration, properties, expected in [
            ("Debug", {"FrontComposerVerification__Enabled": "false"}, False),
            ("Debug", enabled, True),
            ("Debug", {**enabled, "UseHexalithProjectReferences": "false"}, False),
            ("Release", enabled, False),
        ]:
            with self.subTest(configuration=configuration, properties=properties):
                host = evaluate(APPHOST, configuration, properties)
                owners = [item for item in host["Items"]["ProjectReference"] if Path(item["FullPath"]) == sample]
                self.assertEqual(len(owners), int(expected))
                if expected:
                    selection = forwarded_properties(owners[0])
                    self.assertEqual(selection["HexalithEventStoreVersion"], host["Properties"]["HexalithEventStoreVersion"])
                    self.assertEqual(selection["HexalithEventStoreFromSource"], "true")

    def test_debug_apphost_preserves_one_source_selection_on_every_external_edge(self) -> None:
        host = evaluate(APPHOST, "Debug")
        self.assertEqual(host["Properties"]["RestoreUseStaticGraphEvaluation"], "true")
        expected = None
        for parent in (host, evaluate(UI, "Debug")):
            for reference in parent["Items"]["ProjectReference"]:
                if not Path(reference["FullPath"]).is_relative_to(ROOT / "references"):
                    continue
                properties = forwarded_properties(reference)
                if Path(reference["FullPath"]).name == "Hexalith.Builds.Tooling.csproj":
                    self.assertNotIn("HexalithEventStoreVersion", properties)
                    self.assertEqual(properties.get("HexalithCommonsFromSource"), "true")
                    self.assertEqual(Path(properties["HexalithBuildsRoot"]), ROOT / "references/Hexalith.Builds")
                    continue
                selection = {key: value for key, value in properties.items() if key != "CustomAfterMicrosoftCommonTargets"}
                self.assertNotIn("UseHexalithProjectReferences", selection)
                self.assertEqual(selection.get("HexalithCommonsFromSource"), "true")
                self.assertEqual(selection.get("HexalithEventStoreFromSource"), "true")
                self.assertEqual(Path(selection["HexalithCommonsRoot"]), ROOT / "references/Hexalith.Commons")
                self.assertEqual(selection.get("HexalithEventStoreVersion"), parent["Properties"]["HexalithEventStoreVersion"])
                if expected is None:
                    expected = selection
                self.assertEqual(selection, expected, reference["FullPath"])
        self.assertIsNotNone(expected)
        for properties in ({}, {"UseHexalithProjectReferences": "false"}):
            configuration = "Release" if not properties else "Debug"
            self.assertNotEqual(evaluate(APPHOST, configuration, properties)["Properties"]["RestoreUseStaticGraphEvaluation"], "true")

    def test_debug_tenants_edges_keep_the_root_eventstore_identity(self) -> None:
        # Tenants forwards its own EventStore version on every EventStore edge. Unless the root
        # selection reaches it, one EventStore project builds under two Versions into a shared
        # bin/obj and the AppHost-launched gateway cannot load its Contracts assembly.
        host = evaluate(APPHOST, "Debug")
        selected = host["Properties"]["HexalithEventStoreVersion"]
        self.assertTrue(selected)
        eventstore = ROOT / "references/Hexalith.EventStore"
        tenants = ROOT / "references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj"
        tenants_globals = forwarded_properties(module_reference(host, tenants))
        child = evaluate(tenants, "Debug", tenants_globals)
        self.assertEqual(child["Properties"]["HexalithEventStoreVersion"], selected)
        edges = [item for item in child["Items"]["ProjectReference"] if Path(item["FullPath"]).is_relative_to(eventstore)]
        self.assertTrue(edges)
        gateway_host = eventstore / "src/Hexalith.EventStore/Hexalith.EventStore.csproj"
        direct_globals = forwarded_properties(module_reference(host, gateway_host))
        for edge in edges:
            with self.subTest(project=Path(edge["FullPath"]).name):
                forwarded = forwarded_properties(edge)
                self.assertEqual(forwarded.get("HexalithEventStoreVersion"), selected)
                project = Path(edge["FullPath"])
                via_tenants = evaluate(project, "Debug", tenants_globals | forwarded)
                direct = evaluate(project, "Debug", direct_globals)
                self.assertEqual(via_tenants["Properties"]["Version"], selected)
                self.assertEqual(direct["Properties"]["Version"], selected)

    def test_canonical_mtls_source_is_linked_in_source_and_package_modes(self) -> None:
        platform = ROOT / "references/Hexalith.Platform"
        tooling = ROOT / "references/Hexalith.Builds/src/libraries/Hexalith.Builds.Tooling/Hexalith.Builds.Tooling.csproj"
        for configuration, properties in (("Debug", {}), ("Release", {}), ("Debug", {"UseHexalithProjectReferences": "false"})):
            with self.subTest(configuration=configuration, properties=properties):
                host = evaluate(APPHOST, configuration, properties)
                linked = {item["Link"]: Path(item["FullPath"]) for item in host["Items"]["Compile"] if item.get("Link", "").startswith("Platform/")}
                self.assertEqual(linked, {"Platform/" + name: platform / name for name in ("DaprSelfHostedMtls.cs", "DaprSelfHostedMtlsSubscriber.cs")})
                reference = module_reference(host, tooling)
                self.assertEqual(reference["IsAspireProjectResource"], "false")
                if configuration == "Debug" and not properties:
                    forwarded = forwarded_properties(reference)
                    self.assertEqual(Path(forwarded["HexalithPlatformRoot"]), platform)
                    self.assertEqual(Path(forwarded["HexalithBuildsRoot"]), ROOT / "references/Hexalith.Builds")
                    self.assertNotIn("HexalithEventStoreVersion", forwarded)

    def test_foreign_eventstore_version_stops_at_the_exact_debug_commons_boundary(self) -> None:
        host = evaluate(APPHOST, "Debug")
        properties = forwarded_properties(module_reference(host))
        properties.pop("CustomAfterMicrosoftCommonTargets", None)
        properties["Version"] = "3.128.3"
        contracts = ROOT / "references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Hexalith.EventStore.Contracts.csproj"
        commons = ROOT / "references/Hexalith.Commons/src/libraries/Hexalith.Commons.UniqueIds/Hexalith.Commons.UniqueIds.csproj"
        source = module_reference(evaluate(contracts, "Debug", properties), commons)
        self.assertIn("Version", source["GlobalPropertiesToRemove"].split(";"))
        released = module_reference(evaluate(contracts, "Release", properties), commons)
        self.assertNotIn("Version", released.get("GlobalPropertiesToRemove", "").split(";"))
        external = ROOT / "unapproved-commons"
        outside = evaluate(contracts, "Debug", properties | {"HexalithCommonsRoot": str(external)})
        outside_edge = module_reference(outside, external / "src/libraries/Hexalith.Commons.UniqueIds/Hexalith.Commons.UniqueIds.csproj")
        self.assertNotIn("Version", outside_edge.get("GlobalPropertiesToRemove", "").split(";"))

    def test_source_boundary_preserves_the_existing_after_targets_import(self) -> None:
        with tempfile.TemporaryDirectory() as root:
            marker = Path(root) / "caller.targets"
            marker.write_text("<Project><PropertyGroup><FrontComposerCallerHookObserved>true</FrontComposerCallerHookObserved></PropertyGroup></Project>")
            host = evaluate(APPHOST, "Debug", {"CustomAfterDirectoryBuildTargets": str(marker)})
            properties = forwarded_properties(module_reference(host))
            self.assertEqual(properties["FrontComposerSourceReferencesPreviousTargets"], str(marker))
            properties.pop("CustomAfterMicrosoftCommonTargets", None)
            contracts = ROOT / "references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Hexalith.EventStore.Contracts.csproj"
            child = evaluate(contracts, "Debug", properties)
            self.assertEqual(child["Properties"]["FrontComposerCallerHookObserved"], "true")

    def test_debug_solution_restores_shared_projects_with_apphost_source_selection(self) -> None:
        # The solution also restores module projects directly, into the same assets files
        # as the AppHost graph. A package-mode entry can overwrite a correct source restore.
        with tempfile.TemporaryDirectory(prefix="frontcomposer-solution-restore-") as artifacts:
            result = subprocess.run(
                ["dotnet", "restore", str(ROOT / "Hexalith.FrontComposer.slnx"), "--artifacts-path", artifacts,
                 "-p:Configuration=Debug", "-m:1", "--nologo"],
                cwd=ROOT, capture_output=True, text=True, timeout=240,
            )
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            apphost = evaluate(APPHOST, "Debug")
            host = apphost["Properties"]
            for project, expected in (
                ("Hexalith.EventStore.Contracts", {"Hexalith.Commons.UniqueIds"}),
                ("Hexalith.Tenants.Contracts", {"Hexalith.EventStore.Contracts"}),
                ("Hexalith.Tenants.UI", {"Hexalith.FrontComposer.Shell", "Hexalith.EventStore.ServiceDefaults", *MEMORIES_IDS}),
            ):
                with self.subTest(project=project):
                    path = Path(artifacts) / "obj" / project / "project.assets.json"
                    libraries = json.loads(path.read_text())["libraries"]
                    self.assertCountEqual(
                        [(name.split("/")[0], item["type"]) for name, item in libraries.items()
                         if name.split("/")[0] in expected],
                        [(name, "project") for name in expected],
                    )
                    for name in expected:
                        if is_eventstore_identity(name):
                            self.assertIn(f"{name}/{host['HexalithEventStoreVersion']}", libraries)
                    if project == "Hexalith.Tenants.Contracts":
                        self.assertIn(f"Hexalith.McpCli.Abstractions/{host['HexalithMcpCliVersion']}", libraries)

            # The UI and non-UI paths must agree on the SDK build identity.
            # Only the FrontComposer UI import belongs to that boundary.
            contracts = EVENTSTORE_SOURCE_ROOT / "src/Hexalith.EventStore.Contracts/Hexalith.EventStore.Contracts.csproj"
            client = EVENTSTORE_SOURCE_ROOT / "src/Hexalith.EventStore.Client/Hexalith.EventStore.Client.csproj"
            ui_tests = evaluate(ROOT / "tests/Hexalith.FrontComposer.UI.Tests/Hexalith.FrontComposer.UI.Tests.csproj", "Debug")
            self.assertIn("CustomAfterMicrosoftCommonTargets", forwarded_properties(module_reference(ui_tests)))
            for sdk_project in (contracts, client):
                with self.subTest(sdk=sdk_project.name):
                    forwarded = forwarded_properties(module_reference(ui_tests, sdk_project))
                    self.assertNotIn("CustomAfterMicrosoftCommonTargets", forwarded)
                    self.assertEqual(forwarded["HexalithEventStoreVersion"], host["HexalithEventStoreVersion"])

            tenants = ROOT / "references/Hexalith.Tenants/src/Hexalith.Tenants.Contracts/Hexalith.Tenants.Contracts.csproj"
            caller = Path(artifacts) / "caller.targets"
            caller.write_text("<Project />")
            ui_hook = UI.parent / "DropPublishedFrontComposerAssemblies.targets"
            for hook in (ui_hook, caller):
                with self.subTest(hook=hook.name):
                    properties = forwarded_properties(module_reference(apphost)) | {
                        "SolutionPath": ROOT / "Hexalith.FrontComposer.slnx",
                        "ArtifactsPath": artifacts,
                        "CustomAfterMicrosoftCommonTargets": hook,
                    }
                    result = subprocess.run(
                        ["dotnet", "msbuild", str(tenants), "-nologo", "-p:Configuration=Debug",
                         "-t:IncludeTransitiveProjectReferences", "-getItem:ProjectReference",
                         *[f"-p:{key}={value}" for key, value in properties.items()]],
                        cwd=ROOT, capture_output=True, text=True, timeout=90,
                    )
                    self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
                    edge = module_reference(json.loads(result.stdout), contracts)
                    removed = edge.get("GlobalPropertiesToRemove", "").split(";")
                    self.assertIn("FrontComposerRoot", removed)
                    self.assertEqual("CustomAfterMicrosoftCommonTargets" in removed, hook == ui_hook)

    def test_debug_apphost_restore_uses_source_recovery_and_unique_ids(self) -> None:
        with tempfile.TemporaryDirectory(prefix="frontcomposer-apphost-restore-") as artifacts:
            result = subprocess.run(
                ["dotnet", "restore", str(APPHOST), "--artifacts-path", artifacts,
                 "-p:Configuration=Debug", "-m:1", "--nologo"],
                cwd=ROOT, capture_output=True, text=True, timeout=240,
            )
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            cases = {
                ROOT / "references/Hexalith.Parties/src/Hexalith.Parties.Projections/Hexalith.Parties.Projections.csproj": {
                    "Hexalith.EventStore.Client", "Hexalith.EventStore.DomainService", "Hexalith.Commons.UniqueIds",
                },
                ROOT / "references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Hexalith.EventStore.Contracts.csproj": {
                    "Hexalith.Commons.UniqueIds",
                },
            }
            host = evaluate(APPHOST, "Debug")
            self.assert_restored_eventstore_version(artifacts, host["Properties"]["HexalithEventStoreVersion"])
            properties = forwarded_properties(module_reference(host)) | {"ArtifactsPath": artifacts}
            for project, required in cases.items():
                with self.subTest(project=project.name):
                    assets_path = Path(evaluate(project, "Debug", properties)["Properties"]["ProjectAssetsFile"])
                    libraries = json.loads(assets_path.read_text())["libraries"]
                    selected = [(name.split("/")[0], item["type"]) for name, item in libraries.items()
                                if name.split("/")[0] in required]
                    self.assertCountEqual(selected, [(name, "project") for name in required])
            unique_ids = ROOT / "references/Hexalith.Commons/src/libraries/Hexalith.Commons.UniqueIds/Hexalith.Commons.UniqueIds.csproj"
            self.assertTrue(Path(evaluate(unique_ids, "Debug", properties)["Properties"]["ProjectAssetsFile"]).is_file())

            # The SDK materializes this transitive edge after project evaluation.
            # Keep foreign EventStore Version out of that actual restored edge too.
            late_project = ROOT / "references/Hexalith.Tenants/src/Hexalith.Tenants.Contracts/Hexalith.Tenants.Contracts.csproj"
            late_properties = properties | {"Version": "3.128.3"}
            late = subprocess.run(
                ["dotnet", "msbuild", str(late_project), "-nologo", "-p:Configuration=Debug",
                 "-t:IncludeTransitiveProjectReferences", "-getItem:ProjectReference", *[
                     f"-p:{key}={value}" for key, value in late_properties.items()]],
                cwd=ROOT, capture_output=True, text=True, timeout=90,
            )
            self.assertEqual(late.returncode, 0, late.stdout + late.stderr)
            self.assertIn("Version", module_reference(json.loads(late.stdout), unique_ids)["GlobalPropertiesToRemove"].split(";"))

            # Promoted AppHost edges lose evaluation metadata; they must still carry the
            # root EventStore selection, or EventStore Contracts builds under a second Version.
            promoted = subprocess.run(
                ["dotnet", "msbuild", str(APPHOST), "-nologo", "-p:Configuration=Debug", f"-p:ArtifactsPath={artifacts}",
                 "-t:IncludeTransitiveProjectReferences", "-getProperty:HexalithEventStoreVersion", "-getItem:ProjectReference"],
                cwd=ROOT, capture_output=True, text=True, timeout=90,
            )
            self.assertEqual(promoted.returncode, 0, promoted.stdout + promoted.stderr)
            promoted_host = json.loads(promoted.stdout)
            contracts = ROOT / "references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Hexalith.EventStore.Contracts.csproj"
            self.assertIn(contracts, {Path(item["FullPath"]) for item in promoted_host["Items"]["ProjectReference"]})
            tooling = ROOT / "references/Hexalith.Builds/src/libraries/Hexalith.Builds.Tooling/Hexalith.Builds.Tooling.csproj"
            for reference in promoted_host["Items"]["ProjectReference"]:
                forwarded = forwarded_properties(reference)
                if Path(reference["FullPath"]) == tooling:
                    self.assertNotIn("HexalithEventStoreVersion", forwarded)
                    continue
                self.assertEqual(forwarded.get("HexalithEventStoreVersion"),
                                 promoted_host["Properties"]["HexalithEventStoreVersion"], reference["FullPath"])

            build = subprocess.run(
                ["dotnet", "build", str(APPHOST), "-c", "Debug", "-m:1", "--no-restore",
                 "--artifacts-path", artifacts, "--nologo"],
                cwd=ROOT, capture_output=True, text=True, timeout=300,
            )
            self.assertEqual(build.returncode, 0, build.stdout + build.stderr)

    def test_debug_apphost_restore_preserves_explicit_memories_packages(self) -> None:
        with tempfile.TemporaryDirectory(prefix="frontcomposer-apphost-packages-") as artifacts:
            result = subprocess.run(
                ["dotnet", "restore", str(APPHOST), "--artifacts-path", artifacts,
                 "-p:Configuration=Debug", "-p:HexalithMemoriesFromSource=false", "-m:1", "--nologo"],
                cwd=ROOT, capture_output=True, text=True, timeout=240,
            )
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            for project in (TENANTS_UI, UI):
                with self.subTest(project=project.name):
                    child = evaluate(project, "Debug", {"ArtifactsPath": artifacts,
                                                       "HexalithMemoriesFromSource": "false"})
                    libraries = json.loads(Path(child["Properties"]["ProjectAssetsFile"]).read_text())["libraries"]
                    selected = [(name.split("/")[0], item["type"]) for name, item in libraries.items()
                                if name.split("/")[0] in MEMORIES_IDS]
                    self.assertCountEqual(selected, [(name, "package") for name in MEMORIES_IDS])

    def test_debug_ui_paths_select_the_same_memories_source_projects(self) -> None:
        expected = {
            str(ROOT / f"references/Hexalith.Memories/src/{name}/{name}.csproj")
            for name in MEMORIES_IDS
        }
        assets = set()
        for parent in (APPHOST, UI, None):
            with self.subTest(parent=parent.name if parent else "standalone source restore"):
                properties = (forwarded_properties(module_reference(evaluate(parent, "Debug")))
                              if parent else {"UseHexalithProjectReferences": "true"})
                child = evaluate(TENANTS_UI, "Debug" if parent else None, properties)
                self.assertEqual(child["Properties"]["HexalithMemoriesFromSource"], "true")
                memories_projects = {
                    item["FullPath"] for item in child["Items"]["ProjectReference"]
                    if Path(item["FullPath"]).stem in MEMORIES_IDS
                }
                self.assertEqual(memories_projects, expected)
                self.assertFalse(MEMORIES_IDS.intersection(
                    item["Identity"] for item in child["Items"]["PackageReference"]
                ))
                assets.add(child["Properties"]["ProjectAssetsFile"])
        self.assertEqual(len(assets), 1, "All paths share restore outputs and must agree.")

    def assert_package_only(self, child: dict) -> None:
        self.assertTrue(MEMORIES_IDS.issubset(
            item["Identity"] for item in child["Items"]["PackageReference"]
        ))
        self.assertFalse(any(
            Path(item["FullPath"]).stem in MEMORIES_IDS
            for item in child["Items"]["ProjectReference"]
        ))

    def test_explicit_debug_package_mode_overrides_source_detection(self) -> None:
        child = evaluate(TENANTS_UI, "Debug", {"HexalithMemoriesFromSource": "false"})
        self.assert_package_only(child)

    def test_unavailable_memories_source_keeps_package_fallback(self) -> None:
        child = evaluate(TENANTS_UI, "Debug", {"HexalithMemoriesRoot": str(ROOT / "missing-memories-source")})
        self.assert_package_only(child)

    def test_default_restore_and_release_select_published_ui_dependencies(self) -> None:
        for configuration in (None, "Debug", "Release"):
            with self.subTest(configuration=configuration):
                child = evaluate(TENANTS_UI, configuration)
                self.assertEqual(child["Properties"]["HexalithFrontComposerFromSource"], "false")
                self.assertNotEqual(child["Properties"]["HexalithMemoriesFromSource"], "true")
                self.assert_package_only(child)
                packages = {item["Identity"] for item in child["Items"]["PackageReference"]}
                projects = {Path(item["FullPath"]).stem for item in child["Items"]["ProjectReference"]}
                self.assertTrue(FRONTCOMPOSER_IDS.issubset(packages))
                self.assertFalse(FRONTCOMPOSER_IDS.intersection(projects))

    def test_ui_parent_edges_preserve_explicit_memories_package_selection(self) -> None:
        for parent in (APPHOST, UI):
            for project in (TENANTS_UI, PARTIES_UI):
                with self.subTest(parent=parent.name, project=project.name):
                    edge = module_reference(evaluate(parent, "Debug", {"HexalithMemoriesFromSource": "false"}), project)
                    properties = forwarded_properties(edge)
                    self.assertEqual(properties["HexalithMemoriesFromSource"], "false")
                    child = evaluate(project, "Debug", properties)
                    self.assertEqual(child["Properties"]["HexalithMemoriesFromSource"], "false")

    def test_debug_restore_resolves_memories_in_the_selected_dependency_mode(self) -> None:
        for source_selection, library_type in (({}, "package"), ({"UseHexalithProjectReferences": "true"}, "project")):
            with self.subTest(library_type=library_type), tempfile.TemporaryDirectory(
                prefix="frontcomposer-memories-restore-"
            ) as artifacts:
                result = subprocess.run(
                    ["dotnet", "restore", str(TENANTS_UI), "--artifacts-path", artifacts, "-p:Configuration=Debug",
                     "--nologo", *[f"-p:{key}={value}" for key, value in source_selection.items()]],
                    cwd=ROOT, capture_output=True, text=True, timeout=180,
                )
                self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
                child = evaluate(TENANTS_UI, "Debug", source_selection | {"ArtifactsPath": artifacts})
                libraries = json.loads(Path(child["Properties"]["ProjectAssetsFile"]).read_text())["libraries"]
                memories = [(name.split("/")[0], item["type"]) for name, item in libraries.items()
                            if name.split("/")[0] in MEMORIES_IDS]
                self.assertCountEqual(memories, [(name, library_type) for name in MEMORIES_IDS])

    def test_release_keeps_memories_packages_and_omits_debug_build_edges(self) -> None:
        host = evaluate(APPHOST, "Release")
        self.assertFalse(any(
            Path(item["FullPath"]) == TENANTS_UI
            for item in host["Items"]["ProjectReference"]
        ))
        child = evaluate(TENANTS_UI, "Release", {"UseNuGetDeps": "true", "HexalithFrontComposerFromSource": "false"})
        self.assertNotEqual(child["Properties"]["HexalithMemoriesFromSource"], "true")
        self.assert_package_only(child)


if __name__ == "__main__":
    unittest.main()
