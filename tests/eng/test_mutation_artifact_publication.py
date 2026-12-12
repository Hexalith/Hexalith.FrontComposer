"""Finite publication-policy controls; fixture reports never represent mutation qualification."""
import hashlib
import json
import os
from pathlib import Path
import re
import shlex
import shutil
import subprocess
import tempfile
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]


class PublicationTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        (self.root / 'eng').mkdir()
        for name in ['prepare-mutation-artifacts.ps1', 'mutation-artifact-policy.ps1']:
            shutil.copyfile(ROOT / 'eng' / name, self.root / 'eng' / name)
        self.commands = []
        self.report_root = self.root / 'artifacts/mutation'

    def tearDown(self):
        destination = os.environ.get('PUBLICATION_TEST_EVIDENCE')
        if destination:
            directory = Path(destination) / self._testMethodName
            directory.mkdir(parents=True, exist_ok=True)
            for index, row in enumerate(self.commands):
                output = row.pop('output')
                (directory / f'{index:02d}.log').write_text(output)
                row['logSha256'] = hashlib.sha256(output.encode()).hexdigest()
            (directory / 'commands.json').write_text(json.dumps(self.commands, indent=2) + '\n')

    def fixture(self, segment='happy-path'):
        directory = self.report_root / segment
        (directory / 'reports').mkdir(parents=True, exist_ok=True)
        report = directory / f'reports/source-tools-{segment}.json'
        report.write_text(json.dumps({'scope': 'Synthetic failed report publication fixture', 'status': 'Survived'}))
        html = directory / f'reports/source-tools-{segment}.html'
        html.write_text(f'root={self.root} user=/home/policy-user/source windows=C:\\Users\\policy-user\\source\n'
                        '{token:x} var cancellationToken = pending.Token;')
        receipt = directory / 'tool-provenance.json'
        receipt.write_text(json.dumps({'scope': 'Synthetic policy fixture; not a compatibility receipt', 'identity': 'unchanged'}))
        return report, html, receipt

    def run_guard(self, segment=None):
        args = ['pwsh', '-NoProfile', '-NonInteractive', '-File', str(self.root / 'eng/prepare-mutation-artifacts.ps1')]
        if segment:
            args += ['-Segment', segment]
        process = subprocess.run(args, cwd=self.root, capture_output=True, text=True, timeout=30)
        self.commands.append({'command': args, 'exitCode': process.returncode, 'output': process.stdout + process.stderr})
        return process

    def testSafeFailedSegmentIsNormalizedWithoutChangingReceiptIdentity(self):
        report, html, receipt = self.fixture()
        original_receipt = json.loads(receipt.read_text())
        process = self.run_guard('happy-path')
        self.assertEqual(process.returncode, 0, process.stderr)
        self.assertEqual(json.loads(report.read_text())['status'], 'Survived')
        self.assertEqual(json.loads(receipt.read_text()), original_receipt)
        normalized = html.read_text()
        self.assertIn('root=.', normalized)
        self.assertNotIn(str(self.root), normalized)
        self.assertNotIn('/home/policy-user', normalized)
        self.assertNotIn('C:\\Users\\policy-user', normalized)
        self.assertIn('{token:x}', normalized)
        self.assertIn('var cancellationToken = pending.Token;', normalized)

    def testExactXunitCancellationAssignmentIsSafeInBothReportFormats(self):
        report, html, _ = self.fixture()
        statement = 'CancellationToken token = TestContext.Current.CancellationToken;'
        source = 'void Verify() {\r\n    ' + statement + '\r\n}'
        report.write_text(json.dumps({'source': source}))
        html.write_text('<script>window.report = ' + json.dumps({'source': source}) + ';</script>')
        original_html = html.read_bytes()
        process = self.run_guard('happy-path')
        self.assertEqual(process.returncode, 0, process.stderr)
        self.assertEqual(json.loads(report.read_text())['source'], source)
        self.assertEqual(html.read_bytes(), original_html)

    def testExactXunitCancellationAssignmentCanEndAnEscapedHtmlSourceString(self):
        statement = 'CancellationToken token = TestContext.Current.CancellationToken;'
        for segment, source, other in [
            ('happy-path', 'void Verify() {\r\n    ' + statement, {}),
            ('error-handling', statement, {'status': 'Killed'}),
        ]:
            with self.subTest(segment=segment):
                report, html, _ = self.fixture(segment)
                report.write_text(json.dumps({'source': source}))
                original = '<script>window.report = ' + json.dumps({'source': source, **other}) + ';</script>'
                html.write_text(original)
                process = self.run_guard(segment)
                self.assertEqual(process.returncode, 0, process.stderr)
                self.assertEqual(html.read_text(), original)

        html.write_text('<script>window.report = ' + json.dumps({'source': statement, 'other': 'password=synthetic'}) + ';</script>')
        process = self.run_guard('error-handling')
        self.assertNotEqual(process.returncode, 0)
        self.assertIn('secret-like value', process.stderr)

    def testSafeFailedAggregatePreservesBothReportsAndNormalizesSummaries(self):
        paths = [*self.fixture(), *self.fixture('error-handling')]
        for name in ['job-summary.md', 'mutation-report-audit.json', 'mutation-triage-admission.json', 'mutation-validation-errors.txt']:
            path = self.report_root / name
            text=f'Synthetic failed-report summary under {self.root}'
            path.write_text(json.dumps({'summary':text}) if path.suffix=='.json' else text)
            paths.append(path)
        excluded = self.report_root / 'happy-path/unselected-console.log'
        excluded.write_text('password=synthetic-not-published')
        process = self.run_guard()
        self.assertEqual(process.returncode, 0, process.stderr)
        self.assertIn('10 allowed artifacts', process.stdout)
        self.assertTrue(all(str(self.root) not in path.read_text() for path in paths))
        self.assertEqual(excluded.read_text(), 'password=synthetic-not-published')

    def testActualUnsafeSegmentContentRefusesBeforeAnyNormalizationWrite(self):
        report, html, _ = self.fixture()
        original_html = html.read_bytes()
        for unsafe, reason in [
            ('Bearer ABCDEFGHIJKLMNOP', 'secret-like value'),
            ('api_key=synthetic', 'secret-like value'),
            ('password=synthetic', 'secret-like value'),
            ('secret=synthetic', 'secret-like value'),
            ('token=synthetic', 'secret-like value'),
            ('CancellationToken token = "synthetic";', 'secret-like value'),
            ('CancellationToken token = OtherContext.Current.CancellationToken;', 'secret-like value'),
            ('tenant_id=01234567-89ab-cdef-0123-456789abcdef', 'tenant identifier'),
            ('C:\\Users\\', 'machine-local path'),
        ]:
            with self.subTest(reason=reason, unsafe=unsafe):
                report.write_text(json.dumps({'source':unsafe}))
                process = self.run_guard('happy-path')
                self.assertNotEqual(process.returncode, 0)
                self.assertIn(reason, process.stderr)
                self.assertEqual(html.read_bytes(), original_html)

    def testActualUnsafeAggregateSummaryAndEitherSegmentRefuse(self):
        happy_report, _, _ = self.fixture()
        error_report, _, _ = self.fixture('error-handling')
        for path in [happy_report, error_report, self.report_root / 'job-summary.md', self.report_root / 'mutation-report-audit.json', self.report_root / 'mutation-triage-admission.json', self.report_root / 'mutation-validation-errors.txt']:
            with self.subTest(path=path.name):
                original = path.read_bytes() if path.exists() else None
                path.write_text(json.dumps({'source':'password=synthetic'}) if path.suffix=='.json' else 'password=synthetic')
                try:
                    process = self.run_guard()
                    self.assertNotEqual(process.returncode, 0)
                    self.assertIn('secret-like', process.stderr)
                    self.assertIn('value.', process.stderr)
                    self.assertIn(path.name, process.stderr)
                finally:
                    if original is None:
                        path.unlink()
                    else:
                        path.write_bytes(original)

    def testNoAllowedArtifactsRefuses(self):
        process = self.run_guard('error-handling')
        self.assertNotEqual(process.returncode, 0)
        self.assertIn('No allowed mutation artifacts', process.stderr)

    def testLinkedArtifactRefusesWithoutWritingItsTarget(self):
        report, _, _ = self.fixture()
        outside = self.root / 'outside.json'
        outside.write_text('safe outside bytes')
        report.unlink()
        report.symlink_to(outside)
        process = self.run_guard('happy-path')
        self.assertNotEqual(process.returncode, 0)
        self.assertIn('linked artifacts', process.stderr)
        self.assertEqual(outside.read_text(), 'safe outside bytes')

    def testLinkedReportDirectoryRefusesWithoutPublishingItsUnsafeTarget(self):
        report, _, _ = self.fixture()
        outside = self.root / 'outside/reports'
        outside.mkdir(parents=True)
        target = outside / report.name
        target.write_text('password=synthetic')
        (report.parent.parent / 'linked').symlink_to(outside.parent, target_is_directory=True)
        process = self.run_guard('happy-path')
        self.assertNotEqual(process.returncode, 0)
        self.assertIn('linked', process.stderr)
        self.assertEqual(target.read_text(), 'password=synthetic')

    def testDirectoryAtAllowedReportNameRefusesItsUnsafeDescendants(self):
        report, _, _ = self.fixture()
        report.unlink()
        report.mkdir()
        (report / 'unsafe.txt').write_text('password=synthetic')
        process = self.run_guard('happy-path')
        self.assertNotEqual(process.returncode, 0)
        self.assertIn('regular files', process.stderr)

    def testActualValidatorAuditHashSurvivesIdempotentPublication(self):
        report, _, _ = self.fixture()
        shutil.copyfile(ROOT / 'eng/validate-stryker-reports.ps1', self.root / 'eng/validate-stryker-reports.ps1')
        roots = ['src/Hexalith.FrontComposer.SourceTools/Parsing', 'src/Hexalith.FrontComposer.SourceTools/Transforms']
        files = {}
        for index, directory in enumerate(roots):
            path = self.root / directory / 'Fixture.cs'
            path.parent.mkdir(parents=True)
            path.write_text('namespace Fixture; class Example {}')
            files[directory + '/Fixture.cs'] = {'language': 'cs', 'source': path.read_text(),
                'mutants': [{'id': str(index + 1), 'status': 'Killed', 'location': {}}]}
        (self.root / '.config').mkdir()
        (self.root / '.config/dotnet-tools.json').write_text(json.dumps({'tools': {'dotnet-stryker': {'version': '5.1.0'}}}))
        (self.root / 'config.json').write_text(json.dumps({'stryker-config': {
            'project': 'src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj',
            'configuration': 'Release', 'reporters': ['progress', 'html', 'json'], 'coverage-analysis': 'perTest',
            'thresholds': {'break': 80}, 'mutate': ['Parsing/**/*.cs', 'Transforms/**/*.cs']}}))
        (self.root / 'manifest.json').write_text(json.dumps({'approvedTargetRoots': roots,
            'segments': [{'name': 'happy-path', 'config': 'config.json', 'threshold': 80,
                          'artifactPrefix': 'source-tools-happy-path', 'minimumMutantCount': 1}],
            'explicitExclusions': [], 'triageActions': ['blocking'], 'problemMutantTriage': []}))
        # Synthetic fixture reaches the real validator's byte audit, never a private-tool qualification.
        report.write_text(json.dumps({'schemaVersion': '1.0', 'thresholds': {'high': 80, 'low': 80}, 'files': files}))
        args = ['pwsh', '-NoProfile', '-NonInteractive', '-File', str(self.root / 'eng/validate-stryker-reports.ps1'),
                '-ManifestPath', 'manifest.json', '-ReportRoot', 'artifacts/mutation',
                '-OutputPath', 'artifacts/mutation/job-summary.md']
        process = subprocess.run(args, cwd=self.root, capture_output=True, text=True, timeout=30)
        self.commands.append({'command': args, 'exitCode': process.returncode, 'output': process.stdout + process.stderr})
        self.assertEqual(process.returncode, 0, process.stderr)
        audit_path = self.report_root / 'mutation-report-audit.json'
        recorded_hash = json.loads(audit_path.read_text())['Reports'][0]['OutputSha256']
        self.assertEqual(hashlib.sha256(report.read_bytes()).hexdigest(), recorded_hash)
        before = {path: path.read_bytes() for path in self.report_root.rglob('*') if path.is_file()}
        for _ in range(2):
            preparation = self.run_guard()
            self.assertEqual(preparation.returncode, 0, preparation.stderr)
            self.assertEqual(hashlib.sha256(report.read_bytes()).hexdigest(), recorded_hash)
            self.assertEqual({path: path.read_bytes() for path in before}, before)
            self.assertEqual(json.loads(audit_path.read_text())['Reports'][0]['OutputSha256'], recorded_hash)

    def testJsonEscapedCredentialIsDecodedAndRefused(self):
        report,_,_=self.fixture()
        report.write_text('{"source":"password\\u003dsynthetic"}')
        process=self.run_guard('happy-path')
        self.assertNotEqual(process.returncode,0)
        self.assertIn('secret-like',process.stderr)
        self.assertFalse((report.parent.parent/'publication-digests.json').exists())

    def testJsonWindowsPathIsRedactedAndRemainsValid(self):
        report,_,_=self.fixture()
        report.write_text(json.dumps({'source':r'C:\Users\private-person\repository'}))
        process=self.run_guard('happy-path')
        self.assertEqual(process.returncode,0,process.stderr)
        self.assertEqual(json.loads(report.read_text())['source'],r'<local-user>\repository')
        self.assertNotIn('private-person',report.read_text())

    def testJsonTerminalHomePathKeepsDelimitersAndIdempotentBytes(self):
        report,_,_=self.fixture()
        report.write_text('{"source":"/home/private-person"}')
        process=self.run_guard('happy-path')
        self.assertEqual(process.returncode,0,process.stderr)
        self.assertEqual(json.loads(report.read_text()),{'source':'<local-user>'})
        published=report.read_bytes()
        process=self.run_guard('happy-path')
        self.assertEqual(process.returncode,0,process.stderr)
        self.assertEqual(report.read_bytes(),published)

    def testOriginalDigestCaptureAndAggregatePublishedBindingAreRealAndFinite(self):
        originals={}
        for segment in ['happy-path','error-handling']:
            report,_,_=self.fixture(segment)
            report.write_text(json.dumps({'source':'/home/private-person'}))
            originals[segment]=hashlib.sha256(report.read_bytes()).hexdigest()
            process=self.run_guard(segment)
            self.assertEqual(process.returncode,0,process.stderr)
            record=json.loads((report.parent.parent/'publication-digests.json').read_text())
            entry=next(item for item in record['files'] if item['path'].endswith('.json') and item['path'].startswith('reports/'))
            self.assertEqual(entry['originalSha256'],originals[segment])
            self.assertEqual(entry['publishedSha256'],hashlib.sha256(report.read_bytes()).hexdigest())
            self.assertNotEqual(entry['originalSha256'],entry['publishedSha256'])
        args=['pwsh','-NoProfile','-NonInteractive','-File',str(self.root/'eng/prepare-mutation-artifacts.ps1'),'-VerifyPublishedInputs']
        process=subprocess.run(args,cwd=self.root,capture_output=True,text=True,timeout=30)
        self.commands.append({'command':args,'exitCode':process.returncode,'output':process.stdout+process.stderr})
        self.assertEqual(process.returncode,0,process.stderr)
        self.assertTrue((self.report_root/'publication-input-audit.json').is_file())
        report.write_text(json.dumps({'source':'changed safe text'}))
        process=subprocess.run(args,cwd=self.root,capture_output=True,text=True,timeout=30)
        self.commands.append({'command':args,'exitCode':process.returncode,'output':process.stdout+process.stderr})
        self.assertNotEqual(process.returncode,0)
        self.assertIn('binding differs',process.stderr)

    def testAggregateCannotInventMissingOriginalCapture(self):
        self.fixture();self.fixture('error-handling')
        args=['pwsh','-NoProfile','-NonInteractive','-File',str(self.root/'eng/prepare-mutation-artifacts.ps1'),'-VerifyPublishedInputs']
        process=subprocess.run(args,cwd=self.root,capture_output=True,text=True,timeout=30)
        self.commands.append({'command':args,'exitCode':process.returncode,'output':process.stdout+process.stderr})
        self.assertNotEqual(process.returncode,0)
        self.assertIn('Missing original publication capture',process.stderr)
        self.assertFalse(any(self.report_root.rglob('publication-digests.json')))

    def testWorkflowPublishesOnlyAfterSuccessfulGuardEvenOnMutationFailure(self):
        text = (ROOT / '.github/workflows/mutation-property-nightly.yml').read_text()
        worker, aggregate = text.split('  source-tools-mutation-segment:\n', 1)[1].split('\n  source-tools-mutation:\n', 1)
        aggregate = aggregate.split('\n  lifecycle-properties:\n', 1)[0]
        condition = "        if: always() && steps.publication.outcome == 'success'\n"
        for block, preparation, prep_if, upload in [
            (worker, 'Prepare segment artifacts for publication', "        if: always() && matrix.worker == 'error-handling'\n", 'Upload segment reports and provenance'),
            (aggregate, 'Prepare aggregate artifacts for publication', "        if: always() && steps.derived.outcome == 'success'\n", 'Upload mutation artifacts'),
        ]:
            self.assertLess(block.index('- name: ' + preparation), block.index('- name: ' + upload))
            self.assertIn('- name: ' + preparation + '\n        id: publication\n' + prep_if, block)
            self.assertIn('- name: ' + upload + '\n' + condition, block)
            self.assertNotIn('continue-on-error', block)
        self.assertIn("        if: always() && steps.happy.outcome == 'success'\n", worker)
        self.assertIn('./eng/validate-stryker-reports.ps1 -RequireCompatibilityProvenance', aggregate)
        self.assertIn('run: test "$SEGMENT_RESULT" = success', aggregate)
        self.assertIn('fail-fast: false', worker)


