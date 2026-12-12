import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import {
    CliUsageError,
    defaultPackPath,
    parseCliArgs,
    resolveGitHead,
    validateEvidencePack,
} from '../../eng/validate-accessibility-evidence-pack.mjs';

const packPath = fileURLToPath(new URL('../../docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md', import.meta.url));
const cli = fileURLToPath(new URL('../../eng/validate-accessibility-evidence-pack.mjs', import.meta.url));
const commit = 'e'.repeat(40);
const heading = '## Machine-Readable Classification';
const yaml = `evidence_pack_version: "fixture"
owner_story: "test"
final_classification: "blocked"
classification_reason: "Manual evidence pending."
release_candidate:
  branch_or_tag: "example"
  commit: "${commit}"
  freshness_rule: "Revalidate on candidate change."
residual_gates: ["DEVICE-PHONE-FALLBACK"]
blockers: ["Manual evidence pending."]
accepted_constraints: []
post_v1_roadmap_refs: []
sign_off_refs: []
stakeholder_sign_offs:
  STAKEHOLDER-PRODUCT: { role: Product, status: pending, date: null, scope: test, evidence_ref: null }
  STAKEHOLDER-QUALITY: { role: Quality/Test, status: pending, date: null, scope: test, evidence_ref: null }
  STAKEHOLDER-RELEASE-OWNER: { role: Release Owner, status: pending, date: null, scope: test, evidence_ref: null }
  STAKEHOLDER-ACCESSIBILITY: { role: Accessibility/Stakeholder, status: pending, date: null, scope: test, evidence_ref: null }
sanitization_status: "pending"
`;

function machineReadableMarkdown(body = yaml, marker = '```') {
    return `# Example\n\n${heading}\n\n${marker}yaml\n${body}${marker}\n`;
}

function markdown(body = yaml, marker = '```', status = 'blocked') {
    return `${machineReadableMarkdown(body, marker)}\n## Final Release Classification\n\nFinal classification: \`${status}\`\n`;
}

test('validates the committed pack and conventional CRLF, backtick and tilde fences', () => {
    assert.doesNotThrow(() => validateEvidencePack(readFileSync(packPath, 'utf8')));
    assert.doesNotThrow(() => validateEvidencePack(markdown().replaceAll('\n', '\r\n')));
    assert.doesNotThrow(() => validateEvidencePack(markdown(yaml, '~~~~')));
});

test('accepts both documented non-blocked shapes after substituting a bound fixture commit', () => {
    const readme = readFileSync(new URL('../../docs/accessibility-verification/README.md', import.meta.url), 'utf8');
    const examples = [...readme.matchAll(/^```yaml\r?\n([\s\S]*?)^```$/gmu)];
    assert.equal(examples.length, 2);
    const statuses = ['ready', 'ready-with-accepted-constraints'];
    for (const [index, [, body]] of examples.entries()) {
        assert.doesNotThrow(() => validateEvidencePack(markdown(body.replace('0'.repeat(40), commit), '```', statuses[index])));
    }
});

test('requires passed sanitization for either non-blocked classification', () => {
    const readme = readFileSync(new URL('../../docs/accessibility-verification/README.md', import.meta.url), 'utf8');
    const examples = readme.matchAll(/^```yaml\r?\n([\s\S]*?)^```$/gmu);
    const statuses = ['ready', 'ready-with-accepted-constraints'];
    for (const [index, [, body]] of [...examples].entries()) {
        const candidate = body.replace('0'.repeat(40), commit);
        for (const sanitization of ['pending', 'failed']) {
            const incomplete = candidate.replace(/^sanitization_status: [^\r\n]+/mu, `sanitization_status: "${sanitization}"`);
            assert.throws(() => validateEvidencePack(markdown(incomplete, '```', statuses[index])),
                /non-blocked classification requires sanitization_status to be passed/u);
        }
    }
});

