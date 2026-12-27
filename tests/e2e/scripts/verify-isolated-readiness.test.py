import importlib.util
import contextlib
import hashlib
from email.message import Message
import io
import signal
import subprocess
import sys
import time
import json
import os
from pathlib import Path
import tempfile
import threading
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("readiness", Path(__file__).resolve().parents[3] / "eng/verify-isolated-readiness.py")
readiness = importlib.util.module_from_spec(spec)
spec.loader.exec_module(readiness)


class ReadinessSafetyTests(unittest.TestCase):
    def setUp(self):
        # Synthetic orchestration starts from an explicit shell-independent baseline.
        # Individual refusal tests still add each inherited override deliberately.
        environment = {key: os.environ[key] for key in ("PATH", "HOME", "TMPDIR", "TEMP", "TMP", "LANG", "LC_ALL", "USER", "LOGNAME")
                       if key in os.environ}
        baseline = patch.dict(os.environ, environment, clear=True)
        baseline.start()
        self.addCleanup(baseline.stop)

    def health(self, maintenance):
        names = ["self", "dapr-sidecar", "dapr-actor-placement", "dapr-statestore", "dapr-pubsub", "dapr-configstore",
                 "dapr-app-channel-token", "jwt-contract", "route-catalog", "projection-delivery-writer-protocol", "projection-delivery-unresolved-conflict"]
        return {"status": "Unhealthy" if maintenance else "Healthy", "results": {
            name: {"status": "Unhealthy" if maintenance and name == readiness.MARKER else "Healthy"} for name in names}}

    def configuration(self):
        return {"owner": "a" * 32, "instance": "c" * 32, "daprVersion": "1.18.7", "ports": {"redis": 41001, "placement": 41002, "scheduler": 41003, "daprHttp": 41004, "catalog": 41005},
                "images": {"redis": "sha256:expected"}}

    def container(self):
        config = self.configuration()
        return {"Id": "owned-id", "Name": "/" + readiness.container_name(config, "redis"), "Image": "sha256:expected",
                "Config": {"Labels": {readiness.LABEL: config["owner"]}},
                "HostConfig": {"PortBindings": {"6379/tcp": [{"HostIp": "127.0.0.1", "HostPort": "41001"}]}}}

    def test_navigation_diagnostics_redact_private_credentials(self):
        with tempfile.TemporaryDirectory() as root:
            path = Path(root) / "navigation.log"
            with self.assertRaises(RuntimeError):
                readiness.invoke([sys.executable, "-c", "import sys; print('private-test-secret'); sys.exit(1)"],
                                 log=path, redactions=("private-test-secret",))
            self.assertNotIn("private-test-secret", path.read_text())
            self.assertIn("[redacted]", path.read_text())

    def test_full_command_selection_is_explicit_and_default_command_is_gateway(self):
        for arguments, expected in [([], ()), (["--topology", "gateway"], ()), (["--topology", "full"], ("full",))]:
            with self.subTest(arguments=arguments), patch.object(sys, "argv", ["verify-isolated-readiness.py", *arguments]), \
                    patch.object(readiness, "run") as run:
                self.assertEqual(readiness.main(), 0)
                run.assert_called_once_with(*expected)

    def test_full_owned_start_preserves_fixed_callback_ports_and_cleans_on_failure(self):
        with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}):
            host = {"appHostPath": str(readiness.APPHOST), "appHostPid": 123}
            running = False
            calls = []
            def invoke(args, **kwargs):
                nonlocal running
                calls.append(args)
                if args[1] == "start":
                    running = True
                    return json.dumps(host).encode()
                if args[1] == "stop":
                    running = False
                return b""
            with patch.object(readiness, "processes", side_effect=lambda env: [host] if running else []), \
                    patch.object(readiness, "invoke", side_effect=invoke), patch.object(readiness, "prepare_instance"), \
                    patch.object(readiness, "cleanup_runtime_phase"), self.assertRaises(readiness.VerificationCancelled):
                with readiness.owned_apphost(Path(root), {"FrontComposerVerification__Topology": "full", "FrontComposerVerification__Maintenance": "false"}, applications=readiness.FULL_APPLICATIONS, isolated=False):
                    raise readiness.VerificationCancelled("navigation cancelled")
            self.assertNotIn("--isolated", calls[0])
            waited = [call[2] for call in calls if call[1] == "wait"]
            self.assertTrue(set(readiness.FULL_APPLICATIONS) <= set(waited))
            self.assertNotIn("verification-catalog", waited)
            self.assertFalse(running)
            self.assertEqual(calls[-1][1], "stop")

    def test_topology_selection_defaults_to_gateway_and_maintenance_never_starts_full_writers(self):
        self.assertEqual(readiness.selected_applications({}, False), ("eventstore", "counter-web"))
        self.assertEqual(readiness.selected_applications({"topology": "full"}, True), ("eventstore",))
        self.assertEqual(readiness.selected_applications({"topology": "full"}, False), readiness.FULL_APPLICATIONS)
        self.assertEqual(len(readiness.FULL_APPLICATIONS), 10)

    def test_full_components_scope_only_the_ordinary_infrastructure_consumers(self):
        def invoke(arguments, **kwargs):
            return b"1.18.7" if arguments[0].endswith("daprd") else b'[{"Id":"sha256:test-image"}]'
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "invoke", side_effect=invoke), \
                patch.object(readiness, "container_present", return_value=False):
            directory = Path(root)
            config = readiness.create_configuration(directory, "full")
            self.assertEqual(readiness.load_configuration(directory)["topology"], "full")
            for name, expected in {"statestore": {"eventstore", "eventstore-admin", "tenants", "parties"},
                                   "pubsub": {"eventstore", "tenants", "parties"}, "configstore": {"eventstore"}}.items():
                component = json.loads((directory / "components" / (name + ".yaml")).read_text())
                self.assertEqual(set(component["scopes"]), expected)
                self.assertEqual(component["spec"]["metadata"][0]["value"], "127.0.0.1:" + str(config["ports"]["redis"]))
            for name in readiness.ACCESS_CONTROL_FILES:
                access = (directory / name).read_text()
                self.assertIn(str(directory / "runtime/nr.db"), access)
                self.assertNotIn('connectionString: "nr.db"', access)
            self.assertEqual(list((directory / "empty").iterdir()), [])

    def test_full_identity_name_changes_per_launch_without_default_gateway_change(self):
        config = {**self.configuration(), "topology": "full"}
        first = readiness.identity_name(config)
        self.assertNotEqual(first, readiness.identity_name({**config, "instance": "d" * 32}))
        self.assertEqual(readiness.identity_name(self.configuration()), "fc-verify-" + config["owner"] + "-identity")

    def test_native_orphan_keeps_owned_recovery_configuration(self):
        for option in ("separate", "equals"):
            with self.subTest(option=option), tempfile.TemporaryDirectory() as root:
                proc = Path(root) / "proc"
                entry = proc / "12345"
                entry.mkdir(parents=True)
                entry.joinpath("exe").symlink_to(readiness.NATIVE_RUNTIME)
                entry.joinpath("comm").write_text("daprd\n")
                private = Path(root) / "private"
                private.mkdir()
                arguments = [str(readiness.NATIVE_RUNTIME), "--app-id", "tenants"]
                arguments += ["--config", str(private / "accesscontrol.yaml")] if option == "separate" else ["--config=" + str(private / "accesscontrol.yaml")]
                entry.joinpath("cmdline").write_bytes("\0".join(arguments).encode())
                with self.assertRaisesRegex(RuntimeError, "native sidecar still references"):
                    readiness.require_native_process_absence(private, proc)
                entry.joinpath("cmdline").write_bytes((str(readiness.NATIVE_RUNTIME) + "\0--config\0/unrelated/accesscontrol.yaml").encode())
                readiness.require_native_process_absence(private, proc)

    def test_native_cleanup_waits_for_owned_child_exit_before_proving_absence(self):
        with tempfile.TemporaryDirectory() as root:
            proc = Path(root) / "proc"
            entry = proc / "12345"
            entry.mkdir(parents=True)
            entry.joinpath("exe").symlink_to(readiness.NATIVE_RUNTIME)
            entry.joinpath("comm").write_text("daprd\n")
            private = Path(root) / "private"
            entry.joinpath("cmdline").write_bytes((str(readiness.NATIVE_RUNTIME) + "\0--resources-path=" + str(private / "components")).encode())
            with patch.object(readiness.time, "sleep", side_effect=lambda delay: entry.joinpath("cmdline").write_bytes(b"")) as sleep:
                readiness.require_native_process_absence(private, proc, wait_seconds=1)
            sleep.assert_called_once()

    def test_native_inventory_failure_cannot_prove_cleanup(self):
        with tempfile.TemporaryDirectory() as root:
            with self.assertRaisesRegex(RuntimeError, "absence cannot be verified"):
                readiness.require_native_process_absence(Path(root), Path(root) / "missing-proc")

    def test_native_inventory_ignores_unrelated_hidden_executables_but_refuses_hidden_daprd(self):
        with tempfile.TemporaryDirectory() as root:
            proc = Path(root) / "proc"
            entry = proc / "12345"
            entry.mkdir(parents=True)
            entry.joinpath("comm").write_text("systemd\n")
            entry.joinpath("cmdline").write_bytes(b"/usr/lib/systemd/systemd\0--user")
            with patch.object(Path, "readlink", side_effect=PermissionError("hidden")):
                readiness.require_native_process_absence(Path(root) / "private", proc)
                entry.joinpath("comm").write_text("daprd\n")
                entry.joinpath("cmdline").write_bytes((str(readiness.NATIVE_RUNTIME) + "\0--config\0" + root + "/private/accesscontrol.yaml").encode())
                with self.assertRaisesRegex(RuntimeError, "ownership could not be checked"):
                    readiness.require_native_process_absence(Path(root) / "private", proc)

    def test_identity_cleanup_refuses_changed_owner_or_persistent_realm_storage(self):
        config = {**self.configuration(), "topology": "full"}
        base = {"Id": "owned-identity", "Name": "/" + readiness.identity_name(config),
                "Config": {"Labels": {readiness.LABEL: config["owner"], readiness.INSTANCE_LABEL: config["instance"]}}, "Mounts": []}
        for changed in ({**base, "Config": {"Labels": {readiness.LABEL: config["owner"], readiness.INSTANCE_LABEL: "different"}}},
                        {**base, "Mounts": [{"Destination": "/opt/keycloak/data", "Type": "volume"}]}):
            with self.subTest(changed=changed), patch.object(readiness, "load_configuration", return_value=config), \
                    patch.object(readiness, "processes", return_value=[]), patch.object(readiness, "container_present", return_value=True), \
                    patch.object(readiness, "invoke", return_value=json.dumps([changed]).encode()) as invoke, self.assertRaises(RuntimeError):
                readiness.cleanup_runtime_phase(Path("/private"), {})
            self.assertFalse(any(call.args[0][1] == "rm" for call in invoke.call_args_list))

    def test_cleanup_observes_only_owned_session_container_drain_before_native_absence(self):
        config = {**self.configuration(), "topology": "full"}
        with tempfile.TemporaryDirectory() as root:
            directory = Path(root)
            (directory / "mtls").mkdir()
            with patch.object(readiness, "load_configuration", return_value=config), \
                    patch.object(readiness, "processes", return_value=[]), \
                    patch.object(readiness, "container_present", return_value=False), \
                    patch.object(readiness, "invoke", side_effect=[b"owned-draining-container", b""]) as invoke, \
                    patch.object(readiness.time, "sleep") as sleep, \
                    patch.object(readiness, "require_native_process_absence") as native:
                readiness.cleanup_runtime_phase(directory, {})
                sleep.assert_called_once()
                native.assert_called_once_with(directory, wait_seconds=15)
                for call in invoke.call_args_list:
                    self.assertIn("label=" + readiness.LABEL + "=" + config["owner"], call.args[0])
                    self.assertIn("label=" + readiness.INSTANCE_LABEL + "=" + config["instance"], call.args[0])
                    self.assertNotIn("rm", call.args[0])

    def test_mtls_paths_refuse_substitution_before_deleting_issuer_files(self):
        config = {**self.configuration(), "topology": "full"}
        with tempfile.TemporaryDirectory() as root:
            directory = Path(root)
            readiness.private_file(directory / "mtls-plane.json", json.dumps({"owner": config["owner"], "instance": config["instance"],
                "runDirectory": str(directory / "not-the-canonical-run"), "certificateDirectory": str(directory / "outside")}))
            with self.assertRaisesRegex(RuntimeError, "cleanup paths changed"):
                readiness.read_mtls_paths(directory, config)
            self.assertTrue((directory / "mtls-plane.json").exists())

    def test_cleanup_retains_issuer_and_run_files_until_native_absence_is_proven(self):
        for orphan in (True, False):
            with self.subTest(orphan=orphan), tempfile.TemporaryDirectory() as root:
                directory = Path(root) / "private"
                directory.mkdir(mode=0o700)
                (directory / "mtls").mkdir(mode=0o700)
                run = Path(root) / "hexalith-dapr" / ("d" * 32)
                run.mkdir(parents=True, mode=0o700)
                issuer = directory / "mtls" / ("dapr-credentials-" + hashlib.sha256(str(run).encode()).hexdigest().upper()[:32])
                issuer.mkdir(mode=0o700)
                key = issuer / "issuer.key"
                key.write_text("private-test-key")
                (run / "scheduler").mkdir()
                sibling = run.parent / ("e" * 32)
                sibling.mkdir()
                (sibling / "unrelated").touch()
                config = {**self.configuration(), "topology": "full"}
                state = directory / "mtls-plane.json"
                readiness.private_file(state, json.dumps({"owner": config["owner"], "instance": config["instance"],
                    "runDirectory": str(run), "certificateDirectory": str(issuer)}))
                with patch.object(readiness, "load_configuration", return_value=config), \
                        patch.object(readiness, "processes", return_value=[]), \
                        patch.object(readiness, "container_present", return_value=False), \
                        patch.object(readiness, "invoke", return_value=b""), \
                        patch.object(readiness.tempfile, "gettempdir", return_value=root), \
                        patch.object(readiness, "require_native_process_absence", side_effect=RuntimeError("native orphan") if orphan else None) as native:
                    if orphan:
                        with self.assertRaisesRegex(RuntimeError, "native orphan"):
                            readiness.cleanup_runtime_phase(directory, {})
                        self.assertTrue(key.exists())
                        self.assertTrue(run.exists())
                        self.assertTrue(state.exists())
                    else:
                        readiness.cleanup_runtime_phase(directory, {})
                        self.assertFalse(issuer.exists())
                        self.assertFalse(run.exists())
                        self.assertFalse(state.exists())
                    native.assert_called_once_with(directory, wait_seconds=15)
                    self.assertTrue((sibling / "unrelated").exists())

    def test_native_sidecar_requires_exact_runtime_issuer_and_both_sdk_listeners(self):
        gateway = {"environment": {"DAPR_HTTP_PORT": "42001", "DAPR_GRPC_PORT": "42002"}}
        peer = {"DAPR_TRUST_ANCHORS": "test-ca", "DAPR_CERT_CHAIN": "test-chain", "DAPR_CERT_KEY": "test-key",
                "NAMESPACE": "default", "DAPR_CONTROLPLANE_NAMESPACE": "default", "DAPR_CONTROLPLANE_TRUST_DOMAIN": "localhost"}
        sidecar = {"displayName": "eventstore-dapr-cli", "state": "Running", "properties": {"executable.path": str(readiness.NATIVE_RUNTIME)},
                   "environment": peer, "urls": [{"name": "http", "url": "http://localhost:42001"}, {"name": "grpc", "url": "http://localhost:42002"}]}
        self.assertEqual(readiness.correlate_sidecar(gateway, sidecar, native=True), "http://localhost:42001")
        for key in peer:
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                readiness.correlate_sidecar(gateway, {**sidecar, "environment": {**peer, key: ""}}, native=True)
        for variable in gateway["environment"]:
            with self.subTest(variable=variable), self.assertRaises(RuntimeError):
                readiness.correlate_sidecar({"environment": {**gateway["environment"], variable: "3500"}}, sidecar, native=True)
        with self.assertRaises(RuntimeError):
            readiness.correlate_sidecar(gateway, {**sidecar, "properties": {"executable.path": "/unowned/daprd"}}, native=True)

    def test_native_channel_uses_owned_processes_and_rejects_missing_mismatched_or_ambiguous_secrets(self):
        for fault in (None, "missing-application", "missing-sidecar", "mismatch", "wrong-config", "duplicate"):
            with self.subTest(fault=fault), tempfile.TemporaryDirectory() as root:
                private = Path(root) / "private"
                private.mkdir(mode=0o700)
                proc = Path(root) / "proc"
                binary = readiness.ROOT / "references/Hexalith.Tenants/src/Hexalith.Tenants/bin/Debug/net11.0/Hexalith.Tenants"
                app = proc / "12345"
                peer = proc / "12346"
                for entry, executable in ((app, binary), (peer, readiness.NATIVE_RUNTIME)):
                    entry.mkdir(parents=True)
                    entry.joinpath("exe").symlink_to(executable)
                app.joinpath("cmdline").write_bytes(str(binary).encode())
                app.joinpath("environ").write_bytes(b"DAPR_HTTP_PORT=42001\0" + (b"" if fault == "missing-application" else b"APP_API_TOKEN=private-test-channel"))
                config = str(private / "accesscontrol.yaml") if fault != "wrong-config" else "/unrelated/accesscontrol.yaml"
                peer.joinpath("cmdline").write_bytes("\0".join([str(readiness.NATIVE_RUNTIME), "--app-id", "tenants", "--dapr-http-port", "42001", "--config", config]).encode())
                peer.joinpath("environ").write_bytes(b"" if fault == "missing-sidecar" else b"APP_API_TOKEN=" + (b"different" if fault == "mismatch" else b"private-test-channel"))
                if fault == "duplicate":
                    duplicate = proc / "12347"
                    duplicate.mkdir()
                    duplicate.joinpath("exe").symlink_to(binary)
                    duplicate.joinpath("cmdline").write_bytes(app.joinpath("cmdline").read_bytes())
                    duplicate.joinpath("environ").write_bytes(app.joinpath("environ").read_bytes())
                application = {"environment": {"DAPR_HTTP_PORT": "42001", "APP_API_TOKEN": "<secret-reference>"}}
                if fault is None:
                    readiness.require_native_channel(private, application, "tenants", proc)
                else:
                    with self.assertRaises(RuntimeError) as failure:
                        readiness.require_native_channel(private, application, "tenants", proc)
                    self.assertNotIn("private-test-channel", str(failure.exception))

    def test_catalog_gate_observes_normal_derived_registration_without_seeding_state(self):
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "resource", return_value={}), \
                patch.object(readiness, "correlate_sidecar", return_value="http://localhost:12345"), \
                patch.object(readiness.time, "sleep") as sleep, patch.object(readiness, "request", side_effect=[
                    (204, None), (204, None), (200, ["list-tenants"]), (200, ["get-global-administrators"])]) as request:
            readiness.wait_for_query_catalog(Path(root) / "private", {})
            sleep.assert_called_once()
            self.assertEqual(len(json.loads((Path(root) / "query-catalog-readiness.json").read_text())), 2)
            self.assertTrue(all(len(call.args) == 1 and call.kwargs.get("method") is None for call in request.call_args_list))

    def projection_headers(self, version="s:1", **changes):
        values = {"X-Hexalith-Query-Provenance": "ProjectionBacked", "X-Hexalith-Projection-Lifecycle": "Current",
                  "X-Hexalith-Is-Stale": "false", "X-Hexalith-Projection-Version": version}
        values.update(changes)
        headers = Message()
        for key, value in values.items():
            if value is not None: headers[key] = value
        return headers

    def test_membership_rejects_stale_degraded_ambiguous_and_mixed_version_pages(self):
        self.assertEqual(readiness.projection_version(self.projection_headers()), "s:1")
        for change in ({"X-Hexalith-Is-Stale": "true"}, {"X-Hexalith-Is-Degraded": "true"},
                       {"X-Hexalith-Projection-Lifecycle": "Unknown"}, {"X-Hexalith-Projection-Version": ""},
                       {"X-Hexalith-Query-Provenance": "HandlerComputed"}):
            with self.subTest(change=change), self.assertRaises(RuntimeError):
                readiness.projection_version(self.projection_headers(**change))
        duplicate = self.projection_headers()
        duplicate["X-Hexalith-Projection-Version"] = "s:1"
        with self.assertRaises(RuntimeError): readiness.projection_version(duplicate)
        with patch.object(readiness, "request", side_effect=[
                (200, {"items": [{"userId": "subject"}], "hasMore": True, "cursor": "next"}, self.projection_headers()),
                (200, {"items": [], "hasMore": False}, self.projection_headers("s:2"))]), self.assertRaises(RuntimeError):
            readiness.administrator_membership("http://localhost:12345", "test-token", "subject", time.monotonic() + 5)

    @contextlib.contextmanager
    def bootstrap_fixture(self, root, *, keys=None, projection_status=204, dispatch_failure=False, status="Completed"):
        directory = Path(root) / "private"
        directory.mkdir()
        config = {**self.configuration(), "topology": "full"}
        (Path(root) / "maintenance-result.json").write_text(json.dumps({"owner": config["owner"],
            "backupVerifiedNoDomainOrControlData": True, "verifiedBackupKeyCount": 1, "neverPublishedInfrastructureStreams": 1}))
        subject = "private-test-subject"
        token = "header." + readiness.base64.urlsafe_b64encode(json.dumps({"sub": subject}).encode()).decode().rstrip("=") + ".signature"
        message = "01M00000000000000000000001"
        correlation = "01M00000000000000000000002"
        responses = [(projection_status, None), RuntimeError("ambiguous delivery") if dispatch_failure else (202, {"correlationId": correlation}), (200, {"status": status})]
        application = {"displayName": "tenants", "state": "Running", "healthStatus": "Healthy",
                       "environment": {"Tenants__BootstrapGlobalAdminEnabled": "false"}, "urls": [{"url": "http://localhost:12345"}]}
        with contextlib.ExitStack() as stack:
            for name, value in (("load_configuration", config), ("resource", application), ("authenticate_administrator", token),
                                ("invoke", b"b" * 40), ("redis", json.dumps(keys or [])), ("correlate_sidecar", "http://localhost:12345")):
                stack.enter_context(patch.object(readiness, name, return_value=value))
            stack.enter_context(patch.object(readiness, "verify_activated_source"))
            stack.enter_context(patch.object(readiness, "new_ulid", side_effect=[message, correlation]))
            requests = stack.enter_context(patch.object(readiness, "request", side_effect=responses))
            membership = stack.enter_context(patch.object(readiness, "administrator_membership", side_effect=[(False, None), (True, "s:1")]))
            yield directory, {"eventstore": "http://localhost:12345", "tenants-api": "https://localhost:12346"}, requests, membership, subject

    def test_bootstrap_requires_matching_pristine_backup_counts(self):
        for keys, streams in [(0, 0), (0, 1), (2, 2), (False, 0), (0, False)]:
            with self.subTest(keys=keys, streams=streams), tempfile.TemporaryDirectory() as root, self.bootstrap_fixture(root) as fixture:
                directory, endpoints, requests, _, _ = fixture
                path = Path(root) / "maintenance-result.json"
                path.write_text(json.dumps({**json.loads(path.read_text()), "verifiedBackupKeyCount": keys,
                    "neverPublishedInfrastructureStreams": streams}))
                if type(keys) is int and type(streams) is int and keys == streams == 0:
                    readiness.ensure_administrator_membership(directory, {}, endpoints)
                else:
                    with self.assertRaisesRegex(RuntimeError, "unverified or historical"):
                        readiness.ensure_administrator_membership(directory, {}, endpoints)
                    self.assertFalse(any(call.args[0].endswith("/api/v1/commands") for call in requests.call_args_list))

    def test_bootstrap_refuses_history_existing_projection_and_retained_attempts(self):
        for fault in ("history", "projection", "retained"):
            with self.subTest(fault=fault), tempfile.TemporaryDirectory() as root, self.bootstrap_fixture(root,
                    keys=["native-history"] if fault == "history" else [], projection_status=200 if fault == "projection" else 204) as fixture:
                directory, endpoints, requests, _, _ = fixture
                if fault == "retained": (Path(root) / "bootstrap-result.json").write_text('{"messageId":"retained"}')
                with self.assertRaises(RuntimeError): readiness.ensure_administrator_membership(directory, {}, endpoints)
                self.assertFalse(any(call.args[0].endswith("/api/v1/commands") for call in requests.call_args_list))

    def test_bootstrap_binds_actual_subject_once_and_requires_completed_fresh_membership(self):
        with tempfile.TemporaryDirectory() as root, self.bootstrap_fixture(root) as fixture:
            directory, endpoints, requests, membership, subject = fixture
            readiness.ensure_administrator_membership(directory, {}, endpoints)
            dispatches = [call for call in requests.call_args_list if call.args[0].endswith("/api/v1/commands")]
            self.assertEqual(len(dispatches), 1)
            self.assertEqual(dispatches[0].args[1]["tenant"], "platform:global-administrators")
            self.assertEqual(dispatches[0].args[1]["domain"], "global-administrators")
            self.assertEqual(dispatches[0].args[1]["aggregateId"], "global-administrators")
            self.assertEqual(dispatches[0].args[1]["commandType"], "BootstrapGlobalAdmin")
            self.assertEqual(dispatches[0].args[1]["payload"], {"UserId": subject})
            self.assertEqual(dispatches[0].kwargs.get("extra_headers"), {"X-Hexalith-Scope": "platform:global-administrators"})
            record = json.loads((Path(root) / "bootstrap-result.json").read_text())
            status_calls = [call for call in requests.call_args_list if "/api/v1/commands/status/" in call.args[0]]
            self.assertEqual(len(status_calls), 1)
            self.assertEqual(status_calls[0].args[0], endpoints["eventstore"] + "/api/v1/commands/status/" + record["messageId"])
            self.assertEqual(status_calls[0].kwargs.get("extra_headers"), {"X-Hexalith-Scope": "platform:global-administrators"})
            self.assertEqual(record["terminalStatus"], "Completed")
            self.assertTrue(record["membershipVerified"])
            self.assertEqual(record["projectionVersion"], "s:1")
            self.assertEqual(membership.call_count, 2)
            self.assertNotIn(subject, json.dumps(record))
            self.assertNotIn("signature", json.dumps(record))

    def test_bootstrap_preserves_ambiguous_or_failed_handles_and_never_redispatches(self):
        for failure in ("delivery", "status"):
            with self.subTest(failure=failure), tempfile.TemporaryDirectory() as root, self.bootstrap_fixture(root,
                    dispatch_failure=failure == "delivery", status="PublishFailed") as fixture:
                directory, endpoints, requests, _, _ = fixture
                with self.assertRaises(RuntimeError): readiness.ensure_administrator_membership(directory, {}, endpoints)
                record = json.loads((Path(root) / "bootstrap-result.json").read_text())
                self.assertTrue(record["messageId"])
                self.assertTrue(record["correlationId"])
                with self.assertRaisesRegex(RuntimeError, "prohibit automatic redispatch"):
                    readiness.ensure_administrator_membership(directory, {}, endpoints)
                self.assertEqual(sum(call.args[0].endswith("/api/v1/commands") for call in requests.call_args_list), 1)

    def test_retained_bootstrap_status_and_membership_failures_capture_bounded_diagnostics(self):
        for phase in ("status-rejected", "status-transport", "status-timeout", "membership-failure", "membership-timeout"):
            with self.subTest(phase=phase), tempfile.TemporaryDirectory() as root, self.bootstrap_fixture(root) as fixture:
                directory, endpoints, requests, membership, subject = fixture
                correlation = "01M00000000000000000000002"
                token = readiness.authenticate_administrator(directory, {})
                status = RuntimeError("transport failure") if phase == "status-transport" else (
                    200, {"status": "Rejected" if phase == "status-rejected" else "Processing" if phase == "status-timeout" else "Completed"})
                requests.side_effect = [(204, None), (202, {"correlationId": correlation}), status,
                                        (500, {"detail": token + " " + subject})]
                if phase == "membership-failure": membership.side_effect = [(False, None), RuntimeError("membership failure")]
                elif phase == "membership-timeout": membership.side_effect = [(False, None), (False, None)]
                logs = []
                def capture(arguments, **kwargs):
                    if arguments[:2] == ["aspire", "logs"]:
                        self.assertEqual(arguments[arguments.index("--tail") + 1], "150")
                        self.assertEqual(kwargs["timeout"], 10)
                        readiness.write_diagnostics(kwargs["log"], (token + " " + subject).encode(), kwargs["redactions"])
                        logs.append(arguments[2])
                    return b"b" * 40
                clock = patch.object(readiness.time, "monotonic", side_effect=[0, 0, 0, 0, 61]) if phase.endswith("timeout") else contextlib.nullcontext()
                with patch.object(readiness, "invoke", side_effect=capture), patch.object(readiness.time, "sleep"), clock:
                    with self.assertRaises(RuntimeError): readiness.ensure_administrator_membership(directory, {}, endpoints)
                record = json.loads((Path(root) / "bootstrap-result.json").read_text())
                self.assertEqual(record["messageId"], "01M00000000000000000000001")
                self.assertEqual(record["correlationId"], correlation)
                status_calls = [call for call in requests.call_args_list if "/api/v1/commands/status/" in call.args[0]]
                self.assertEqual(len(status_calls), 2)
                for status_call in status_calls:
                    self.assertEqual(status_call.args[0], endpoints["eventstore"] + "/api/v1/commands/status/" + record["messageId"])
                    self.assertEqual(status_call.kwargs.get("extra_headers"), {"X-Hexalith-Scope": "platform:global-administrators"})
                self.assertEqual(record["phase"], "membership-verification" if phase.startswith("membership") else "status-verification")
                self.assertEqual(len(logs), 5)
                for path in Path(root).glob("bootstrap-*"):
                    content = path.read_text()
                    self.assertNotIn(token, content)
                    self.assertNotIn(subject, content)
                with self.assertRaisesRegex(RuntimeError, "prohibit automatic redispatch"):
                    readiness.ensure_administrator_membership(directory, {}, endpoints)
                self.assertEqual(sum(call.args[0].endswith("/api/v1/commands") for call in requests.call_args_list), 1)

    def test_retained_bootstrap_cancellation_during_status_or_membership_does_not_capture_or_redispatch(self):
        for phase in ("status", "membership"):
            with self.subTest(phase=phase), tempfile.TemporaryDirectory() as root, self.bootstrap_fixture(root) as fixture:
                directory, endpoints, requests, membership, _ = fixture
                correlation = "01M00000000000000000000002"
                requests.side_effect = [(204, None), (202, {"correlationId": correlation}),
                                        readiness.VerificationCancelled("cancelled") if phase == "status" else (200, {"status": "Completed"})]
                if phase == "membership": membership.side_effect = [(False, None), readiness.VerificationCancelled("cancelled")]
                with patch.object(readiness, "capture_bootstrap_failure") as capture:
                    with self.assertRaises(readiness.VerificationCancelled): readiness.ensure_administrator_membership(directory, {}, endpoints)
                    capture.assert_not_called()
                record = json.loads((Path(root) / "bootstrap-result.json").read_text())
                self.assertEqual(record["correlationId"], correlation)
                with self.assertRaisesRegex(RuntimeError, "prohibit automatic redispatch"):
                    readiness.ensure_administrator_membership(directory, {}, endpoints)
                self.assertEqual(sum(call.args[0].endswith("/api/v1/commands") for call in requests.call_args_list), 1)

    def test_input_identity_includes_and_refuses_dirty_transitive_polymorphic_source(self):
        dirty = False
        def invoke(arguments, **kwargs):
            if arguments[-1] == "HEAD":
                return (b"b742b1b7a496ac72d6961ca6db5213d3df42d234" if "Hexalith.Platform" in arguments[2] else b"b" * 40)
            if arguments[-1] == "--porcelain":
                return b" M source.cs" if dirty and "Hexalith.PolymorphicSerializations" in arguments[2] else b""
            return b""
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "NATIVE_RUNTIME", Path(root) / "daprd"), \
                patch.object(readiness, "invoke", side_effect=invoke):
            readiness.NATIVE_RUNTIME.write_bytes(b"synthetic-native-runtime")
            inputs = readiness.source_inputs()
            self.assertIn("Hexalith.PolymorphicSerializations", inputs["sources"])
            self.assertIn("Hexalith.AI.Tools", inputs["sources"])
            self.assertIn("references/Hexalith.AI.Tools/hexalith-state-instructions.md", inputs["inputSha256"])
            self.assertFalse(any("SKILL.md" in path for path in inputs["inputSha256"]))
            dirty = True
            with self.assertRaisesRegex(RuntimeError, "selected source is dirty"):
                readiness.source_inputs()

    @contextlib.contextmanager
    def source_input_git_fixture(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory) / "root"
            root.mkdir()
            subprocess.run(["git", "init", "--quiet", str(root)], check=True)
            (root / ".gitignore").write_text("*.user\n*.rsp\n**/obj/\n**/bin/\n*.scratch\n")
            host = root / "src/AppHost/AppHost.csproj"
            for path in (host, root / "src/Shell/Shell.csproj", root / "eng/verify-isolated-readiness.py",
                         root / "eng/FrontComposer.SourceReferences.targets", root / "eng/verify-apphost-invalid-bearer.sh",
                         root / "eng/run-epic9-live-proof.sh", root / "tests/e2e/specs/full-topology-readiness.spec.ts",
                         *[root / "references/Hexalith.AI.Tools" / name for name in
                           ("hexalith-llm-instructions.md", "hexalith-state-instructions.md", "hexalith-git-instructions.md")]):
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("fixture input\n")
            for name in ("Builds", "Commons", "EventStore", "Tenants", "Parties", "Memories", "Platform", "PolymorphicSerializations", "AI.Tools"):
                (root / "references" / ("Hexalith." + name)).mkdir(parents=True, exist_ok=True)
            subprocess.run(["git", "add", "."], cwd=root, check=True)
            subprocess.run(["git", "-c", "user.name=Fixture", "-c", "user.email=fixture@example.com", "-c", "commit.gpgsign=false",
                            "commit", "--quiet", "-m", "fixture"], cwd=root, check=True)
            native = Path(directory) / "daprd"
            native.write_bytes(b"fixture native")
            def invoke(arguments, **kwargs):
                if "ls-files" in arguments or arguments[:2] == ["git", "diff"]:
                    return subprocess.run(arguments, cwd=root, capture_output=True, check=True).stdout
                if arguments[-1] == "HEAD":
                    return b"b742b1b7a496ac72d6961ca6db5213d3df42d234" if "Hexalith.Platform" in str(arguments) else b"b" * 40
                return b""
            with patch.object(readiness, "ROOT", root), patch.object(readiness, "APPHOST", host), \
                    patch.object(readiness, "NATIVE_RUNTIME", native), patch.object(readiness, "invoke", side_effect=invoke):
                yield root

    def test_input_identity_covers_nonignored_untracked_source_and_configuration(self):
        with self.source_input_git_fixture() as root:
            baseline = readiness.source_inputs()
            for relative in ("src/Shell/New.cs", "src/Shell/Extra.props", "samples/Extra.json"):
                with self.subTest(path=relative):
                    path = root / relative
                    path.parent.mkdir(parents=True, exist_ok=True)
                    path.write_text("new build input\n")
                    self.assertNotEqual(readiness.source_inputs(), baseline)
                    with self.assertRaisesRegex(RuntimeError, "inputs changed"):
                        readiness.verify_source_inputs(baseline)
                    added = readiness.source_inputs()
                    path.write_text("edited build input\n")
                    with self.assertRaisesRegex(RuntimeError, "inputs changed"):
                        readiness.verify_source_inputs(added)
                    path.unlink()
                    with self.assertRaisesRegex(RuntimeError, "inputs changed"):
                        readiness.verify_source_inputs(added)
                    self.assertEqual(readiness.source_inputs(), baseline)
            for relative in ("src/Shell/obj/generated.cs", "src/Shell/bin/temporary.json", "src/Shell/local.scratch"):
                path = root / relative
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("ignored generated/scratch input\n")
            self.assertEqual(readiness.source_inputs(), baseline)

    def test_restore_configuration_case_variants_and_tracked_changes_refuse_recheck(self):
        for relative in ("nuget.config", "NuGet.Config", "NuGet.config"):
            with self.subTest(path=relative), self.source_input_git_fixture() as root:
                baseline = readiness.source_inputs()
                path = root / relative
                path.write_text("<configuration />\n")
                self.assertIn(relative, readiness.source_inputs()["untrackedInputSha256"])
                with self.assertRaisesRegex(RuntimeError, "inputs changed"): readiness.verify_source_inputs(baseline)
                path.unlink()
                self.assertEqual(readiness.source_inputs(), baseline)
                path.write_text("<configuration />\n")
                subprocess.run(["git", "add", "--", relative], cwd=root, check=True)
                subprocess.run(["git", "-c", "user.name=Fixture", "-c", "user.email=fixture@example.com", "-c", "commit.gpgsign=false",
                                "commit", "--quiet", "-m", "fixture"], cwd=root, check=True)
                tracked = readiness.source_inputs()
                path.write_text('<configuration><packageSources><clear /></packageSources></configuration>\n')
                with self.assertRaisesRegex(RuntimeError, "inputs changed"): readiness.verify_source_inputs(tracked)
                path.unlink()
                with self.assertRaisesRegex(RuntimeError, "inputs changed"): readiness.verify_source_inputs(tracked)

    def test_full_mode_requires_procfs_before_artifacts_and_configuration(self):
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "PROC_ROOT", Path(root) / "missing-proc"), \
                patch.object(readiness.tempfile, "mkdtemp") as artifacts, patch.object(readiness, "create_configuration") as configure:
            with self.assertRaisesRegex(RuntimeError, "procfs process metadata"): readiness.run("full")
            artifacts.assert_not_called()
            configure.assert_not_called()
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "PROC_ROOT", Path(root) / "missing-proc"), \
                patch.object(readiness.tempfile, "mkdtemp", return_value=root), \
                patch.object(readiness, "create_configuration", side_effect=RuntimeError("gateway configuration reached")) as configure:
            with self.assertRaisesRegex(RuntimeError, "gateway configuration reached"): readiness.run()
            configure.assert_called_once()

    def test_oversized_http_error_is_bounded_and_closed(self):
        class Body(io.BytesIO):
            def read(self, size=-1):
                self.requested_size = size
                return super().read(size)
        body = Body(b"x" * (1024 * 1024 + 2))
        failure = readiness.urllib.error.HTTPError("http://localhost:12345", 500, "failure", Message(), body)
        with patch.object(readiness.urllib.request, "build_opener") as opener:
            opener.return_value.open.side_effect = failure
            with self.assertRaisesRegex(RuntimeError, "bounded contract"): readiness.request("http://localhost:12345")
        self.assertEqual(body.requested_size, 1024 * 1024 + 1)
        self.assertTrue(body.closed)

    def test_request_forwards_extra_headers_and_preserves_bearer_authorization(self):
        captured = {}
        class Response:
            status = 200
            headers = Message()
            def __enter__(self): return self
            def __exit__(self, *args): return False
            def read(self, size=-1): return b'{"status":"Completed"}'
        def open_request(req, timeout=None):
            captured["headers"] = dict(req.header_items())
            return Response()
        with patch.object(readiness.urllib.request, "build_opener") as opener:
            opener.return_value.open.side_effect = open_request
            code, payload = readiness.request(
                "http://localhost:12345/api/v1/commands/status/01M00000000000000000000001",
                data={"ok": True},
                token="test-token",
                extra_headers={
                    "X-Hexalith-Scope": "platform:global-administrators",
                    "authorization": "Bearer spoofed-lower",
                    "Authorization": "Bearer spoofed-title",
                    "content-type": "text/plain",
                    "Content-Type": "text/html",
                },
            )
        self.assertEqual((code, payload), (200, {"status": "Completed"}))
        self.assertEqual(captured["headers"].get("X-hexalith-scope"), "platform:global-administrators")
        self.assertEqual(captured["headers"].get("Authorization"), "Bearer test-token")
        self.assertEqual(captured["headers"].get("Content-type"), "application/json")

    def test_input_identity_refuses_ignored_automatic_configuration(self):
        for relative in ("src/Shell/Shell.csproj.user", "Directory.Build.rsp", "src/Shell/MSBuild.rsp",
                         "references/Hexalith.Commons/Core.csproj.user"):
            with self.subTest(path=relative), self.source_input_git_fixture() as root:
                path = root / relative
                path.write_text("automatic build input\n")
                with self.assertRaisesRegex(RuntimeError, "ignored automatic"):
                    readiness.source_inputs()
                diagnostics = root / "diagnostics"
                diagnostics.mkdir()
                with patch.object(readiness.tempfile, "mkdtemp", return_value=str(diagnostics)), \
                        patch.object(readiness, "create_configuration") as configure, patch.object(readiness, "owned_apphost") as start:
                    with self.assertRaisesRegex(RuntimeError, "ignored automatic"):
                        readiness.run("full")
                    configure.assert_not_called()
                    start.assert_not_called()
                self.assertFalse((diagnostics / "private").exists())

    def test_full_input_identity_refuses_any_selected_source_or_input_change(self):
        expected = {"root": "a" * 40, "sources": {"Hexalith.EventStore": "b" * 40}, "inputSha256": {"Program.cs": "c" * 64}}
        with patch.object(readiness, "source_inputs", return_value=expected):
            readiness.verify_source_inputs(expected)
        for changed in ({**expected, "root": "d" * 40}, {**expected, "sources": {}}, {**expected, "inputSha256": {}}):
            with self.subTest(changed=changed), patch.object(readiness, "source_inputs", return_value=changed), self.assertRaises(RuntimeError):
                readiness.verify_source_inputs(expected)

    def test_api_and_bffs_have_no_state_or_pubsub_access(self):
        self.assertEqual(len(readiness.FULL_SIDECARS), 9)
        for name in ("tenants-api", "tenants-ui", "frontcomposer-ui"):
            self.assertEqual(readiness.FULL_SIDECARS[name], set())

    def test_api_receiver_admits_only_two_bff_callers_and_six_get_routes(self):
        directory = readiness.ROOT / "src/Hexalith.FrontComposer.AppHost/DaprComponents"
        access = (directory / "accesscontrol.tenants-api.yaml").read_text()
        callers = access.split("      - appId: ")
        self.assertEqual(len(callers), 3)
        self.assertIn("defaultAction: deny", callers[0])
        for section, caller in zip(callers[1:], ("tenants-ui", "frontcomposer-ui")):
            self.assertTrue(section.startswith(caller + "\n"))
            paths = [line.split("name: ", 1)[1] for line in section.splitlines() if "- name: " in line]
            self.assertEqual(paths, ["/api/tenants", "/api/tenants/*", "/api/tenants/**/users", "/api/tenants/**/audit",
                                     "/api/users/**/tenants", "/api/global-administrators"])
            self.assertEqual(section.count("httpVerb: ['GET']"), 6)
            self.assertEqual(section.count("action: allow"), 6)
        for name in ("tenants-ui", "frontcomposer-ui"):
            receiver = (directory / ("accesscontrol." + name + ".yaml")).read_text()
            self.assertIn("defaultAction: deny", receiver)
            self.assertNotIn("policies:", receiver)
            self.assertNotIn("operations:", receiver)

    def test_api_health_uses_observed_json_contract_without_accepting_degraded(self):
        readiness.validate_application_health("tenants-api", "/ready", 200, {"status": "Healthy", "results": {"eventstore-gateway": {"status": "Healthy"}}})
        for code, body in [(200, "Healthy"), (503, {"status": "Healthy"}), (200, {"status": "Degraded"}),
                           (200, {"status": "Healthy", "results": {"eventstore-gateway": {"status": "Degraded"}}}),
                           (200, {"status": "Healthy", "results": {}})]:
            with self.subTest(code=code, body=body), self.assertRaises(RuntimeError):
                readiness.validate_application_health("tenants-api", "/ready", code, body)

    def test_membership_lookup_sends_global_administrators_platform_scope(self):
        with patch.object(readiness, "request", side_effect=[
                (200, {"items": [], "hasMore": True, "cursor": "page-2"}, self.projection_headers("s:1")),
                (200, {"items": [{"userId": "subject"}], "hasMore": False}, self.projection_headers("s:1"))]) as req:
            found, version = readiness.administrator_membership("https://localhost:12346", "test-token", "subject", time.monotonic() + 5)
        self.assertEqual((found, version), (True, "s:1"))
        self.assertEqual(req.call_count, 2)
        for call in req.call_args_list:
            self.assertEqual(call.kwargs.get("extra_headers"), {"X-Hexalith-Scope": "platform:global-administrators"})

    def test_diagnose_admin_path_uses_ad27_platform_scopes(self):
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "require_navigation_composition"), \
                patch.object(readiness, "authenticate_administrator", return_value="private-test-token"), \
                patch.object(readiness, "resource", return_value={"urls": [{"url": "https://localhost:12347"}]}), \
                patch.object(readiness, "request", side_effect=[
                    (200, {"success": True}),
                    (200, []),
                    (200, {"items": [], "hasMore": False})]) as req:
            readiness.diagnose_admin_path(Path(root) / "private", {}, {
                "eventstore": "https://localhost:12345", "tenants-api": "https://localhost:12346"})
            report = json.loads((Path(root) / "admin-path.json").read_text())
        self.assertEqual(report["eventStoreQuery"], {"httpStatus": 200, "success": True, "failureCategory": None})
        self.assertEqual(report["adminHttpStatus"], 200)
        self.assertEqual(report["membershipHttpStatus"], 200)
        query_call, admin_call, membership_call = req.call_args_list
        self.assertEqual(query_call.args[0], "https://localhost:12345/api/v1/queries")
        self.assertEqual(query_call.args[1]["tenant"], "platform:tenants")
        self.assertEqual(query_call.args[1]["domain"], "tenants")
        self.assertEqual(query_call.args[1]["aggregateId"], "index")
        self.assertEqual(query_call.args[1]["queryType"], "list-tenants")
        self.assertEqual(query_call.kwargs.get("extra_headers"), {"X-Hexalith-Scope": "platform:tenants"})
        self.assertEqual(admin_call.args[0], "https://localhost:12347/api/v1/admin/tenants")
        self.assertEqual(membership_call.args[0], "https://localhost:12346/api/global-administrators?pageSize=100")
        self.assertEqual(membership_call.kwargs.get("extra_headers"), {"X-Hexalith-Scope": "platform:global-administrators"})

    def test_api_boundaries_send_tenants_platform_scope(self):
        responses = [
            (200, {"items": [], "hasMore": False}), (401, {}), (401, {}), (403, {}), (403, {}),
            (200, {"items": [], "hasMore": False}), (401, {}), (401, {}), (403, {}), (403, {}),
            (403, {}), (403, {}), (403, {}),
        ]
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "require_navigation_composition"), \
                patch.object(readiness, "authenticate_administrator", return_value="private-test-token"), \
                patch.object(readiness, "resource", return_value={}), \
                patch.object(readiness, "correlate_sidecar", return_value="http://localhost:12345"), \
                patch.object(readiness, "request", side_effect=responses) as req:
            readiness.verify_api_boundaries(Path(root) / "private", {}, {})
        tenant_calls = [call for call in req.call_args_list if call.args[0].endswith("/api/tenants")]
        self.assertEqual(len(tenant_calls), 9)
        for call in tenant_calls:
            self.assertEqual(call.kwargs.get("extra_headers"), {"X-Hexalith-Scope": "platform:tenants"})
        health_calls = [call for call in req.call_args_list if call.args[0].endswith("/health")]
        self.assertEqual(len(health_calls), 2)
        for call in health_calls:
            self.assertIsNone(call.kwargs.get("extra_headers"))

    def test_keycloak_realm_admin_user_satisfies_eventstore_6_ad27_claims(self):
        realm = json.loads((readiness.ROOT / "src/Hexalith.FrontComposer.AppHost/KeycloakRealms/hexalith-realm.json").read_text())
        for user in realm["users"]:
            attributes = user.get("attributes", {})
            self.assertNotIn("system", attributes.get("tenants", []))
            self.assertNotIn("system", attributes.get("current-tenant", []))
        admin = next(user for user in realm["users"] if user["username"] == "admin-user")
        attributes = admin["attributes"]
        self.assertEqual(attributes["tenants"], ["tenant-a", "tenant-b"])
        self.assertEqual(attributes["current-tenant"], ["tenant-a"])
        self.assertEqual(attributes["global_admin"], ["true"])
        permissions = attributes["permissions"]
        self.assertEqual(len(permissions), len(set(permissions)))
        for required in ("command:submit", "command:replay", "command:query",
                         "global-administrators:bootstrap", "global-administrators:read", "tenants:read"):
            self.assertEqual(permissions.count(required), 1)

    def test_api_boundary_failure_keeps_navigation_unreached(self):
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "require_navigation_composition"), \
                patch.object(readiness, "authenticate_administrator", return_value="private-test-token"), \
                patch.object(readiness, "resource", return_value={}), \
                patch.object(readiness, "correlate_sidecar", return_value="http://localhost:12345"), \
                patch.object(readiness, "request", side_effect=[(200, {"items": [], "hasMore": False}), (200, {})]):
            with self.assertRaisesRegex(RuntimeError, "missing-bearer"):
                readiness.verify_api_boundaries(Path(root) / "private", {}, {})
            evidence = json.loads((Path(root) / "api-boundaries.json").read_text())
            self.assertEqual(evidence[-1], {"caller": "tenants-ui", "check": "missing-bearer", "status": 200, "expectedStatus": 401})
            self.assertNotIn("private-test-token", json.dumps(evidence))

    def test_owned_realm_loss_has_a_controlled_operation_diagnostic(self):
        with patch.object(readiness, "invoke", side_effect=RuntimeError("private-test-secret")), self.assertRaisesRegex(RuntimeError, "Owned Keycloak container inspection failed") as failure:
            readiness.read_owned_realm("owned-id", self.configuration())
        self.assertNotIn("private-test-secret", str(failure.exception))

    def test_inherited_shared_or_ambiguous_paths_are_refused_before_configuration(self):
        for key in ("DAPR_RESOURCES_PATH", "Dapr:PlacementHostAddress", "ConnectionStrings__Redis", "services__tenants__http__0",
                    "EventStore__Projections__WorkersEnabled", "Authentication__JwtBearer__Authority", "EnableKeycloak",
                    "KeycloakPersistent", "FrontComposerUi__OpenIdConnect__Enabled", "FrontComposerVerification__Topology",
                    "Memories__Endpoint", "MemoriesSearch__Enabled", "Tenants__BootstrapGlobalAdminUserId",
                    "Version", "AssemblyVersion", "MinVerVersionOverride", "CustomAfterDirectoryBuildTargets",
                    "CustomBeforeMicrosoftCommonTargets", "DirectoryBuildPropsPath", "HexalithSourceMappingMode",
                    "HEXALITH_SOURCE_MAPPING_HASH", "FrontComposerSourceReferencesPreviousTargets", "DOTNET_STARTUP_HOOKS",
                    "RestoreConfigFile", "RestoreSources", "ImportDirectoryBuildProps"):
            with self.subTest(key=key), patch.dict(os.environ, {key: "private-test-secret"}), \
                    patch.object(readiness.tempfile, "mkdtemp") as artifacts, \
                    patch.object(readiness, "create_configuration") as create, self.assertRaises(RuntimeError) as failure:
                readiness.run("full")
            artifacts.assert_not_called()
            create.assert_not_called()
            self.assertNotIn("private-test-secret", str(failure.exception))

    def test_full_application_requires_exact_membership_healthy_state_and_ordinary_workers(self):
        healthy = {"displayName": "tenants", "state": "Running", "healthStatus": "Healthy", "environment": {"Tenants__BootstrapGlobalAdminEnabled": "false"},
                   "urls": [{"url": "http://localhost:12345"}]}
        self.assertEqual(readiness.validate_application(healthy, "tenants"), "http://localhost:12345")
        for key, value in [("displayName", "other"), ("state", "Waiting"), ("healthStatus", "Unhealthy"),
                           ("environment", {readiness.WORKERS: "false"})]:
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                readiness.validate_application({**healthy, key: value}, "tenants")

    def test_disposable_parties_refuses_enabled_or_dormant_external_memories_routes(self):
        environment = {"Parties__MemoriesSearch__Enabled": "false", **{
            "Parties__MemoriesSearch__" + key: "" for key in ("Endpoint", "TenantId", "CaseId", "ApiToken")}}
        item = {"displayName": "parties", "state": "Running", "healthStatus": "Healthy", "environment": environment,
                "urls": [{"url": "http://localhost:12345"}]}
        readiness.validate_application(item, "parties")
        for key, value in [("Enabled", "true"), ("Endpoint", "http://memories-server/"), ("TenantId", "shared"), ("CaseId", "shared")]:
            with self.subTest(key=key), self.assertRaises(RuntimeError):
                readiness.validate_application({**item, "environment": {**environment, "Parties__MemoriesSearch__" + key: value}}, "parties")
        with self.assertRaises(RuntimeError):
            readiness.validate_application({**item, "environment": {}}, "parties")

    def test_full_topology_refuses_missing_or_unhealthy_application(self):
        marker = {"schemaVersion": 1, "writerProtocolVersion": 2, "cutoverCommit": "b" * 40, "activatedAt": "now"}
        for missing in readiness.FULL_APPLICATIONS:
            current = [None]
            def resource(name, env):
                if name == missing:
                    raise RuntimeError("Ambiguous Aspire resource identity.")
                if name.endswith("-dapr-cli"):
                    return {"displayName": name, "state": "Running", "properties": {"executable.path": "/bin/dapr"},
                            "urls": [{"name": "http", "url": "http://localhost:12345"}, {"name": "grpc", "url": "http://localhost:12346"}]}
                current[0] = name
                environment = {"DAPR_HTTP_PORT": "12345", "DAPR_GRPC_PORT": "12346"}
                if name == "tenants": environment["Tenants__BootstrapGlobalAdminEnabled"] = "false"
                if name == "parties":
                    environment.update({"Parties__MemoriesSearch__Enabled": "false", **{
                        "Parties__MemoriesSearch__" + key: "" for key in ("Endpoint", "TenantId", "CaseId", "ApiToken")}})
                return {"displayName": name, "state": "Running", "healthStatus": "Healthy",
                        "environment": environment,
                        "urls": [{"url": "http://localhost:12345"}, {"url": "https://localhost:12347"}]}
            def request(url):
                if url.endswith("/v1.0/metadata"):
                    name = last[0]
                    return 200, {"id": name, "components": [{"name": item} for item in readiness.FULL_SIDECARS[name]]}
                if current[0] == "sample":
                    return 200, "alive" if url.endswith("/alive") else "healthy"
                entries = {"self": {"status": "Healthy"}}
                if current[0] == "tenants-api":
                    entries["eventstore-gateway"] = {"status": "Healthy"}
                return 200, {"status": "Healthy", "results": entries}
            last = [None]
            def correlated(item, sidecar, name, **kwargs):
                last[0] = name
                return "http://localhost:12345"
            with self.subTest(missing=missing), patch.object(readiness, "load_configuration", return_value={"topology": "full"}), \
                    patch.object(readiness, "redis", return_value=json.dumps(marker)), patch.object(readiness, "verify_source_commit"), \
                    patch.object(readiness, "verify_gateway"), patch.object(readiness, "require_native_channel"), patch.object(readiness, "resource", side_effect=resource), \
                    patch.object(readiness, "correlate_sidecar", side_effect=correlated), patch.object(readiness, "request", side_effect=request), \
                    patch.object(Path, "write_text"), self.assertRaises(RuntimeError):
                readiness.verify_full_topology(Path("/private"), {"FrontComposerVerification__Maintenance": "false"}, "b" * 40)

    def test_selected_sample_uses_its_documented_health_and_liveness_contract(self):
        readiness.validate_application_health("sample", "/health", 200, "healthy")
        readiness.validate_application_health("sample", "/alive", 200, "alive")
        for path, code, body in [("/health", 503, "healthy"), ("/health", 200, "Healthy"),
                                 ("/alive", 200, "healthy"), ("/alive", 404, {})]:
            with self.subTest(path=path, code=code), self.assertRaises(RuntimeError):
                readiness.validate_application_health("sample", path, code, body)
        for name in ("eventstore-admin", "tenants", "parties"):
            readiness.validate_application_health(name, "/ready", 200, {"status": "Healthy", "results": {}})
            for body in ("healthy", {"status": "Degraded"}, {"status": "Healthy", "results": {"dependency": {"status": "Unhealthy"}}}):
                with self.subTest(name=name, body=body), self.assertRaises(RuntimeError):
                    readiness.validate_application_health(name, "/ready", 200, body)

    def test_missing_api_or_bff_composition_refuses_navigation_before_credentials(self):
        for missing in ("tenants-api", "tenants-api-dapr-cli", "tenants-ui-dapr-cli", "frontcomposer-ui-dapr-cli"):
            resources = [{"displayName": name} for name in ("tenants-api", "tenants-api-dapr-cli", "tenants-ui-dapr-cli", "frontcomposer-ui-dapr-cli") if name != missing]
            with self.subTest(missing=missing), patch.object(readiness, "invoke", return_value=json.dumps({"resources": resources}).encode()) as invoke, \
                    patch.object(readiness, "read_owned_realm") as credentials:
                with self.assertRaisesRegex(RuntimeError, "approved API/BFF composition; missing " + missing):
                    readiness.verify_navigation(Path("/private"), {}, {})
                credentials.assert_not_called()
                self.assertEqual(invoke.call_count, 1)
                self.assertEqual(invoke.call_args.args[0][:2], ["aspire", "describe"])

    def test_bff_default_listener_is_not_accepted_as_an_owned_sidecar(self):
        for changed in ({"DAPR_HTTP_PORT": "3500"}, {"DAPR_HTTP_ENDPOINT": "http://localhost:3500"}, {"DAPR_HTTP_ENDPOINT": ""}):
            resources = []
            for name in ("tenants-api", "tenants-ui", "frontcomposer-ui"):
                environment = {"DAPR_HTTP_PORT": "12341", "DAPR_GRPC_PORT": "12342", "DAPR_HTTP_ENDPOINT": "http://localhost:12341"}
                if name == "tenants-ui":
                    environment.update(changed)
                resources += [{"displayName": name, "state": "Running", "healthStatus": "Healthy", "environment": environment,
                               "urls": [{"url": "http://localhost:12340"}]},
                              {"displayName": name + "-dapr-cli", "state": "Running", "properties": {"executable.path": str(readiness.NATIVE_RUNTIME)},
                               "environment": {"DAPR_TRUST_ANCHORS": "private-test-ca", "DAPR_CERT_CHAIN": "private-test-chain", "DAPR_CERT_KEY": "private-test-key",
                                               "NAMESPACE": "default", "DAPR_CONTROLPLANE_NAMESPACE": "default", "DAPR_CONTROLPLANE_TRUST_DOMAIN": "localhost"},
                               "urls": [{"name": "http", "url": "http://localhost:12341"}, {"name": "grpc", "url": "http://localhost:12342"}]}]
            with self.subTest(changed=changed), patch.object(readiness, "invoke", return_value=json.dumps({"resources": resources}).encode()), \
                    patch.object(readiness, "read_owned_realm") as credentials:
                with self.assertRaises(RuntimeError):
                    readiness.verify_navigation(Path("/private"), {}, {})
                credentials.assert_not_called()

    def test_full_phase_starts_only_after_persisted_activation_readback_and_maintenance_stop(self):
        events = []
        with tempfile.TemporaryDirectory() as root:
            config = self.configuration()
            config["topology"] = "full"
            def create(directory, topology):
                readiness.private_file(directory / "configuration.json", json.dumps(config))
                return config
            @contextlib.contextmanager
            def owned(directory, env, **kwargs):
                phase = "maintenance" if env["FrontComposerVerification__Maintenance"] == "true" else "full"
                if phase == "full":
                    self.assertEqual(events, ["maintenance-start", "activation-readback", "maintenance-stop"])
                    self.assertEqual(kwargs["applications"], readiness.FULL_APPLICATIONS)
                    self.assertFalse(kwargs["isolated"], "fixed OIDC callback contracts must be preserved")
                events.append(phase + "-start")
                try:
                    yield
                finally:
                    events.append(phase + "-stop")
            with patch.object(readiness.tempfile, "mkdtemp", return_value=root), \
                    patch.object(readiness, "create_configuration", side_effect=create), patch.object(readiness, "owned_apphost", side_effect=owned), \
                    patch.object(readiness, "invoke", side_effect=lambda args, **kwargs: b"b" * 40 if args[-1] == "HEAD" else b""), \
                    patch.object(readiness, "inspect_container", return_value=self.container()), \
                    patch.object(readiness, "activate", side_effect=lambda *args: events.append("activation-readback")), \
                    patch.object(readiness, "verify_activated_source"), patch.object(readiness, "source_inputs", return_value={}), \
                    patch.object(readiness, "verify_source_inputs"), patch.object(readiness, "remove_plain_control_plane"), \
                    patch.object(readiness, "cleanup_runtime_phase"), patch.object(readiness, "verify_full_topology", return_value={}), \
                    patch.object(readiness, "diagnose_admin_path"), patch.object(readiness, "wait_for_query_catalog"), \
                    patch.object(readiness, "ensure_administrator_membership"), \
                    patch.object(readiness, "verify_api_boundaries"), \
                    patch.object(readiness, "verify_navigation", side_effect=readiness.VerificationCancelled("cancelled")), \
                    patch.object(readiness, "processes", return_value=[]), patch.object(readiness, "container_present", return_value=False):
                with self.assertRaises(readiness.VerificationCancelled):
                    readiness.run("full")
            self.assertEqual(events[-2:], ["full-start", "full-stop"])
            self.assertFalse((Path(root) / "private").exists())

    def test_container_accepts_only_exact_owned_identity(self):
        self.assertEqual(readiness.validate_container(self.configuration(), "redis", self.container(), "owned-id"), "owned-id")
        for field, value in [("Id", "replaced"), ("Name", "/other"), ("Image", "other-image"), ("Config", {"Labels": {}})]:
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                changed = self.container()
                changed[field] = value
                readiness.validate_container(self.configuration(), "redis", changed, "owned-id")

    def test_shared_or_extra_port_bindings_are_refused(self):
        for binding in [{"6379/tcp": [{"HostIp": "0.0.0.0", "HostPort": "41001"}]},
                        {"6379/tcp": [{"HostIp": "127.0.0.1", "HostPort": "6379"}]},
                        {"6379/tcp": [{"HostIp": "127.0.0.1", "HostPort": "41001"}], "6380/tcp": []}]:
            with self.subTest(binding=binding), self.assertRaises(RuntimeError):
                container = self.container()
                container["HostConfig"]["PortBindings"] = binding
                readiness.validate_container(self.configuration(), "redis", container)

    def test_final_health_never_accepts_maintenance_or_empty_health(self):
        healthy = self.health(False)
        readiness.validate_health(200, healthy, False)
        for code, body in [(503, healthy), (200, {"status": "Healthy", "results": {}}),
                           (200, {"status": "Degraded", "results": healthy["results"]})]:
            with self.subTest(code=code, body=body), self.assertRaises(RuntimeError):
                readiness.validate_health(code, body, False)

    def test_maintenance_requires_only_the_inactive_writer_marker(self):
        body = self.health(True)
        readiness.validate_health(503, body, True)
        with self.assertRaises(RuntimeError):
            readiness.validate_health(503, body, False)
        body["results"]["dapr-statestore"] = {"status": "Unhealthy"}
        with self.assertRaises(RuntimeError):
            readiness.validate_health(503, body, True)

    def test_persisted_marker_must_identify_exact_source_and_version(self):
        marker = {"schemaVersion": 1, "writerProtocolVersion": 2, "cutoverCommit": "b" * 40, "activatedAt": "2026-10-26T00:00:00Z"}
        readiness.validate_marker(marker, "b" * 40)
        for field, value in [("schemaVersion", 2), ("writerProtocolVersion", 1), ("cutoverCommit", "c" * 40), ("activatedAt", "")]:
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                readiness.validate_marker({**marker, field: value}, "b" * 40)

    def test_authorization_is_never_forwarded_to_a_redirect(self):
        requests = []

        class Handler(BaseHTTPRequestHandler):
            def do_POST(self):
                requests.append((self.path, self.headers.get("Authorization")))
                self.send_response(303)
                self.send_header("Location", f"http://127.0.0.1:{self.server.server_port}/redirected")
                self.end_headers()

            def do_GET(self):
                requests.append((self.path, self.headers.get("Authorization")))
                self.send_response(200)
                self.end_headers()
                self.wfile.write(b"{}")

            def log_message(self, *args):
                pass

        with ThreadingHTTPServer(("127.0.0.1", 0), Handler) as server:
            thread = threading.Thread(target=server.serve_forever)
            thread.start()
            try:
                status, _ = readiness.request(f"http://127.0.0.1:{server.server_port}/activate", {}, token="private-test-token")
                self.assertEqual(status, 303)
                self.assertEqual(requests, [("/activate", "Bearer private-test-token")])
            finally:
                server.shutdown()
                thread.join()

    def test_private_catalog_is_separate_from_the_pristine_writer_store(self):
        def invoke(arguments):
            return b"1.18.7" if arguments[0].endswith("daprd") else b'[{"Id":"sha256:test-image"}]'
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "invoke", side_effect=invoke), \
                patch.object(readiness, "container_present", return_value=False):
            directory = Path(root)
            config = readiness.create_configuration(directory)
            self.assertNotEqual(config["ports"]["catalog"], config["ports"]["redis"])
            self.assertNotEqual(config["catalogPassword"], config["redisPassword"])
            self.assertEqual(len(readiness.TARGETS) + 1, len(set(config["ports"].values())))
            self.assertEqual(readiness.load_configuration(directory), config)
            config["ports"]["catalog"] = config["ports"]["redis"]
            (directory / "configuration.json").write_text(json.dumps(config))
            with self.assertRaises(RuntimeError):
                readiness.load_configuration(directory)

    def test_watched_directory_contains_only_components(self):
        def invoke(arguments, **kwargs):
            return b"1.18.7" if arguments[0].endswith("daprd") else b'[{"Id":"sha256:test-image"}]'

        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "invoke", side_effect=invoke), \
                patch.object(readiness, "container_present", return_value=False):
            directory = Path(root)
            readiness.create_configuration(directory)
            components = directory / "components"
            self.assertEqual({path.name for path in components.iterdir()}, {"statestore.yaml", "pubsub.yaml", "configstore.yaml"})
            self.assertTrue(all(json.loads(path.read_text())["kind"] == "Component" for path in components.iterdir()))
            configuration = (directory / "accesscontrol.yaml").read_text()
            self.assertIn(str(directory / "runtime" / "nr.db"), configuration)
            self.assertTrue((directory / "runtime").is_dir())
            self.assertNotIn(str(components / "nr.db"), configuration)

    def test_owned_realm_reads_copied_import_without_a_host_mount(self):
        container = {"Id": "owned-keycloak", "Mounts": [], "Name": "/fc-verify-" + self.configuration()["owner"] + "-identity",
                     "Config": {"Labels": {readiness.LABEL: self.configuration()["owner"]}}}
        realm = {"realm": "Hexalith", "clients": [{"clientId": "eventstore", "secret": "private-test-secret"}]}
        with patch.object(readiness, "invoke", side_effect=[json.dumps([container]).encode(), json.dumps(realm).encode()]) as invoke:
            self.assertEqual(readiness.read_owned_realm("owned-keycloak", self.configuration()), realm)
            self.assertEqual(invoke.call_args_list[1].args[0], ["docker", "exec", "owned-keycloak", "cat",
                             "/opt/keycloak/data/import/hexalith-realm.json"])
            self.assertNotIn("log", invoke.call_args_list[1].kwargs)

    def test_owned_realm_refuses_changed_name_or_label_before_reading_credentials(self):
        valid = {"Id": "owned", "Name": "/fc-verify-" + self.configuration()["owner"] + "-identity",
                 "Config": {"Labels": {readiness.LABEL: self.configuration()["owner"]}}}
        for key, value in [("Name", "/security-unrelated"), ("Config", {"Labels": {}})]:
            with self.subTest(key=key), patch.object(readiness, "invoke", return_value=json.dumps([{**valid, key: value}]).encode()) as invoke:
                with self.assertRaises(RuntimeError):
                    readiness.read_owned_realm("owned", self.configuration())
                self.assertEqual(invoke.call_count, 1)

    def test_diagnostics_remove_dashboard_and_bearer_tokens(self):
        with tempfile.TemporaryDirectory() as root:
            path = Path(root) / "start.log"
            readiness.write_diagnostics(path, b'{"dashboardUrl":"https://localhost:12345/login?t=private-dashboard"} Authorization: Bearer private-bearer')
            self.assertNotIn("private-dashboard", path.read_text())
            self.assertNotIn("private-bearer", path.read_text())
            self.assertIn("[redacted]", path.read_text())

    def test_owned_realm_refuses_changed_or_ambiguous_container_identity(self):
        for containers in [[], [{"Id": "other"}], [{"Id": "owned"}, {"Id": "owned"}]]:
            with self.subTest(containers=containers), \
                    patch.object(readiness, "invoke", return_value=json.dumps(containers).encode()) as invoke:
                with self.assertRaises(RuntimeError):
                    readiness.read_owned_realm("owned", self.configuration())
                self.assertEqual(invoke.call_count, 1)

    def test_actual_sidecar_listener_must_match_gateway_for_http_and_grpc(self):
        gateway = {"environment": {"DAPR_HTTP_PORT": "42001", "DAPR_GRPC_PORT": "42002"}}
        sidecar = {"displayName": "eventstore-dapr-cli", "state": "Running", "properties": {"executable.path": "/usr/local/bin/dapr"},
                   "urls": [{"name": "http", "url": "http://localhost:42001"}, {"name": "grpc", "url": "http://localhost:42002"}]}
        self.assertEqual(readiness.correlate_sidecar(gateway, sidecar), "http://localhost:42001")
        for variable in ["DAPR_HTTP_PORT", "DAPR_GRPC_PORT"]:
            with self.subTest(variable=variable), self.assertRaises(RuntimeError):
                readiness.correlate_sidecar({"environment": {**gateway["environment"], variable: "3500"}}, sidecar)
        for field, value in [("displayName", "other-dapr-cli"), ("state", "Waiting")]:
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                readiness.correlate_sidecar(gateway, {**sidecar, field: value})

    def test_non_loopback_credential_requests_are_refused_before_transport(self):
        with patch.object(readiness.urllib.request, "build_opener") as opener, self.assertRaises(RuntimeError):
            readiness.request("https://example.invalid/activate", {}, token="private-test-token")
        opener.assert_not_called()

    def test_early_configuration_failure_removes_private_directory(self):
        with tempfile.TemporaryDirectory() as root, patch.object(readiness.tempfile, "mkdtemp", return_value=root), \
                patch.object(readiness, "create_configuration", side_effect=RuntimeError("missing image")), \
                patch.object(readiness, "invoke") as invoke:
            with self.assertRaisesRegex(RuntimeError, "missing image"):
                readiness.run()
            self.assertFalse((Path(root) / "private").exists())
            invoke.assert_not_called()

    def test_rejected_start_identity_is_never_stopped(self):
        with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}), \
                patch.object(readiness, "processes", side_effect=[[], [{"appHostPath": str(readiness.APPHOST), "appHostPid": 456}]]), \
                patch.object(readiness, "invoke", return_value=json.dumps({"appHostPath": "/other/AppHost.csproj", "appHostPid": 123}).encode()) as invoke:
            with self.assertRaises(RuntimeError):
                with readiness.owned_apphost(Path(root), os.environ.copy()):
                    self.fail("Rejected start yielded ownership")
            self.assertFalse(any(call.args[0][1] == "stop" for call in invoke.call_args_list))

    def test_malformed_successful_start_is_rejected_without_cleanup(self):
        host = {"appHostPath": str(readiness.APPHOST), "appHostPid": 123}
        for output in [b"not-json", b"{broken-json", b"[]"]:
            with self.subTest(output=output), tempfile.TemporaryDirectory() as root, \
                    patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}), \
                    patch.object(readiness, "processes", side_effect=[[], [host]]), \
                    patch.object(readiness, "invoke", return_value=output) as invoke:
                with self.assertRaises(RuntimeError):
                    with readiness.owned_apphost(Path(root), os.environ.copy()):
                        self.fail("Malformed identity yielded ownership")
                self.assertFalse(any(call.args[0][1] == "stop" for call in invoke.call_args_list))

    def test_changed_or_dirty_eventstore_source_refuses_cutover(self):
        for outputs in [[b"c" * 40], [b"b" * 40, b" M source.cs"]]:
            with self.subTest(outputs=outputs), patch.object(readiness, "invoke", side_effect=outputs), self.assertRaises(RuntimeError):
                readiness.verify_source_commit("b" * 40)

    def test_changed_pid_is_never_stopped_or_allowed_to_mutate(self):
        host = {"appHostPath": str(readiness.APPHOST), "appHostPid": 999}
        with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}), \
                patch.object(readiness, "processes", side_effect=[[], [host], [host]]), \
                patch.object(readiness, "invoke", return_value=json.dumps({**host, "appHostPid": 123}).encode()) as invoke:
            with self.assertRaises(RuntimeError):
                with readiness.owned_apphost(Path(root), os.environ.copy()):
                    self.fail("Changed PID yielded ownership")
            self.assertFalse(any(call.args[0][1] == "stop" for call in invoke.call_args_list))

    def test_empty_store_requires_consistent_inventory(self):
        with patch.object(readiness, "redis", side_effect=["0", "[]"]):
            self.assertEqual(readiness.verify_pristine_store(self.configuration()), 0)
        for count, keys in [("1", []), ("0", [readiness.MARKER]), ("0", None)]:
            with self.subTest(count=count, keys=keys), patch.object(readiness, "redis",
                    side_effect=[count, json.dumps(keys)]), self.assertRaises(RuntimeError):
                readiness.verify_pristine_store(self.configuration())

    def test_pristine_store_allows_only_never_published_subscription_infrastructure(self):
        stream = ["length", 0, "entries-added", 0, "last-generated-id", "0-0", "max-deleted-entry-id", "0-0"]
        group = ["name", "eventstore", "pending", 0, "last-delivered-id", "0-0", "lag", 0]
        responses = ["1", json.dumps([readiness.INFRASTRUCTURE_STREAM]), "stream", json.dumps(stream), json.dumps([group]), ""]
        for stream_value, group_value in [(stream, group), (dict(zip(stream[::2], stream[1::2])), dict(zip(group[::2], group[1::2])))]:
            with self.subTest(representation=type(stream_value).__name__), patch.object(readiness, "redis",
                    side_effect=responses[:3] + [json.dumps(stream_value), json.dumps([group_value]), ""]):
                self.assertEqual(readiness.verify_pristine_store(self.configuration()), 1)
        for field, value in [("length", 1), ("entries-added", 1), ("last-generated-id", "1-0"), ("max-deleted-entry-id", "1-0")]:
            changed = stream.copy()
            changed[changed.index(field) + 1] = value
            with self.subTest(field=field), patch.object(readiness, "redis", side_effect=responses[:3] + [json.dumps(changed)]), self.assertRaises(RuntimeError):
                readiness.verify_pristine_store(self.configuration())
        for field, value in [("name", "other"), ("pending", 1), ("last-delivered-id", "1-0"), ("lag", 1)]:
            changed = group.copy()
            changed[changed.index(field) + 1] = value
            with self.subTest(field=field), patch.object(readiness, "redis", side_effect=responses[:4] + [json.dumps([changed])]), self.assertRaises(RuntimeError):
                readiness.verify_pristine_store(self.configuration())

    def test_arbitrary_state_keys_and_existing_marker_are_refused(self):
        for keys in [["arbitrary-state"], ["historical-remote-mapping"], [readiness.MARKER], [readiness.INFRASTRUCTURE_STREAM, "arbitrary-state"]]:
            with self.subTest(count=len(keys)), patch.object(readiness, "redis", side_effect=[str(len(keys)), json.dumps(keys)]), self.assertRaises(RuntimeError):
                readiness.verify_pristine_store(self.configuration())

    def test_existing_store_is_refused_before_backup_or_activation(self):
        with patch.object(readiness, "load_configuration", return_value=self.configuration()), \
                patch.object(readiness, "verify_gateway", return_value="http://127.0.0.1:12345"), \
                patch.object(readiness, "verify_source_commit"), \
                patch.object(readiness, "redis", return_value="1") as redis, \
                patch.object(readiness, "request") as request, patch.object(readiness, "invoke") as invoke:
            with self.assertRaises(RuntimeError):
                readiness.activate(Path("/private"), {}, "b" * 40)
            self.assertEqual(redis.call_args_list[0].args[1:], ("DBSIZE",))
            invoke.assert_not_called()
            request.assert_not_called()

    def test_both_health_phases_require_all_platform_checks_and_allow_healthy_additions(self):
        for maintenance in [True, False]:
            body = self.health(maintenance)
            body["results"]["additional"] = {"status": "Healthy"}
            code = 503 if maintenance else 200
            readiness.validate_health(code, body, maintenance)
            for missing in list(body["results"]):
                if missing == "additional":
                    continue
                with self.subTest(maintenance=maintenance, missing=missing), self.assertRaises(RuntimeError):
                    readiness.validate_health(code, {**body, "results": {k: v for k, v in body["results"].items() if k != missing}}, maintenance)

    def test_container_absence_requires_a_successful_daemon_query(self):
        with patch.object(readiness, "invoke", return_value=b"") as invoke:
            self.assertFalse(readiness.container_present(name="owned"))
            self.assertIn("name=^/owned$", invoke.call_args.args[0])
        with patch.object(readiness, "invoke", side_effect=RuntimeError("daemon unavailable")), self.assertRaises(RuntimeError):
            readiness.container_present(identifier="owned-id")

    def test_uncertain_cleanup_retains_private_recovery_configuration(self):
        for queries in [[RuntimeError("daemon unavailable")], [True, RuntimeError("permission denied")]]:
            with self.subTest(queries=len(queries)), tempfile.TemporaryDirectory() as root:
                config = self.configuration()
                config["containerIds"] = {"redis": "owned-id"}
                def create(directory):
                    readiness.private_file(directory / "configuration.json", "private-test-secret")
                    return config
                with patch.object(readiness.tempfile, "mkdtemp", return_value=root), \
                        patch.object(readiness, "create_configuration", side_effect=create), \
                        patch.object(readiness, "invoke", side_effect=lambda args, **kwargs: b"b" * 40 if args[-1] == "HEAD" else b""), \
                        patch.object(readiness, "owned_apphost", return_value=contextlib.nullcontext()), \
                        patch.object(readiness, "inspect_container", return_value=self.container()), \
                        patch.object(readiness, "activate", side_effect=RuntimeError("activation refused")), \
                        patch.object(readiness, "processes", return_value=[]), \
                        patch.object(readiness, "container_present", side_effect=queries):
                    with self.assertRaises(RuntimeError):
                        readiness.run()
                self.assertTrue((Path(root) / "private/configuration.json").exists())

    def test_held_lifecycle_lock_prevents_initial_build(self):
        with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}):
            lock_id = hashlib.sha256(str(readiness.APPHOST).encode()).hexdigest()
            with open(Path(root) / ("hexalith-epic9-" + lock_id + ".lock"), "w") as lock:
                readiness.fcntl.flock(lock, readiness.fcntl.LOCK_EX | readiness.fcntl.LOCK_NB)
                with patch.object(readiness, "invoke") as invoke, self.assertRaises(BlockingIOError):
                    with readiness.owned_apphost(Path(root), os.environ.copy(), build=True):
                        self.fail("Contended lock yielded ownership")
                invoke.assert_not_called()

    def test_apphost_appearing_during_build_refuses_start_without_stopping_it(self):
        other = {"appHostPath": "/other/src/Hexalith.FrontComposer.AppHost/Hexalith.FrontComposer.AppHost.csproj", "appHostPid": 999}
        with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}), \
                patch.object(readiness, "processes", side_effect=[[], [other]]), \
                patch.object(readiness, "invoke", return_value=b"") as invoke:
            with self.assertRaisesRegex(RuntimeError, "appeared during the build"):
                with readiness.owned_apphost(Path(root), os.environ.copy(), build=True):
                    self.fail("Competing AppHost must prevent startup")
            self.assertEqual(invoke.call_count, 1)
            self.assertEqual(invoke.call_args.args[0][:2], ["dotnet", "build"])

    def test_build_runs_under_the_same_lock_before_start(self):
        with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}), \
                patch.object(readiness, "processes", return_value=[]):
            def invoke(args, **kwargs):
                self.assertEqual(args[:2], ["dotnet", "build"])
                lock_id = hashlib.sha256(str(readiness.APPHOST).encode()).hexdigest()
                with open(Path(root) / ("hexalith-epic9-" + lock_id + ".lock"), "w") as lock:
                    with self.assertRaises(BlockingIOError):
                        readiness.fcntl.flock(lock, readiness.fcntl.LOCK_EX | readiness.fcntl.LOCK_NB)
                raise RuntimeError("stop after build observation")
            with patch.object(readiness, "invoke", side_effect=invoke), self.assertRaisesRegex(RuntimeError, "stop after build"):
                with readiness.owned_apphost(Path(root), os.environ.copy(), build=True):
                    self.fail("Failed build started AppHost")

    def test_invoke_failure_only_claims_logs_when_written_and_does_not_leak_output(self):
        with tempfile.TemporaryDirectory() as root:
            for log in [None, Path(root) / "private.log"]:
                with self.subTest(log=bool(log)), self.assertRaises(RuntimeError) as failure:
                    readiness.invoke([sys.executable, "-c", "import sys; print('private-test-secret'); sys.exit(2)"], log=log)
                self.assertNotIn("private-test-secret", str(failure.exception))
                self.assertEqual("private diagnostics retained" in str(failure.exception), log is not None)
                if log:
                    self.assertIn(b"private-test-secret", log.read_bytes())

    def test_missing_image_reports_public_prerequisite_without_pulling(self):
        with tempfile.TemporaryDirectory() as root:
            def invoke(args, **kwargs):
                if args[0].endswith("daprd"):
                    return b"1.18.7"
                raise RuntimeError("private diagnostic must not escape")
            with patch.object(readiness, "invoke", side_effect=invoke) as called, self.assertRaisesRegex(RuntimeError, "Required local image redis:7.4-alpine"):
                readiness.create_configuration(Path(root))
            self.assertFalse(any("pull" in call.args[0] for call in called.call_args_list))

    def test_wrong_shaped_responses_are_sanitized_at_command_boundary(self):
        cases = [lambda: readiness.validate_health(200, ["private-test-secret"], False),
                 lambda: readiness.endpoint({"urls": [{"url": ["private-test-secret"]}]}),
                 lambda: readiness.read_owned_realm("owned", self.configuration())]
        for callback in cases:
            output = io.StringIO()
            with self.subTest(callback=callback), patch.object(readiness, "run", side_effect=callback), \
                    patch.object(readiness, "invoke", return_value=b'{"private-test-secret":1}'), \
                    patch.object(sys, "argv", ["verify-isolated-readiness.py"]), contextlib.redirect_stderr(output):
                self.assertEqual(readiness.main(), 1)
            self.assertIn("::error::Disposable readiness verification failed:", output.getvalue())
            self.assertNotIn("private-test-secret", output.getvalue())
            self.assertNotIn("Traceback", output.getvalue())
        with patch.object(readiness, "resource", return_value={"properties": {"container.id": "owned"}, "urls": [{"url": "http://localhost:12345"}]}), \
                patch.object(readiness, "read_owned_realm", return_value={"realm": "Hexalith", "clients": [{"clientId": "eventstore", "secret": "private-test-secret"}]}), \
                patch.object(readiness, "request", return_value=(200, {"access_token": "private-test-secret"})), \
                patch.object(readiness, "run", side_effect=lambda: readiness.verify_workload_identity({}, self.configuration())), \
                patch.object(sys, "argv", ["verify-isolated-readiness.py"]), contextlib.redirect_stderr(io.StringIO()) as output:
            self.assertEqual(readiness.main(), 1)
            self.assertIn("IndexError", output.getvalue())
            self.assertNotIn("private-test-secret", output.getvalue())

    def test_activate_requires_matching_persisted_readback_before_success_evidence(self):
        source = "b" * 40
        valid = {"schemaVersion": 1, "writerProtocolVersion": 2, "cutoverCommit": source, "activatedAt": "2026-10-26T00:00:00Z"}
        for marker in [valid, {**valid, "cutoverCommit": "c" * 40}, {**valid, "writerProtocolVersion": 1}]:
            with self.subTest(marker=marker), tempfile.TemporaryDirectory() as root:
                directory = Path(root) / "private"
                directory.mkdir()
                config = {**self.configuration(), "containerIds": {"redis": "owned-id"}}
                backup_bytes = b"REDIS-fixture"
                digest = hashlib.sha256(backup_bytes).hexdigest()
                def invoke(args, **kwargs):
                    if args[1] == "cp":
                        Path(args[-1]).write_bytes(backup_bytes)
                        return b""
                    if args[3] == "redis-check-rdb":
                        return b"Checksum OK; 1 keys read"
                    return (digest + "  /data/dump.rdb").encode()
                with patch.object(readiness, "load_configuration", return_value=config), \
                        patch.object(readiness, "verify_gateway", return_value="http://localhost:12345"), \
                        patch.object(readiness, "verify_source_commit"), \
                        patch.object(readiness, "verify_pristine_store", return_value=1), \
                        patch.object(readiness, "inspect_container", return_value=self.container()), \
                        patch.object(readiness, "redis", side_effect=["OK", json.dumps(marker), "redis_version:7.4.11"]), \
                        patch.object(readiness, "resource", return_value={"properties": {"container.id": "owned-identity"}, "urls": [{"url": "http://localhost:12346"}]}), \
                        patch.object(readiness, "read_owned_realm", return_value={"realm": "Hexalith", "users": [{"username": "admin-user", "credentials": [{"value": "private-test-password"}]}]}), \
                        patch.object(readiness, "request", side_effect=[(200, {"access_token": "private-test-token"}), (200, {"status": "Activated"})]), \
                        patch.object(readiness, "invoke", side_effect=invoke):
                    if marker == valid:
                        readiness.activate(directory, {}, source)
                        self.assertEqual(json.loads((Path(root) / "maintenance-result.json").read_text())["marker"], valid)
                    else:
                        with self.assertRaises(RuntimeError):
                            readiness.activate(directory, {}, source)
                        self.assertFalse((Path(root) / "maintenance-result.json").exists())

    def test_timeout_allows_shell_trap_and_owned_finally_cleanup(self):
        with tempfile.TemporaryDirectory() as root, patch.dict(os.environ, {"FC_EPIC9_LOCK_ROOT": root}):
            marker = Path(root) / "child-cleaned"
            host = {"appHostPath": str(readiness.APPHOST), "appHostPid": 123}
            real_invoke = readiness.invoke
            running = False
            def invoke(args, **kwargs):
                nonlocal running
                if args[0] != "aspire":
                    return real_invoke(args, **kwargs)
                if args[1] == "start":
                    running = True
                    return json.dumps(host).encode()
                if args[1] == "stop":
                    running = False
                return b""
            with patch.object(readiness, "processes", side_effect=lambda env: [host] if running else []), \
                    patch.object(readiness, "invoke", side_effect=invoke), self.assertRaises(subprocess.TimeoutExpired):
                with readiness.owned_apphost(Path(root), os.environ.copy()):
                    readiness.invoke(["bash", "-c", 'trap \'printf cleaned > "$1"\' EXIT; trap \'exit 143\' TERM; sleep 30 & wait', "bash", str(marker)], timeout=0.2)
            self.assertTrue(marker.exists())
            self.assertFalse(running)

    def test_timeout_forces_an_uncooperative_child_after_bounded_grace(self):
        with tempfile.TemporaryDirectory() as root, patch.object(readiness, "TERMINATION_GRACE_SECONDS", 0.1):
            pid_file = Path(root) / "child.pid"
            code = "import os,signal,sys,time; from pathlib import Path; signal.signal(signal.SIGTERM,signal.SIG_IGN); Path(sys.argv[1]).write_text(str(os.getpid())); time.sleep(30)"
            started = time.monotonic()
            with self.assertRaises(subprocess.TimeoutExpired):
                readiness.invoke([sys.executable, "-c", code, str(pid_file)], timeout=0.2)
            self.assertLess(time.monotonic() - started, 2)
            with self.assertRaises(ProcessLookupError):
                os.kill(int(pid_file.read_text()), 0)

    def test_sigterm_during_popen_startup_runs_the_child_trap(self):
        with tempfile.TemporaryDirectory() as root:
            directory = Path(root)
            child = directory / "child.sh"
            marker = directory / "child-cleaned"
            ready = directory / "ready"
            child.write_text('trap \'printf cleaned > "$1"\' EXIT\ntrap \'exit 143\' TERM\ntouch "$2"\nsleep 30 & wait\n')
            original = subprocess.Popen
            captured = []
            def during_start(*args, **kwargs):
                process = original(*args, **kwargs)
                captured.append(process)
                deadline = time.monotonic() + 5
                while not ready.exists() and time.monotonic() < deadline:
                    time.sleep(0.01)
                self.assertTrue(ready.exists())
                signal.raise_signal(signal.SIGTERM)
                return process
            try:
                with readiness.cancellation_handlers(), patch.object(readiness.subprocess, "Popen", side_effect=during_start):
                    with self.assertRaises(readiness.VerificationCancelled):
                        readiness.invoke(["bash", str(child), str(marker), str(ready)])
                self.assertTrue(marker.exists(), "startup cancellation must clean the child before returning")
                self.assertIsNotNone(captured[0].poll())
            finally:
                for process in captured:
                    if process.poll() is None:
                        readiness.terminate_child(process)

    def test_sigterm_runs_child_trap_and_owned_finally_cleanup(self):
        with tempfile.TemporaryDirectory() as root:
            script = Path(root) / "signal-fixture.py"
            script.write_text("""import contextlib, importlib.util, json, os, sys
from pathlib import Path
from unittest.mock import patch
s=importlib.util.spec_from_file_location('readiness',sys.argv[1]); r=importlib.util.module_from_spec(s); s.loader.exec_module(r)
directory=Path(sys.argv[2]); os.environ['FC_EPIC9_LOCK_ROOT']=str(directory)
host={'appHostPath':str(r.APPHOST),'appHostPid':123}; running=False; real_invoke=r.invoke
def invoke(args,**kwargs):
 global running
 if args[0]!='aspire': return real_invoke(args,**kwargs)
 if args[1]=='start': running=True; return json.dumps(host).encode()
 if args[1]=='stop': running=False; (directory/'parent-cleaned').touch()
 return b''
try:
 with r.cancellation_handlers(), patch.object(r,'invoke',side_effect=invoke), patch.object(r,'processes',side_effect=lambda env:[host] if running else []):
  with r.owned_apphost(directory,os.environ.copy()):
   r.invoke(['bash',str(directory/'child.sh'),str(directory/'child-cleaned'),str(directory/'ready')])
except RuntimeError:
 sys.exit(1)
""")
            (Path(root) / "child.sh").write_text('trap \'printf cleaned > "$1"\' EXIT\ntrap \'exit 143\' TERM\ntouch "$2"\nsleep 30 & wait\n')
            with subprocess.Popen([sys.executable, str(script), str(Path(readiness.__file__)), root], stdout=subprocess.PIPE, stderr=subprocess.PIPE) as process:
                deadline = time.monotonic() + 5
                while not (Path(root) / "ready").exists() and time.monotonic() < deadline:
                    time.sleep(0.01)
                self.assertTrue((Path(root) / "ready").exists())
                process.send_signal(signal.SIGTERM)
                output, errors = process.communicate(timeout=5)
                self.assertEqual(process.returncode, 1, (output, errors))
            self.assertTrue((Path(root) / "child-cleaned").exists())
            self.assertTrue((Path(root) / "parent-cleaned").exists())


if __name__ == "__main__":
    unittest.main()