_DOTNET_VALUE_OPTIONS = {
    '-a', '--arch',
    '-c', '--configuration',
    '--configfile',
    '-f', '--framework',
    '-o', '--output',
    '--os',
    '--packages',
    '-p', '--property', '-property',
    '-r', '--runtime',
    '--report-xunit-trx-filename',
    '--results-directory',
    '-s', '--source',
    '--tl', '-tl',
    '-v', '--verbosity',
    '--artifacts-path',
    '--filter', '--filter-trait', '--filter-not-trait',
}
_YAML_BLOCK_SCALAR_RE = re.compile(r'^([|>])([+-]?)(\d*)\s*(?:#.*)?$')
_YAML_KEY_RE = re.compile(r'^([A-Za-z0-9_-]+):(?:\s*(.*))?$')


def _strip_yaml_inline_comment(value: str) -> str:
    in_single = False
    in_double = False
    escaped = False
    index = 0
    while index < len(value):
        char = value[index]
        if in_double:
            if escaped:
                escaped = False
            elif char == '\\':
                escaped = True
            elif char == '"':
                in_double = False
        elif in_single:
            if char == "'":
                if index + 1 < len(value) and value[index + 1] == "'":
                    index += 2
                    continue
                in_single = False
        else:
            if char == '"' and (index == 0 or value[index - 1].isspace()):
                in_double = True
            elif char == "'" and (index == 0 or value[index - 1].isspace()):
                in_single = True
            elif char == '#' and (index == 0 or value[index - 1].isspace()):
                return value[:index].rstrip()
        index += 1
    return value.rstrip()