test('requires an exact sanitization status even in a blocked pack', () => {
    const status = 'sanitization_status: "pending"';
    for (const allowed of ['"passed"', '"pending"', '"failed"']) {
        assert.doesNotThrow(() => validateEvidencePack(markdown(yaml.replace(status, `sanitization_status: ${allowed}`))));
    }
    for (const invalid of ['"pending review"', '"Passed"', '" passed "', '""', 'null', 'true', '[passed]']) {
        assert.throws(() => validateEvidencePack(markdown(yaml.replace(status, `sanitization_status: ${invalid}`))),
            /sanitization_status must be one of/u);
    }
    assert.throws(() => validateEvidencePack(markdown(yaml.replace(`${status}\n`, ''))),
        /sanitization_status is required/u);
});

test('does not mistake a heading nested in another code fence for the real section', () => {
    const example = `\`\`\`\`markdown\n${markdown(yaml.replace('blocked', 'invalid'))}\`\`\`\`\n`;
    assert.doesNotThrow(() => validateEvidencePack(`${example}\n${markdown()}`));
    assert.throws(() => validateEvidencePack(example), /expected exactly one/u);
});

test('handles Setext headings and ignores HTML comments and lower sections', () => {
    const commented = `<!--\n${markdown()}-->\n`;
    assert.throws(() => validateEvidencePack(commented), /expected exactly one/u);
    assert.doesNotThrow(() => validateEvidencePack(commented + markdown().replace(heading,
        'Machine-Readable Classification\n-------------------------------')));
    const outside = markdown().replace('```yaml', 'Other Section\n=============\n\n```yaml');
    assert.throws(() => validateEvidencePack(outside), /expected exactly one fenced YAML block/u);
});

test('rejects duplicate sections, duplicate YAML blocks and an unclosed block', () => {
    assert.throws(() => validateEvidencePack(`${markdown()}\n${markdown().slice('# Example\n\n'.length)}`), /expected exactly one/u);
    assert.throws(() => validateEvidencePack(`${machineReadableMarkdown()}\n\`\`\`yaml\n${yaml}\`\`\`\n`), /expected exactly one/u);
    assert.throws(() => validateEvidencePack(machineReadableMarkdown().slice(0, -4)), /expected exactly one/u);
});

test('rejects duplicate mapping keys and malformed or multiple YAML documents', () => {
    assert.throws(() => validateEvidencePack(markdown(`${yaml}owner_story: other\n`)), /duplicate mapping key/u);
    assert.throws(() => validateEvidencePack(markdown(yaml.replace('role: Product, status:', 'role: Product, role: other, status:'))), /duplicate mapping key/u);
    assert.throws(() => validateEvidencePack(markdown(yaml.replace('final_classification:', 'final_classification'))), /invalid YAML/u);
    assert.throws(() => validateEvidencePack(markdown(`${yaml}---\nextra: document\n`)), /invalid YAML/u);
});

test('rejects missing and mistyped fields, invented statuses and unexpected merge keys', () => {
    const badFields = [
        [yaml.replace('release_candidate:', 'release-candidate:'), /release_candidate is required/u],
        [yaml.replace('blockers: ["Manual evidence pending."]', 'blockers: "pending"'), /blockers must be an array/u],
        [yaml.replace('accepted_constraints: []', 'accepted_constraints: [false]'), /accepted_constraints\[0\] must be a non-empty string/u],
        [yaml.replace('final_classification: "blocked"', 'final_classification: "approved"'), /final_classification must be one/u],
        [yaml.replace('role: Product, status: pending', 'role: Product, status: true'), /status must be pending or signed/u],
        [yaml.replace('role: Product', 'role: Quality/Test'), /role must be Product/u],
        [yaml.replace('date: null, scope:', 'date: "2026-12-08", scope:'), /must be null when pending/u],
        [yaml.replace('  freshness_rule:', '  <<: { other: false }\n  freshness_rule:'), /release_candidate has unexpected keys/u],
    ];
    for (const [body, problem] of badFields) assert.throws(() => validateEvidencePack(markdown(body)), problem);
});