def _unquote_yaml_scalar(raw: str) -> str:
    cleaned = _strip_yaml_inline_comment(raw.strip())
    if len(cleaned) >= 2 and cleaned[0] == cleaned[-1] and cleaned[0] in ('"', "'"):
        inner = cleaned[1:-1]
        if cleaned[0] == "'":
            return inner.replace("''", "'")
        return inner
    return cleaned


def _parse_yaml_block_scalar(lines: list[str], start: int, key_indent: int, indicator: str) -> tuple[str, int]:
    match = _YAML_BLOCK_SCALAR_RE.match(indicator.strip())
    if not match:
        return _unquote_yaml_scalar(indicator), start
    style = match.group(1)
    explicit_indent = int(match.group(3)) if match.group(3) else None
    content_lines: list[str] = []
    block_indent: int | None = (key_indent + explicit_indent) if explicit_indent else None
    index = start
    while index < len(lines):
        line = lines[index]
        if not line.strip():
            content_lines.append('')
            index += 1
            continue
        indent = len(line) - len(line.lstrip(' '))
        if block_indent is None:
            if indent <= key_indent:
                break
            block_indent = indent
        elif indent < block_indent:
            break
        content_lines.append(line[block_indent:])
        index += 1
    while content_lines and content_lines[-1] == '':
        content_lines.pop()
    if style == '>':
        folded: list[str] = []
        paragraph: list[str] = []
        for entry in content_lines:
            if entry == '':
                if paragraph:
                    folded.append(' '.join(paragraph))
                    paragraph = []
                folded.append('')
            else:
                paragraph.append(entry.strip())
        if paragraph:
            folded.append(' '.join(paragraph))
        return '\n'.join(folded), index
    return '\n'.join(content_lines), index


def _parse_workflow_jobs(text: str) -> dict[str, list[dict[str, str]]]:
    lines = text.replace('\r\n', '\n').replace('\r', '\n').split('\n')
    jobs: dict[str, list[dict[str, str]]] = {}
    in_jobs = False
    current_job: str | None = None
    in_steps = False
    steps_indent: int | None = None
    current_step: dict[str, str] | None = None
    step_map_indent: int | None = None

    index = 0
    while index < len(lines):
        line = lines[index]
        stripped = line.strip()
        if not stripped or stripped.startswith('#'):
            index += 1
            continue
        indent = len(line) - len(line.lstrip(' '))
        if indent == 0:
            if re.match(r'^jobs:\s*(?:#.*)?$', line):
                in_jobs = True
                current_job = None
                in_steps = False
                current_step = None
            else:
                in_jobs = False
                current_job = None
                in_steps = False
                current_step = None
            index += 1
            continue
        if not in_jobs:
            index += 1
            continue
        if indent == 2:
            match = re.match(r'^  ([A-Za-z0-9_-]+):\s*(?:#.*)?$', line)
            if match:
                current_job = match.group(1)
                jobs[current_job] = []
                in_steps = False
                steps_indent = None
                current_step = None
                step_map_indent = None
            index += 1
            continue
        if current_job is None:
            index += 1
            continue
        if indent == 4:
            if re.match(r'^    steps:\s*(?:#.*)?$', line):
                in_steps = True
                steps_indent = 4
                current_step = None
                step_map_indent = None
            else:
                in_steps = False
                current_step = None
                step_map_indent = None
            index += 1
            continue
        if not in_steps or steps_indent is None or indent <= steps_indent:
            index += 1
            continue
        if stripped.startswith('- ') or stripped == '-':
            if step_map_indent is None or indent <= step_map_indent - 2:
                current_step = {}
                jobs[current_job].append(current_step)
                step_map_indent = indent + 2
                remainder = stripped[2:].strip() if stripped.startswith('- ') else ''
                if remainder:
                    key_match = _YAML_KEY_RE.match(remainder)
                    if key_match:
                        key, raw_value = key_match.group(1), (key_match.group(2) or '')
                        if _YAML_BLOCK_SCALAR_RE.match(raw_value.strip()):
                            value, index = _parse_yaml_block_scalar(lines, index + 1, step_map_indent, raw_value)
                            current_step[key] = value
                            continue
                        current_step[key] = _unquote_yaml_scalar(raw_value)
                index += 1
                continue
        if current_step is not None and step_map_indent is not None and indent == step_map_indent:
            key_match = _YAML_KEY_RE.match(stripped)
            if key_match:
                key, raw_value = key_match.group(1), (key_match.group(2) or '')
                if _YAML_BLOCK_SCALAR_RE.match(raw_value.strip()):
                    value, index = _parse_yaml_block_scalar(lines, index + 1, step_map_indent, raw_value)
                    current_step[key] = value
                    continue
                current_step[key] = _unquote_yaml_scalar(raw_value)
        index += 1
    return jobs