test('rejects YAML keys that coerce a sequence to a required field name', () => {
    for (const body of [
        yaml.replace('owner_story:', '[owner_story]:'),
        yaml.replace('owner_story: "test"', '? [owner_story]\n: "test"'),
        yaml.replace('owner_story: "test"', '? [owner_story] # comment\n: "test"'),
        yaml.replace('owner_story: "test"\n', '').replace('residual_gates: ["DEVICE-PHONE-FALLBACK"]',
            'residual_gates: &names [owner_story]\n? *names\n: "test"'),
        yaml.replace('role: Product', '[role]: Product'),
    ]) {
        assert.throws(() => validateEvidencePack(markdown(body)), /YAML mapping keys must be strings/u);
    }
});

test('requires a valid string date and bound candidate for a signed entry', () => {
    const signed = yaml.replace('status: pending, date: null, scope: test, evidence_ref: null',
        'status: signed, date: "2026-12-08", scope: test, evidence_ref: approval.md')
        .replace('sign_off_refs: []', 'sign_off_refs: [approval.md]');
    assert.doesNotThrow(() => validateEvidencePack(markdown(signed)));
    assert.throws(() => validateEvidencePack(markdown(signed.replace('"2026-12-08"', '2026-12-08'))), /date must be a YYYY-MM-DD string/u);
    assert.throws(() => validateEvidencePack(markdown(signed.replace('"2026-12-08"', '"2026-02-31"'))), /calendar date/u);
    assert.throws(() => validateEvidencePack(markdown(signed.replace('evidence_ref: approval.md', 'evidence_ref: false'))), /evidence_ref must be a non-empty string/u);
    assert.throws(() => validateEvidencePack(markdown(signed.replace(commit, 'unbound'))), /requires an immutable release_candidate.commit when signed/u);
    assert.throws(() => validateEvidencePack(markdown(yaml.replace(commit, 'unbound').replace('"blocked"', '"ready"'))), /or unbound in a blocked pack/u);
});

test('checks approval reference order and obvious non-blocked contradictions', () => {
    const signed = yaml.replaceAll('date: null, scope: test, evidence_ref: null',
        'date: "2026-12-08", scope: test, evidence_ref: approval.md')
        .replaceAll('status: pending', 'status: signed')
        .replace('scope: test, evidence_ref: approval.md', 'scope: test, evidence_ref: product.md')
        .replace('sign_off_refs: []', 'sign_off_refs: [product.md, approval.md, approval.md, approval.md]');
    const ready = signed.replace('final_classification: "blocked"', 'final_classification: "ready"');
    assert.throws(() => validateEvidencePack(markdown(signed.replace('product.md, approval.md', 'approval.md, product.md'))), /canonical gate order/u);
    assert.throws(() => validateEvidencePack(markdown(ready)), /no blockers/u);
    assert.throws(() => validateEvidencePack(markdown(ready.replace('blockers: ["Manual evidence pending."]', 'blockers: []'))), /must not have residual gates/u);
    assert.throws(() => validateEvidencePack(markdown(yaml.replace('final_classification: "blocked"', 'final_classification: "ready"')
        .replace('blockers: ["Manual evidence pending."]', 'blockers: []'))), /requires all four sign-offs/u);
});