def _split_shell_commands(script: str, *, powershell: bool = False) -> list[list[str]]:
    normalized = script.replace('\r\n', '\n').replace('\r', '\n')
    normalized = re.sub(r'\\\n[ \t]*', ' ', normalized)
    if powershell:
        normalized = re.sub(r'`\n[ \t]*', ' ', normalized)
    commands: list[list[str]] = []
    for raw_line in normalized.split('\n'):
        line = raw_line.strip()
        if not line or line.startswith('#'):
            continue
        lexer = shlex.shlex(line, posix=True, punctuation_chars=';&|')
        lexer.whitespace_split = True
        lexer.commenters = '#'
        try:
            tokens = list(lexer)
        except ValueError:
            if any(marker in line for marker in ('dotnet', 'stryker_compat.py', 'happy_sharding.py', '.ps1')):
                raise
            continue
        current: list[str] = []
        for token in tokens:
            if token in (';', '&&', '||', '|'):
                if current:
                    commands.append(current)
                    current = []
            else:
                current.append(token)
        if current:
            commands.append(current)
    return commands


def _resolve_repo_relative(root: Path, raw: str, working_dir: str | None) -> str:
    cleaned = raw.replace('\\', '/').strip()
    if not cleaned:
        raise ValueError('Empty project or script path')
    if Path(cleaned).is_absolute() or re.match(r'^[A-Za-z]:/', cleaned):
        raise ValueError(f'Absolute path is not allowed: {raw}')
    base = (root / working_dir.replace('\\', '/')) if working_dir else root
    resolved = (base / cleaned).resolve()
    root_resolved = root.resolve()
    try:
        return resolved.relative_to(root_resolved).as_posix()
    except ValueError as error:
        raise ValueError(f'Path escapes repository root: {raw}') from error


def _project_reference_closure(root: Path, csproj_rel: str) -> set[str]:
    root_resolved = root.resolve()
    seen: set[str] = set()
    stack = [csproj_rel]
    while stack:
        current = stack.pop()
        if current in seen:
            continue
        full = root / current
        if not full.is_file() or full.is_symlink():
            raise ValueError(f'Missing or symlinked project file: {current}')
        resolved = full.resolve()
        try:
            resolved.relative_to(root_resolved)
        except ValueError as error:
            raise ValueError(f'Project file escapes repository root: {current}') from error
        seen.add(current)
        tree = ET.parse(resolved)
        for element in tree.iter():
            if not element.tag.endswith('ProjectReference'):
                continue
            include = element.attrib.get('Include', '').strip()
            if not include:
                continue
            normalized = include.replace('\\', '/')
            if '$(' in normalized:
                continue
            target = (resolved.parent / normalized).resolve()
            try:
                target_rel = target.relative_to(root_resolved).as_posix()
            except ValueError as error:
                raise ValueError(f'ProjectReference escapes repository root: {include}') from error
            stack.append(target_rel)
    return seen


def _dotnet_positional_args(args: list[str]) -> list[str]:
    positional: list[str] = []
    index = 0
    while index < len(args):
        token = args[index]
        if token in _DOTNET_VALUE_OPTIONS:
            index += 2
            continue
        if token.startswith('-') or (re.match(r'^/[A-Za-z?][^/]*$', token) and not token.lower().endswith(('.csproj', '.slnx', '.sln'))):
            index += 1
            continue
        positional.append(token)
        index += 1
    return positional


def _has_release_configuration_property(args: list[str]) -> bool:
    index = 0
    while index < len(args):
        token = args[index]
        prop_spec: str | None = None
        for prefix in ('-p:', '/p:', '--property:', '-property:'):
            if token.lower().startswith(prefix):
                prop_spec = token[len(prefix):]
                break
        if prop_spec is None and token.lower() in ('-p', '--property', '-property') and index + 1 < len(args):
            prop_spec = args[index + 1]
            index += 1
        if prop_spec is not None:
            for item in prop_spec.split(';'):
                key, sep, value = item.partition('=')
                if sep and key.strip().lower() == 'configuration' and value.strip() == 'Release':
                    return True
        index += 1
    return False


def _extract_stryker_projects(root: Path, segment: str) -> set[str]:
    config_rel = f'tests/Hexalith.FrontComposer.SourceTools.Tests/Mutation/stryker-{segment}.json'
    config_path = root / config_rel
    if not config_path.is_file():
        raise ValueError(f'Missing Stryker config: {config_rel}')
    data = json.loads(config_path.read_text(encoding='utf-8'))['stryker-config']
    projects = {data['project'].replace('\\', '/')}
    for test_project in data.get('test-projects', []):
        projects.add(test_project.replace('\\', '/'))
    return projects


def _extract_powershell_dotnet_projects(root: Path, script_rel: str) -> set[str]:
    script_path = root / script_rel
    if not script_path.is_file():
        raise ValueError(f'Missing PowerShell script: {script_rel}')
    projects: set[str] = set()
    for tokens in _split_shell_commands(script_path.read_text(encoding='utf-8'), powershell=True):
        if 'dotnet' not in tokens:
            continue
        dotnet_idx = tokens.index('dotnet')
        if dotnet_idx + 1 >= len(tokens):
            continue
        subcommand = tokens[dotnet_idx + 1]
        if subcommand not in ('build', 'test', 'run', 'publish'):
            continue
        for target in _dotnet_positional_args(tokens[dotnet_idx + 2:]):
            if target.lower().endswith('.csproj'):
                projects.add(_resolve_repo_relative(root, target, None))
    return projects