test('requires a valid final-classification paragraph that matches the YAML', () => {
    const written = 'Final classification: `blocked`';
    assert.throws(() => validateEvidencePack(machineReadableMarkdown()), /expected exactly one ## Final Release Classification/u);
    assert.throws(() => validateEvidencePack(markdown().replace(written, 'Other discussion.')), /expected exactly one Final classification paragraph/u);
    assert.throws(() => validateEvidencePack(markdown().replace('## Final Release Classification', '### Final Release Classification')), /expected exactly one ##/u);
    for (const invalid of ['Final classification: blocked', 'Final classification `blocked`',
        'Final classification: `unrecognized`', 'Final classification: `blocked` or `ready`']) {
        assert.throws(() => validateEvidencePack(markdown().replace(written, invalid)), /one supported status formatted as inline code/u);
    }
    assert.throws(() => validateEvidencePack(markdown(yaml, '```', 'ready')), /does not match YAML final_classification/u);
});

test('rejects repeated declarations but ignores examples, HTML comments and other sections', () => {
    const valid = markdown();
    const otherStatus = 'Final classification: `ready`';
    assert.throws(() => validateEvidencePack(`${valid}\n${otherStatus}\n`), /expected exactly one Final classification paragraph/u);
    assert.throws(() => validateEvidencePack(`${valid}\nFinal classification: \`blocked\`\n`), /expected exactly one Final classification paragraph/u);
    assert.throws(() => validateEvidencePack(`${valid}${otherStatus}\n`), /one supported status formatted as inline code/u);
    assert.throws(() => validateEvidencePack(`${valid}\n## Final Release Classification\n\n${otherStatus}\n`), /expected exactly one ##/u);
    assert.doesNotThrow(() => validateEvidencePack(`${valid}\n<!--\n${otherStatus}\n-->\n\n\`\`\`markdown\n${otherStatus}\n\`\`\`\n`));
    assert.doesNotThrow(() => validateEvidencePack(`${valid}\n## History\n\n${otherStatus}\n`));
    assert.doesNotThrow(() => validateEvidencePack(valid.replace('Final classification: `blocked`', 'Final classification: `blocked`. <!-- note -->')));
    assert.doesNotThrow(() => validateEvidencePack(valid.replace('Final classification: `blocked`', 'Final classification: <!-- note --> `blocked`')));
});

test('joins label pieces around inline comments and only considers leading direct prose', () => {
    const valid = markdown();
    const commentSplit = 'Final <!-- note -->classification: `blocked`';
    const label = 'Final classification: `blocked`';
    assert.doesNotThrow(() => validateEvidencePack(valid.replace(label, commentSplit)));
    assert.throws(() => validateEvidencePack(`${valid}\n${commentSplit.replace('`blocked`', '`ready`')}\n`), /expected exactly one Final classification paragraph/u);
    assert.doesNotThrow(() => validateEvidencePack(`${valid}\nWrite **Final classification:** only after review.\n`));
    assert.doesNotThrow(() => validateEvidencePack(`${valid}\n### Example\n\nFinal classification: \`ready\`\n`));
    assert.throws(() => validateEvidencePack(valid.replace(label, `### Example\n\n${label}`)), /expected exactly one Final classification paragraph/u);
});

test('CLI validates the real pack and fails closed without echoing invalid YAML contents', () => {
    const real = spawnSync(process.execPath, [cli, packPath], { encoding: 'utf8' });
    assert.equal(real.status, 0, real.stderr);
    assert.match(real.stdout, /YAML schema and final classification are valid/u);

    const directory = mkdtempSync(join(tmpdir(), 'frontcomposer-a11y-pack-'));
    try {
        const path = join(directory, 'invalid.md');
        writeFileSync(path, markdown(`${yaml}classification_reason: SENSITIVE_INVALID_YAML_FIXTURE\n`));
        const bad = spawnSync(process.execPath, [cli, path], { encoding: 'utf8' });
        assert.equal(bad.status, 1);
        assert.match(bad.stderr, /duplicate mapping key/u);
        assert.doesNotMatch(bad.stderr, /SENSITIVE_INVALID_YAML_FIXTURE/u);

        writeFileSync(path, markdown(yaml, '```', 'ready'));
        const conflict = spawnSync(process.execPath, [cli, path], { encoding: 'utf8' });
        assert.equal(conflict.status, 1);
        assert.match(conflict.stderr, /does not match YAML final_classification/u);
    } finally {
        rmSync(directory, { recursive: true, force: true });
    }
});

function readyPack({ sha = commit, branchOrTag = 'release/v1.0.0', date = '2026-05-20', scope = 'Release readiness', evidenceRef = 'approvals/signoff.md' } = {}) {
    const body = `evidence_pack_version: "fixture-ready.v1"
owner_story: "test"
final_classification: "ready"
classification_reason: "All required gates passed."
release_candidate:
  branch_or_tag: "${branchOrTag}"
  commit: "${sha}"
  freshness_rule: "Revalidate on candidate change."
residual_gates: []
blockers: []
accepted_constraints: []
post_v1_roadmap_refs: []
sign_off_refs:
  - "${evidenceRef}"
  - "${evidenceRef}"
  - "${evidenceRef}"
  - "${evidenceRef}"
stakeholder_sign_offs:
  STAKEHOLDER-PRODUCT: { role: Product, status: signed, date: "${date}", scope: "${scope}", evidence_ref: "${evidenceRef}" }
  STAKEHOLDER-QUALITY: { role: Quality/Test, status: signed, date: "${date}", scope: "${scope}", evidence_ref: "${evidenceRef}" }
  STAKEHOLDER-RELEASE-OWNER: { role: Release Owner, status: signed, date: "${date}", scope: "${scope}", evidence_ref: "${evidenceRef}" }
  STAKEHOLDER-ACCESSIBILITY: { role: Accessibility/Stakeholder, status: signed, date: "${date}", scope: "${scope}", evidence_ref: "${evidenceRef}" }
sanitization_status: "passed"
`;
    return markdown(body, '```', 'ready');
}

test('enforces expected commit match with case-insensitive hex normalization and rejects drift on all classifications', () => {
    const mixedCaseSha = 'Ee'.repeat(20);
    const otherSha = 'a'.repeat(40);
    const ready = readyPack({ sha: commit });
    const blockedBound = markdown();
    const committedBlockedUnbound = readFileSync(packPath, 'utf8');

    assert.doesNotThrow(() => validateEvidencePack(ready, { expectedCommit: commit }));
    assert.doesNotThrow(() => validateEvidencePack(ready, { expectedCommit: mixedCaseSha }));
    assert.doesNotThrow(() => validateEvidencePack(blockedBound, { expectedCommit: commit.toUpperCase() }));

    assert.throws(
        () => validateEvidencePack(ready, { expectedCommit: otherSha }),
        /stale evidence pack: release_candidate\.commit is "e{40}", expected "a{40}" \(4 signed stakeholder sign-off\(s\) must be revalidated or reset to pending\)/u,
    );
    assert.throws(
        () => validateEvidencePack(blockedBound, { expectedCommit: otherSha }),
        /stale evidence pack: release_candidate\.commit is "e{40}", expected "a{40}"$/u,
    );
    assert.throws(
        () => validateEvidencePack(committedBlockedUnbound, { expectedCommit: commit }),
        /stale evidence pack: release_candidate\.commit is "unbound", expected "e{40}"/u,
    );
});

test('rejects signed stakeholder scope or evidence_ref that embeds a contradicting 40-hex commit SHA without false positives on SHA-256', () => {
    const staleSha = 'b'.repeat(40);
    const sha256 = 'c'.repeat(64);

    assert.doesNotThrow(() => validateEvidencePack(readyPack({
        sha: commit,
        scope: `Release readiness for ${commit.toUpperCase()}`,
        evidenceRef: `approvals/${commit}/signoff.md`,
    })));
    assert.doesNotThrow(() => validateEvidencePack(readyPack({
        sha: commit,
        evidenceRef: `approvals/sha256-${sha256}/signoff.md`,
    })));

    assert.throws(
        () => validateEvidencePack(readyPack({
            sha: commit,
            scope: `Release readiness for ${staleSha}`,
        })),
        /stale evidence pack: stakeholder_sign_offs\.STAKEHOLDER-PRODUCT\.scope references commit "b{40}" which contradicts release_candidate\.commit "e{40}"/u,
    );
    assert.throws(
        () => validateEvidencePack(readyPack({
            sha: commit,
            evidenceRef: `approvals/${staleSha.toUpperCase()}/signoff.md`,
        })),
        /stale evidence pack: stakeholder_sign_offs\.STAKEHOLDER-PRODUCT\.evidence_ref references commit "b{40}" which contradicts release_candidate\.commit "e{40}"/u,
    );
});

test('supports --check-head via real Git HEAD and injected resolvers and enforces committer timestamp floor', () => {
    const head = resolveGitHead();
    assert.match(head.commit, /^[0-9a-f]{40}$/u);
    assert.doesNotThrow(() => validateEvidencePack(
        readyPack({ sha: head.commit, date: head.commitTimestamp.slice(0, 10) }),
        { checkHead: true },
    ));
    assert.throws(
        () => validateEvidencePack(
            readyPack({ sha: head.commit, date: '2020-01-01' }),
            { checkHead: true },
        ),
        /predates HEAD commit timestamp/u,
    );

    assert.doesNotThrow(() => validateEvidencePack(readyPack({ sha: commit, date: '2026-05-20' }), {
        checkHead: true,
        resolveHead: () => commit.toUpperCase(),
    }));

    // 2026-05-20T05:00:00Z minus 12h (UTC-12) is 2026-05-19T17:00:00Z -> earliest valid calendar date is 2026-05-19.
    assert.doesNotThrow(() => validateEvidencePack(readyPack({ sha: commit, date: '2026-05-19' }), {
        checkHead: true,
        resolveHead: () => ({ commit, commitTimestamp: '2026-05-20T05:00:00Z' }),
    }));
    assert.throws(
        () => validateEvidencePack(readyPack({ sha: commit, date: '2026-05-18' }), {
            checkHead: true,
            resolveHead: () => ({ commit, commitTimestamp: '2026-05-20T05:00:00Z' }),
        }),
        /predates HEAD commit timestamp "2026-05-20T05:00:00Z" \(earliest valid sign-off date is "2026-05-19"\)/u,
    );

    assert.throws(
        () => validateEvidencePack(readyPack({ sha: commit }), {
            checkHead: true,
            resolveHead: () => '0'.repeat(40),
        }),
        /Git HEAD commit must be a 40-character non-zero hexadecimal commit SHA/u,
    );
    assert.throws(
        () => validateEvidencePack(readyPack({ sha: commit }), {
            checkHead: true,
            resolveHead: () => null,
        }),
        /Git HEAD resolver must return/u,
    );

    const nonRepoDir = mkdtempSync(join(tmpdir(), 'frontcomposer-no-git-'));
    try {
        assert.throws(
            () => resolveGitHead(nonRepoDir),
            /unable to resolve Git HEAD commit/u,
        );
    } finally {
        rmSync(nonRepoDir, { recursive: true, force: true });
    }
});

test('enforces expected branch/tag, expected commit date floor, and max-age-days boundaries deterministically', () => {
    const pack = readyPack({ sha: commit, branchOrTag: 'release/v1.0.0', date: '2026-05-20' });

    assert.doesNotThrow(() => validateEvidencePack(pack, {
        expectedCommit: commit,
        expectedBranchOrTag: 'release/v1.0.0',
        expectedCommitDate: '2026-05-20',
        maxAgeDays: 30,
        now: '2026-06-19',
    }));
    assert.doesNotThrow(() => validateEvidencePack(pack, {
        expectedCommitDate: '2026-05-19',
        maxAgeDays: 30,
        now: '2026-06-20T01:00:00+02:00', // UTC 2026-06-19T23:00:00Z -> exactly 30 days
    }));
    // +1 calendar day ahead is within UTC+14 timezone tolerance; +2 days fails closed.
    assert.doesNotThrow(() => validateEvidencePack(pack, {
        maxAgeDays: 30,
        now: '2026-05-19T22:00:00Z',
    }));

    assert.throws(
        () => validateEvidencePack(pack, { expectedBranchOrTag: 'release/v1.0.1' }),
        /stale evidence pack: release_candidate\.branch_or_tag is "release\/v1\.0\.0", expected "release\/v1\.0\.1"/u,
    );
    assert.throws(
        () => validateEvidencePack(pack, { expectedCommitDate: '2026-05-21' }),
        /stale evidence pack: stakeholder_sign_offs\.STAKEHOLDER-PRODUCT\.date "2026-05-20" predates expected commit date "2026-05-21"/u,
    );
    assert.throws(
        () => validateEvidencePack(pack, { maxAgeDays: 30, now: '2026-06-20' }),
        /stale evidence pack: stakeholder_sign_offs\.STAKEHOLDER-PRODUCT\.date "2026-05-20" is 31 days old as of "2026-06-20", exceeding --max-age-days 30/u,
    );
    assert.throws(
        () => validateEvidencePack(pack, { maxAgeDays: 30, now: '2026-05-18' }),
        /stale evidence pack: stakeholder_sign_offs\.STAKEHOLDER-PRODUCT\.date "2026-05-20" is in the future relative to reference date "2026-05-18"/u,
    );

    // Blocked pack with all pending sign-offs has no dated approvals to expire; a blocked pack with a stale signed approval fails.
    assert.doesNotThrow(() => validateEvidencePack(readFileSync(packPath, 'utf8'), { maxAgeDays: 1, now: '2030-01-01' }));
    const blockedPartialSigned = yaml
        .replace('status: pending, date: null, scope: test, evidence_ref: null',
            'status: signed, date: "2026-04-01", scope: test, evidence_ref: approval.md')
        .replace('sign_off_refs: []', 'sign_off_refs: [approval.md]');
    assert.throws(
        () => validateEvidencePack(markdown(blockedPartialSigned), { maxAgeDays: 30, now: '2026-05-15' }),
        /exceeding --max-age-days 30/u,
    );
});

test('parseCliArgs and validateEvidencePack fail closed on unknown, missing, duplicate, malformed, or conflicting options', () => {
    const defaults = parseCliArgs([]);
    assert.equal(defaults.help, false);
    assert.equal(defaults.path, defaultPackPath);
    assert.deepEqual(defaults.options, {});

    const equalsForm = parseCliArgs([
        `--expected-commit=${commit.toUpperCase()}`,
        '--expected-branch-or-tag=release/v1.0.0',
        '--expected-commit-date=2026-05-20',
        '--max-age-days=14',
        '--now=2026-05-25T12:00:00Z',
        '--',
        '-pack.md',
    ]);
    assert.equal(equalsForm.path, '-pack.md');
    assert.equal(equalsForm.options.expectedCommit, commit);
    assert.equal(equalsForm.options.expectedBranchOrTag, 'release/v1.0.0');
    assert.equal(equalsForm.options.expectedCommitDate, '2026-05-20');
    assert.equal(equalsForm.options.maxAgeDays, 14);
    assert.equal(equalsForm.options.now, '2026-05-25T12:00:00Z');

    const badArgCases = [
        [['--unknown'], /unknown option: --unknown/u],
        [['--expected-comit', commit], /unknown option: --expected-comit/u],
        [['-x'], /unknown option: -x/u],
        [['--expected-commit'], /--expected-commit requires a value/u],
        [['--expected-commit='], /--expected-commit requires a value/u],
        [['--expected-commit', '--check-head'], /--expected-commit requires a value/u],
        [['--expected-branch-or-tag', '--check-head'], /--expected-branch-or-tag requires a value/u],
        [['--expected-branch-or-tag', '   '], /--expected-branch-or-tag must be a non-empty string/u],
        [['--expected-commit', 'not-a-sha'], /40-character non-zero hexadecimal/u],
        [['--expected-commit', '0'.repeat(40)], /40-character non-zero hexadecimal/u],
        [['--expected-commit', 'e'.repeat(39)], /40-character non-zero hexadecimal/u],
        [['--expected-commit', commit, '--check-head'], /mutually exclusive/u],
        [['--expected-commit-date', '2026-05-20', '--check-head'], /cannot be combined with --check-head/u],
        [['--expected-commit-date', '2026-02-30'], /calendar date/u],
        [['--max-age-days', '0'], /positive integer/u],
        [['--max-age-days', '-5'], /positive integer/u],
        [['--max-age-days', '3.5'], /positive integer/u],
        [['--max-age-days', '07'], /positive integer/u],
        [['--max-age-days', 'abc'], /positive integer/u],
        [['--now', '2026-05-20'], /--now requires --max-age-days/u],
        [['--max-age-days', '10', '--now', '2026-05-20T12:00:00'], /ISO-8601 timestamp with timezone/u],
        [['--max-age-days', '10', '--now', '2026-02-29T12:00:00Z'], /calendar date/u],
        [['--max-age-days', '10', '--now', '2026-05-20T24:00:00Z'], /ISO-8601 timestamp with timezone/u],
        [['--max-age-days', '10', '--now', '2026-05-20T12:00:00+24:00'], /ISO-8601 timestamp with timezone/u],
        [['--check-head=true'], /does not accept a value/u],
        [['--help=1'], /does not accept a value/u],
        [['--check-head', '--check-head'], /duplicate option: --check-head/u],
        [['--expected-commit', commit, '--expected-commit', commit], /duplicate option: --expected-commit/u],
        [['a.md', 'b.md'], /unexpected positional argument: b\.md/u],
        [[''], /evidence pack path must be a non-empty string/u],
    ];
    for (const [args, pattern] of badArgCases) {
        assert.throws(() => parseCliArgs(args), (error) => error instanceof CliUsageError && pattern.test(error.message));
    }

    assert.throws(() => validateEvidencePack(markdown(), { bogus: true }), /unknown validation option: bogus/u);
    assert.throws(() => validateEvidencePack(markdown(), null), /validation options must be a plain object/u);
    assert.throws(() => validateEvidencePack(markdown(), new Date()), /validation options must be a plain object/u);
    assert.throws(() => validateEvidencePack(markdown(), { maxAgeDays: 0 }), /positive integer/u);
    assert.throws(() => validateEvidencePack(markdown(), { now: '2026-05-20' }), /--now requires --max-age-days/u);
});

test('CLI supports default no-arg invocation, --help, staleness flags, and fail-closed exit codes', () => {
    const noArgs = spawnSync(process.execPath, [cli], { encoding: 'utf8' });
    assert.equal(noArgs.status, 0, noArgs.stderr);
    assert.match(noArgs.stdout, /YAML schema and final classification are valid/u);

    const help = spawnSync(process.execPath, [cli, '--help'], { encoding: 'utf8' });
    assert.equal(help.status, 0, help.stderr);
    assert.match(help.stdout, /--expected-commit/u);
    assert.match(help.stdout, /--check-head/u);

    const committedVsHead = spawnSync(process.execPath, [cli, '--check-head'], { encoding: 'utf8' });
    assert.equal(committedVsHead.status, 1);
    assert.match(committedVsHead.stderr, /stale evidence pack: release_candidate\.commit is "unbound"/u);

    const badFlag = spawnSync(process.execPath, [cli, '--not-a-real-flag'], { encoding: 'utf8' });
    assert.equal(badFlag.status, 2);
    assert.match(badFlag.stderr, /unknown option: --not-a-real-flag/u);

    const conflictFlags = spawnSync(process.execPath, [cli, '--expected-commit', commit, '--check-head'], { encoding: 'utf8' });
    assert.equal(conflictFlags.status, 2);
    assert.match(conflictFlags.stderr, /mutually exclusive/u);

    const directory = mkdtempSync(join(tmpdir(), 'frontcomposer-a11y-staleness-'));
    try {
        const head = resolveGitHead();
        const freshPath = join(directory, 'ready.md');
        writeFileSync(freshPath, readyPack({
            sha: head.commit,
            branchOrTag: 'release/v1.0.0',
            date: head.commitTimestamp.slice(0, 10),
        }));

        const passHead = spawnSync(process.execPath, [cli, '--check-head', '--expected-branch-or-tag', 'release/v1.0.0', freshPath], { encoding: 'utf8' });
        assert.equal(passHead.status, 0, passHead.stderr);
        assert.match(passHead.stdout, /staleness checks are valid/u);

        const passExpected = spawnSync(process.execPath, [
            cli,
            freshPath,
            `--expected-commit=${head.commit.toUpperCase()}`,
            '--expected-commit-date',
            head.commitTimestamp.slice(0, 10),
            '--max-age-days',
            '7',
            '--now',
            head.commitTimestamp,
        ], { encoding: 'utf8' });
        assert.equal(passExpected.status, 0, passExpected.stderr);
        assert.match(passExpected.stdout, /staleness checks are valid/u);

        const staleCommit = spawnSync(process.execPath, [cli, freshPath, '--expected-commit', 'f'.repeat(40)], { encoding: 'utf8' });
        assert.equal(staleCommit.status, 1);
        assert.match(staleCommit.stderr, /stale evidence pack: release_candidate\.commit/u);
    } finally {
        rmSync(directory, { recursive: true, force: true });
    }
});