def audit_mutation_nightly_restores(workflow_text: str, root: Path = ROOT) -> tuple[dict[str, dict[str, set[str]]], list[str]]:
    errors: list[str] = []
    summary: dict[str, dict[str, set[str]]] = {}
    jobs = _parse_workflow_jobs(workflow_text)
    if not jobs:
        return summary, ['Workflow contains no parseable jobs.']

    for job_name, steps in jobs.items():
        restored_closure: set[str] = set()
        direct_restores: set[str] = set()
        required_projects: set[str] = set()

        for step_index, step in enumerate(steps):
            run_body = step.get('run')
            if not run_body:
                continue
            step_label = step.get('name') or f'step #{step_index + 1}'
            working_dir = step.get('working-directory')
            is_pwsh = step.get('shell', '').strip().lower() == 'pwsh'
            try:
                commands = _split_shell_commands(run_body, powershell=is_pwsh)
            except ValueError as error:
                errors.append(f"{job_name} / '{step_label}': failed to parse command line: {error}")
                continue

            for tokens in commands:
                dotnet_idx = next((idx for idx, tok in enumerate(tokens) if tok == 'dotnet' or tok.endswith('/dotnet')), None)
                if dotnet_idx is not None:
                    subcommand = tokens[dotnet_idx + 1] if dotnet_idx + 1 < len(tokens) else ''
                    rest_args = tokens[dotnet_idx + 2:]
                    if subcommand == 'restore':
                        solution_tokens = [tok for tok in rest_args if tok.lower().endswith(('.slnx', '.sln'))]
                        if solution_tokens:
                            errors.append(
                                f"{job_name} / '{step_label}': solution-wide dotnet restore is forbidden ({', '.join(solution_tokens)})."
                            )
                            continue
                        targets = _dotnet_positional_args(rest_args)
                        if not targets:
                            errors.append(
                                f"{job_name} / '{step_label}': bare dotnet restore without an explicit .csproj target is forbidden."
                            )
                            continue
                        if not _has_release_configuration_property(rest_args):
                            errors.append(
                                f"{job_name} / '{step_label}': project-scoped dotnet restore must pass -p:Configuration=Release."
                            )
                        for target in targets:
                            if not target.lower().endswith('.csproj'):
                                errors.append(
                                    f"{job_name} / '{step_label}': dotnet restore target must be a .csproj file, got '{target}'."
                                )
                                continue
                            try:
                                rel = _resolve_repo_relative(root, target, working_dir)
                                closure = _project_reference_closure(root, rel)
                            except ValueError as error:
                                errors.append(f"{job_name} / '{step_label}': {error}")
                                continue
                            direct_restores.add(rel)
                            restored_closure.update(closure)
                    elif subcommand in ('build', 'test'):
                        targets = _dotnet_positional_args(rest_args)
                        if not targets:
                            errors.append(
                                f"{job_name} / '{step_label}': bare dotnet {subcommand} without an explicit .csproj target is forbidden."
                            )
                        for target in targets:
                            if target.lower().endswith(('.slnx', '.sln')):
                                errors.append(
                                    f"{job_name} / '{step_label}': solution-wide dotnet {subcommand} is forbidden ({target})."
                                )
                            elif target.lower().endswith('.csproj'):
                                try:
                                    rel = _resolve_repo_relative(root, target, working_dir)
                                except ValueError as error:
                                    errors.append(f"{job_name} / '{step_label}': {error}")
                                    continue
                                if not (root / rel).is_file():
                                    errors.append(f"{job_name} / '{step_label}': missing project file '{rel}'.")
                                    continue
                                required_projects.add(rel)
                                if rel not in restored_closure:
                                    errors.append(
                                        f"{job_name} / '{step_label}': project '{rel}' is used by dotnet {subcommand} without a prior project-scoped dotnet restore covering it."
                                    )

                for tok_idx, token in enumerate(tokens):
                    normalized_tok = token.replace('\\', '/')
                    if normalized_tok.endswith('.py'):
                        try:
                            py_rel = _resolve_repo_relative(root, normalized_tok, working_dir)
                        except ValueError:
                            py_rel = normalized_tok
                        if py_rel == 'eng/stryker_compat.py' and tok_idx + 2 < len(tokens) and tokens[tok_idx + 1] == 'run':
                            segment = tokens[tok_idx + 2]
                            try:
                                stryker_projects = _extract_stryker_projects(root, segment)
                            except ValueError as error:
                                errors.append(f"{job_name} / '{step_label}': {error}")
                                continue
                            for proj in sorted(stryker_projects):
                                if not (root / proj).is_file():
                                    errors.append(f"{job_name} / '{step_label}': missing Stryker project '{proj}'.")
                                    continue
                                required_projects.add(proj)
                                if proj not in restored_closure:
                                    errors.append(
                                        f"{job_name} / '{step_label}': Stryker target/test project '{proj}' (segment '{segment}') is not covered by a prior project-scoped dotnet restore."
                                    )
                        elif py_rel == '.github/happy-sharding/happy_sharding.py' and tok_idx + 1 < len(tokens) and tokens[tok_idx + 1] == 'capture':
                            try:
                                stryker_projects = _extract_stryker_projects(root, 'happy-path')
                            except ValueError as error:
                                errors.append(f"{job_name} / '{step_label}': {error}")
                                continue
                            for proj in sorted(stryker_projects):
                                if not (root / proj).is_file():
                                    errors.append(f"{job_name} / '{step_label}': missing Happy-path Stryker project '{proj}'.")
                                    continue
                                required_projects.add(proj)
                                if proj not in restored_closure:
                                    errors.append(
                                        f"{job_name} / '{step_label}': Happy-path Stryker project '{proj}' is not covered by a prior project-scoped dotnet restore."
                                    )
                    elif normalized_tok.endswith('.ps1'):
                        try:
                            script_rel = _resolve_repo_relative(root, normalized_tok, working_dir)
                        except ValueError:
                            continue
                        if not (root / script_rel).is_file():
                            continue
                        for proj in sorted(_extract_powershell_dotnet_projects(root, script_rel)):
                            if not (root / proj).is_file():
                                errors.append(f"{job_name} / '{step_label}': script '{script_rel}' references missing project '{proj}'.")
                                continue
                            required_projects.add(proj)
                            if proj not in restored_closure:
                                errors.append(
                                    f"{job_name} / '{step_label}': script '{script_rel}' runs dotnet against '{proj}' without a prior project-scoped dotnet restore covering it."
                                )

        if required_projects and not direct_restores:
            errors.append(f"{job_name}: requires projects {sorted(required_projects)} but has no project-scoped dotnet restore step.")
        summary[job_name] = {
            'direct_restores': direct_restores,
            'restored_closure': restored_closure,
            'required_projects': required_projects,
        }

    return summary, errors


class MutationNightlyProjectScopedRestoreTests(unittest.TestCase):
    WORKFLOW_PATH = ROOT / '.github/workflows/mutation-property-nightly.yml'
    SOURCE_TOOLS_TESTS = 'tests/Hexalith.FrontComposer.SourceTools.Tests/Hexalith.FrontComposer.SourceTools.Tests.csproj'
    SOURCE_TOOLS = 'src/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.csproj'
    SHELL_TESTS = 'tests/Hexalith.FrontComposer.Shell.Tests/Hexalith.FrontComposer.Shell.Tests.csproj'

    def workflow_text(self) -> str:
        return self.WORKFLOW_PATH.read_text(encoding='utf-8')

    def testLiveWorkflowUsesOnlyProjectScopedReleaseRestoresCoveringEveryBuiltMutatedAndTestedProject(self):
        text = self.workflow_text()
        summary, errors = audit_mutation_nightly_restores(text, ROOT)
        self.assertEqual(errors, [], '\n'.join(errors))
        self.assertEqual(
            set(summary),
            {'source-tools-mutation-segment', 'source-tools-mutation', 'lifecycle-properties'},
        )
        self.assertEqual(summary['source-tools-mutation-segment']['direct_restores'], {self.SOURCE_TOOLS_TESTS})
        self.assertEqual(
            summary['source-tools-mutation-segment']['required_projects'],
            {self.SOURCE_TOOLS, self.SOURCE_TOOLS_TESTS},
        )
        self.assertEqual(summary['source-tools-mutation']['direct_restores'], {self.SOURCE_TOOLS_TESTS})
        self.assertEqual(summary['source-tools-mutation']['required_projects'], {self.SOURCE_TOOLS_TESTS})
        self.assertEqual(summary['lifecycle-properties']['direct_restores'], {self.SHELL_TESTS})
        self.assertEqual(summary['lifecycle-properties']['required_projects'], {self.SHELL_TESTS})
        for job_info in summary.values():
            for csproj in job_info['direct_restores'] | job_info['required_projects']:
                self.assertTrue((ROOT / csproj).is_file(), f'Missing on disk: {csproj}')

    def testGuardIgnoresCommentsMentioningSolutionRestoreAndAllowsDotnetToolRestore(self):
        text = self.workflow_text().replace(
            '          dotnet tool restore',
            '          # Never run dotnet restore Hexalith.FrontComposer.slnx here.\n          dotnet tool restore',
            1,
        )
        _, errors = audit_mutation_nightly_restores(text, ROOT)
        self.assertEqual(errors, [], '\n'.join(errors))

    def testNegativeControlsRejectSolutionWideBareMissingOrMisorderedRestores(self):
        baseline = self.workflow_text()
        cases = [
            (
                'solution-wide-restore',
                baseline.replace(
                    f'dotnet restore {self.SOURCE_TOOLS_TESTS} -p:Configuration=Release',
                    'dotnet restore Hexalith.FrontComposer.slnx -p:Configuration=Release',
                    1,
                ),
                'solution-wide dotnet restore is forbidden',
            ),
            (
                'bare-restore',
                baseline.replace(
                    f'dotnet restore {self.SHELL_TESTS} -p:Configuration=Release',
                    'dotnet restore',
                    1,
                ),
                'bare dotnet restore without an explicit .csproj target is forbidden',
            ),
            (
                'missing-release-configuration-property',
                baseline.replace(
                    f'dotnet restore {self.SHELL_TESTS} -p:Configuration=Release',
                    f'dotnet restore {self.SHELL_TESTS}',
                    1,
                ),
                'must pass -p:Configuration=Release',
            ),
            (
                'missing-project-restore',
                baseline.replace(
                    f'          dotnet restore {self.SOURCE_TOOLS_TESTS} -p:Configuration=Release\n',
                    '',
                    1,
                ),
                'without a prior project-scoped dotnet restore covering it',
            ),
            (
                'unrelated-project-restore-does-not-cover-sourcetools-or-stryker',
                baseline.replace(
                    f'dotnet restore {self.SOURCE_TOOLS_TESTS} -p:Configuration=Release',
                    'dotnet restore src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj -p:Configuration=Release',
                    1,
                ),
                'Stryker',
            ),
            (
                'unrelated-project-restore-does-not-cover-lifecycle-properties',
                baseline.replace(
                    f'dotnet restore {self.SHELL_TESTS} -p:Configuration=Release',
                    'dotnet restore src/Hexalith.FrontComposer.Contracts/Hexalith.FrontComposer.Contracts.csproj -p:Configuration=Release',
                    1,
                ),
                'eng/run-lifecycle-property-suite.ps1',
            ),
            (
                'nonexistent-project-path',
                baseline.replace(
                    f'dotnet restore {self.SHELL_TESTS} -p:Configuration=Release',
                    'dotnet restore tests/Does.Not.Exist/Does.Not.Exist.csproj -p:Configuration=Release',
                    1,
                ),
                'Missing or symlinked project file',
            ),
            (
                'absolute-path-restore',
                baseline.replace(
                    f'dotnet restore {self.SHELL_TESTS} -p:Configuration=Release',
                    'dotnet restore /tmp/Hexalith.FrontComposer.Shell.Tests.csproj -p:Configuration=Release',
                    1,
                ),
                'Absolute path is not allowed',
            ),
            (
                'restore-after-no-restore-build',
                baseline.replace(
                    '      - name: Restore tools and packages\n'
                    '        run: |\n'
                    '          dotnet tool restore\n'
                    f'          dotnet restore {self.SOURCE_TOOLS_TESTS} -p:Configuration=Release\n'
                    '\n'
                    '      - name: Build authenticated private mutation tool\n'
                    '        run: python3 eng/stryker_compat.py prepare\n'
                    '\n'
                    '      - name: Build SourceTools tests\n'
                    f'        run: dotnet build {self.SOURCE_TOOLS_TESTS} --configuration Release --no-restore',
                    '      - name: Build authenticated private mutation tool\n'
                    '        run: python3 eng/stryker_compat.py prepare\n'
                    '\n'
                    '      - name: Build SourceTools tests\n'
                    f'        run: dotnet build {self.SOURCE_TOOLS_TESTS} --configuration Release --no-restore\n'
                    '\n'
                    '      - name: Restore tools and packages\n'
                    '        run: |\n'
                    '          dotnet tool restore\n'
                    f'          dotnet restore {self.SOURCE_TOOLS_TESTS} -p:Configuration=Release',
                    1,
                ),
                'without a prior project-scoped dotnet restore covering it',
            ),
        ]
        for label, mutated, expected_fragment in cases:
            with self.subTest(case=label):
                self.assertNotEqual(mutated, baseline, f'Mutation {label} did not alter workflow text')
                _, errors = audit_mutation_nightly_restores(mutated, ROOT)
                self.assertTrue(errors, f'Expected audit failure for {label}')
                self.assertIn(expected_fragment, '\n'.join(errors))


if __name__ == '__main__':
    unittest.main(verbosity=2)
