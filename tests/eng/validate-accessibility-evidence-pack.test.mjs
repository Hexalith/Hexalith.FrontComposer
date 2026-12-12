import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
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
    validateEvidenceReference,
    verifyExternalEvidenceLinks,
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

function manifestSection(rows) {
    return [
        '## Evidence Manifest',
        '',
        '| Artifact id | Artifact type | Source | Path or immutable ref | Retention owner | Checksum or immutable ref | Sanitization result | Approved exceptions |',
        '| --- | --- | --- | --- | --- | --- | --- | --- |',
        ...rows,
        '',
    ].join('\n');
}

test('accepts trusted immutable GitHub URLs and normalized repo-relative paths in sign-offs and manifests', () => {
    const validExternalUrls = [
        'https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345',
        'https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345/attempts/2',
        'https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345/jobs/67890',
        'https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345/artifacts/999',
        'https://github.com/Hexalith/Hexalith.FrontComposer/releases/tag/v1.0.0',
        'https://github.com/Hexalith/Hexalith.FrontComposer/releases/tag/v1.0.0-rc.1+build.4',
        `https://github.com/Hexalith/Hexalith.FrontComposer/commit/${commit}`,
        `https://github.com/Hexalith/Hexalith.FrontComposer/blob/${commit}/docs/accessibility-verification/README.md`,
        `https://github.com/Hexalith/Hexalith.FrontComposer/blob/${commit}/docs/accessibility-verification/README.md#L10-L20`,
        'https://github.com/Hexalith/Hexalith.FrontComposer/pull/42',
        'https://github.com/Hexalith/Hexalith.FrontComposer/pull/42#pullrequestreview-123456',
        `https://github.com/Hexalith/Hexalith.FrontComposer/pull/42/commits/${commit}`,
        'https://github.com/Hexalith/Hexalith.FrontComposer/issues/42',
        'https://github.com/Hexalith/Hexalith.FrontComposer/issues/42#issuecomment-789',
        'https://github.com/Hexalith/Hexalith.FrontComposer/discussions/42#discussioncomment-321',
        'https://GITHUB.COM/hexalith/hexalith.frontcomposer/pull/42',
        'HTTPS://GITHUB.COM/Hexalith/Hexalith.FrontComposer/pull/42',
    ];

    for (const url of validExternalUrls) {
        const result = validateEvidenceReference(url, 'evidence_ref');
        assert.equal(result.kind, 'external-url');
        assert.doesNotThrow(() => validateEvidencePack(readyPack({ sha: commit, evidenceRef: url })));
    }

    const validRepoPaths = [
        'docs/accessibility-verification/README.md',
        'docs/accessibility-verification/README.md#trusted-evidence-references-and-link-rot-verification',
        'approvals/signoff.md',
        `approvals/${commit}/signoff.md`,
    ];

    for (const repoPath of validRepoPaths) {
        const result = validateEvidenceReference(repoPath, 'evidence_ref');
        assert.equal(result.kind, 'repo-path');
        assert.doesNotThrow(() => validateEvidencePack(readyPack({ sha: commit, evidenceRef: repoPath })));
    }

    const packWithManifest = `${readyPack({
        sha: commit,
        evidenceRef: 'https://github.com/Hexalith/Hexalith.FrontComposer/pull/42#pullrequestreview-123',
    })}\n${manifestSection([
        '| EV-1 | Markdown | Story 12.5 | `docs/accessibility-verification/README.md` | Release Owner | Git SHA | Passed | None |',
        `| EV-2 | CI Run | GitHub Actions | [Run 12345](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345) | Quality | SHA-256 | Passed | None |`,
        `| EV-3 | Blob | GitHub | https://github.com/Hexalith/Hexalith.FrontComposer/blob/${commit}/docs/accessibility-verification/manual-log-template.md | Release Owner | Git SHA | Passed | None |`,
    ])}`;

    const validated = validateEvidencePack(packWithManifest);
    assert.equal(validated.evidenceReferences.length, 7);
});

test('rejects untrusted domains, wrong repos, insecure schemes, credentials, mutable refs, query leaks, and path traversal', () => {
    const rejectedCases = [
        ['https://example.com/evidence.md', /untrusted host/u],
        ['https://pastebin.com/raw/abc123', /untrusted host/u],
        ['https://bit.ly/frontcomposer-a11y', /untrusted host/u],
        ['https://raw.githubusercontent.com/Hexalith/Hexalith.FrontComposer/main/README.md', /untrusted host/u],
        ['https://gist.github.com/Hexalith/12345', /untrusted host/u],
        ['https://github.com.evil.com/Hexalith/Hexalith.FrontComposer/pull/42', /untrusted host/u],
        ['https://github.com./Hexalith/Hexalith.FrontComposer/pull/42', /untrusted host/u],
        ['https://github.com/other/repo/pull/42', /untrusted repository "other\/repo"/u],
        ['https://github.com/Hexalith/Hexalith.EventStore/pull/42', /untrusted repository/u],
        ['http://github.com/Hexalith/Hexalith.FrontComposer/pull/42', /must use HTTPS/u],
        ['HTTP://github.com/Hexalith/Hexalith.FrontComposer/pull/42', /must use HTTPS/u],
        ['https://user:pass@github.com/Hexalith/Hexalith.FrontComposer/pull/42', /embedded credentials/u],
        ['https://token@github.com/Hexalith/Hexalith.FrontComposer/pull/42', /embedded credentials/u],
        ['https://@github.com/Hexalith/Hexalith.FrontComposer/pull/42', /embedded credentials/u],
        ['https://github.com:443/Hexalith/Hexalith.FrontComposer/pull/42', /explicit port/u],
        ['https://github.com:8443/Hexalith/Hexalith.FrontComposer/pull/42', /explicit port/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/blob/main/docs/accessibility-verification/README.md', /mutable or invalid ref "main"/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/blob/v1.0.0/docs/accessibility-verification/README.md', /mutable or invalid ref "v1\.0\.0"/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/blob/abc1234/docs/README.md', /mutable or invalid ref "abc1234"/u],
        [`https://github.com/Hexalith/Hexalith.FrontComposer/blob/${'0'.repeat(40)}/docs/README.md`, /mutable or invalid ref/u],
        [`https://github.com/Hexalith/Hexalith.FrontComposer/commit/${'0'.repeat(40)}`, /invalid commit SHA/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/tree/main/docs', /mutable \/tree\/ URL/u],
        [`https://github.com/Hexalith/Hexalith.FrontComposer/tree/${commit}/docs`, /mutable \/tree\/ URL/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/releases/latest', /immutable canonical GitHub path/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/0', /immutable canonical GitHub path/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/pull/0', /immutable canonical GitHub path/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345?token=ghp_secret', /query parameters/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/pull/42?', /query parameters/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/pull/42#access_token=secret', /invalid fragment/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/pull/42#', /invalid fragment/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/pull/42/', /trailing slash/u],
        ['https:/github.com/Hexalith/Hexalith.FrontComposer/pull/42', /well-formed https:\/\/ URL/u],
        ['https:///github.com/Hexalith/Hexalith.FrontComposer/pull/42', /well-formed https:\/\/ URL/u],
        ['https://github.com\\Hexalith\\Hexalith.FrontComposer\\pull\\42', /backslashes/u],
        ['https://github.com/Hexalith/Hexalith.FrontComposer/blob/main/../../pull/42', /traversal/u],
        [`https://github.com/Hexalith/Hexalith.FrontComposer/blob/${commit}/docs/%2e%2e/secret.md`, /encoded traversal/u],
        [`https://github.com/Hexalith/Hexalith.FrontComposer/blob/${commit}/docs/%252e%252e/secret.md`, /nested percent-encoding/u],
        [`https://github.com/Hexalith/Hexalith.FrontComposer/blob/${commit}/docs/%2525252e%2525252e/secret.md`, /nested percent-encoding/u],
        [`https://github.com/Hexalith/Hexalith.FrontComposer/blob/${commit}/docs/%2f/a.md`, /encoded traversal/u],
        ['file:///etc/passwd', /local file:\/\/ URIs/u],
        ['file://localhost/tmp/evidence.md', /local file:\/\/ URIs/u],
        ['ftp://github.com/Hexalith/Hexalith.FrontComposer/pull/42', /unsupported URI scheme/u],
        ['javascript:alert(1)', /unsupported URI scheme/u],
        ['data:text/plain;base64,QQ==', /unsupported URI scheme/u],
        ['//github.com/Hexalith/Hexalith.FrontComposer/pull/42', /protocol-relative/u],
        ['/etc/passwd', /not an absolute path/u],
        ['/docs/accessibility-verification/README.md', /not an absolute path/u],
        ['C:\\Users\\dev\\evidence.md', /backslashes/u],
        ['C:/Users/dev/evidence.md', /local Windows path/u],
        ['\\\\server\\share\\evidence.md', /backslashes/u],
        ['docs\\accessibility-verification\\README.md', /backslashes/u],
        ['../secret.md', /traversal/u],
        ['./approvals/signoff.md', /traversal/u],
        ['docs/../README.md', /traversal/u],
        ['docs//README.md', /empty segments/u],
        ['docs/%2e%2e/secret.md', /encoded traversal/u],
        ['docs/%252e%252e/secret.md', /nested percent-encoding/u],
        ['docs/%2525252e%2525252e/secret.md', /nested percent-encoding/u],
        ['docs/%2fsecret.md', /encoded traversal/u],
        ['docs/%5csecret.md', /encoded traversal/u],
        ['approvals/signoff.md?token=secret', /query parameters/u],
        ['approvals/signoff.md#token=secret', /invalid fragment/u],
        ['docs/accessibility-verification/', /not a directory/u],
        ['docs/my file.md', /whitespace/u],
        [' docs/README.md', /whitespace/u],
    ];

    for (const [badRef, pattern] of rejectedCases) {
        assert.throws(
            () => validateEvidenceReference(badRef, 'evidence_ref'),
            pattern,
            `expected validateEvidenceReference to reject "${badRef}"`,
        );
        if (!badRef.includes('\n')) {
            assert.throws(
                () => validateEvidencePack(readyPack({ sha: commit, evidenceRef: badRef.replaceAll('\\', '\\\\') })),
                pattern,
                `expected validateEvidencePack to reject sign-off evidence_ref "${badRef}"`,
            );
        }
    }
});

test('validates Evidence Manifest table references, links, and raw HTML fail-closed', () => {
    const base = markdown();

    assert.throws(
        () => validateEvidencePack(`${base}\n${manifestSection([
            '| EV-BAD | External | Audit | [report](https://example.com/report.html) | Owner | SHA | Passed | None |',
        ])}`),
        /Evidence Manifest \(EV-BAD\) Path or immutable ref uses untrusted host/u,
    );

    assert.throws(
        () => validateEvidencePack(`${base}\n${manifestSection([
            '| EV-MUTABLE | External | Audit | `https://github.com/Hexalith/Hexalith.FrontComposer/blob/main/README.md` | Owner | SHA | Passed | None |',
        ])}`),
        /mutable or invalid ref "main"/u,
    );

    assert.throws(
        () => validateEvidencePack(`${base}\n${manifestSection([
            '| EV-HTML | External | Audit | <a href="https://pastebin.com/raw/xyz">link</a> | Owner | SHA | Passed | None |',
        ])}`),
        /untrusted host/u,
    );

    assert.throws(
        () => validateEvidencePack(`${base}\n${manifestSection([
            '| EV-PROSE | Markdown | [bad source](https://evil.example/src) | `docs/accessibility-verification/README.md` | Owner | SHA | Passed | None |',
        ])}`),
        /Evidence Manifest \(EV-PROSE\) Source uses untrusted host/u,
    );

    assert.throws(
        () => validateEvidencePack(`${base}\n${manifestSection([
            '| EV-EMPTY | Markdown | Audit |  | Owner | SHA | Passed | None |',
        ])}`),
        /must be a non-empty evidence reference/u,
    );

    assert.throws(
        () => validateEvidencePack(`${base}\n${manifestSection([
            '| EV-1 | Markdown | Audit | `docs/accessibility-verification/README.md` | Owner | SHA | Passed | None |',
        ])}\n${manifestSection([
            '| EV-2 | Markdown | Audit | `docs/accessibility-verification/README.md` | Owner | SHA | Passed | None |',
        ])}`),
        /expected at most one ## Evidence Manifest section/u,
    );

    assert.throws(
        () => validateEvidencePack(`${base}\n## Evidence Manifest\n\n| Artifact id | Notes |\n| --- | --- |\n| EV-1 | hello |\n`),
        /must include a "Path or immutable ref" column/u,
    );
});

test('enforces repository-relative file existence and rejects missing files, directories, and symlink escapes under --check-links', () => {
    assert.doesNotThrow(() => validateEvidencePack(readFileSync(packPath, 'utf8'), { checkLinks: true }));

    const sandbox = mkdtempSync(join(tmpdir(), 'frontcomposer-a11y-links-'));
    const outsideDir = mkdtempSync(join(tmpdir(), 'frontcomposer-a11y-outside-'));
    try {
        mkdirSync(join(sandbox, 'approvals'), { recursive: true });
        writeFileSync(join(sandbox, 'approvals', 'signoff.md'), '# Signed\n');
        writeFileSync(join(outsideDir, 'secret.md'), '# Outside\n');
        symlinkSync(join(outsideDir, 'secret.md'), join(sandbox, 'approvals', 'escaped.md'));

        assert.doesNotThrow(() => validateEvidencePack(
            readyPack({ sha: commit, evidenceRef: 'approvals/signoff.md#approval' }),
            { checkLinks: true, repoRoot: sandbox },
        ));

        assert.throws(
            () => validateEvidencePack(
                readyPack({ sha: commit, evidenceRef: 'approvals/missing.md' }),
                { checkLinks: true, repoRoot: sandbox },
            ),
            /link rot detected: stakeholder_sign_offs\.STAKEHOLDER-PRODUCT\.evidence_ref \("approvals\/missing\.md"\) does not exist/u,
        );

        assert.throws(
            () => validateEvidencePack(
                readyPack({ sha: commit, evidenceRef: 'approvals' }),
                { checkLinks: true, repoRoot: sandbox },
            ),
            /must reference a regular file, not a directory/u,
        );

        assert.throws(
            () => validateEvidencePack(
                readyPack({ sha: commit, evidenceRef: 'approvals/escaped.md' }),
                { checkLinks: true, repoRoot: sandbox },
            ),
            /symlink resolves outside repository root/u,
        );

        const missingManifestPack = `${markdown()}\n${manifestSection([
            '| EV-MISSING | Markdown | Audit | `approvals/deleted.md` | Owner | SHA | Passed | None |',
        ])}`;
        assert.throws(
            () => validateEvidencePack(missingManifestPack, { checkLinks: true, repoRoot: sandbox }),
            /link rot detected: Evidence Manifest \(EV-MISSING\) Path or immutable ref \("approvals\/deleted\.md"\) does not exist/u,
        );

        assert.throws(
            () => validateEvidencePack(markdown(), { checkLinks: true, repoRoot: join(sandbox, 'no-such-dir') }),
            /--repo-root .* does not exist or is not a directory/u,
        );
    } finally {
        rmSync(sandbox, { recursive: true, force: true });
        rmSync(outsideDir, { recursive: true, force: true });
    }
});

test('verifyExternalEvidenceLinks detects 404/410 rot, handles 405 GET fallback, validates redirects, and never fetches untrusted hosts', async () => {
    const trustedRun = 'https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345';
    const trustedPr = 'https://github.com/Hexalith/Hexalith.FrontComposer/pull/42#pullrequestreview-1';
    const trustedIssue = 'https://github.com/Hexalith/Hexalith.FrontComposer/issues/42';

    // Deduplicates, attaches token on github.com, and falls back from HEAD 405 to GET 200.
    const seenRequests = [];
    await assert.doesNotReject(() => verifyExternalEvidenceLinks(
        [
            { label: 'STAKEHOLDER-PRODUCT', raw: trustedRun },
            { label: 'STAKEHOLDER-QUALITY', raw: trustedRun },
            { label: 'STAKEHOLDER-RELEASE-OWNER', raw: trustedPr },
            { label: 'LOCAL', raw: 'docs/accessibility-verification/README.md' },
        ],
        {
            token: 'test-token',
            fetchImpl: async (url, init) => {
                seenRequests.push({ url, method: init.method, auth: init.headers.Authorization });
                if (url === trustedRun && init.method === 'HEAD') {
                    return { status: 405, headers: new Headers() };
                }
                if (url === 'https://github.com/Hexalith/Hexalith.FrontComposer/pull/42') {
                    return { status: 302, headers: new Headers({ location: trustedIssue }) };
                }
                return { status: 200, headers: new Headers() };
            },
        },
    ));
    assert.deepEqual(
        seenRequests.map(r => `${r.method} ${r.url}`),
        [
            `HEAD ${trustedRun}`,
            `GET ${trustedRun}`,
            'HEAD https://github.com/Hexalith/Hexalith.FrontComposer/pull/42',
            `HEAD ${trustedIssue}`,
        ],
    );
    assert.ok(seenRequests.every(r => r.auth === 'Bearer test-token'));

    // Rejects 404 and 410 as link rot.
    for (const status of [404, 410]) {
        await assert.rejects(
            () => verifyExternalEvidenceLinks([trustedRun], {
                fetchImpl: async () => ({ status, headers: new Headers() }),
            }),
            new RegExp(`link rot detected: .* returned HTTP ${status}`, 'u'),
        );
    }

    // Rejects 401/403 as blocked verification.
    await assert.rejects(
        () => verifyExternalEvidenceLinks([trustedRun], {
            fetchImpl: async () => ({ status: 403, headers: new Headers() }),
        }),
        /link rot verification blocked: .* HTTP 403/u,
    );

    // Rejects redirect to untrusted domain or insecure http://.
    await assert.rejects(
        () => verifyExternalEvidenceLinks([trustedRun], {
            fetchImpl: async () => ({ status: 302, headers: new Headers({ location: 'https://evil.example/steal' }) }),
        }),
        /redirected to untrusted or non-canonical URL/u,
    );
    await assert.rejects(
        () => verifyExternalEvidenceLinks([trustedRun], {
            fetchImpl: async () => ({ status: 301, headers: new Headers({ location: 'http://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/12345' }) }),
        }),
        /redirected to untrusted or non-canonical URL/u,
    );
    await assert.rejects(
        () => verifyExternalEvidenceLinks([trustedRun], {
            fetchImpl: async () => ({ status: 302, headers: new Headers({ location: 'https://github.com/login?return_to=%2FHexalith' }) }),
        }),
        /set GITHUB_TOKEN if repository authentication is required/u,
    );
    await assert.rejects(
        () => verifyExternalEvidenceLinks([123], {
            fetchImpl: async () => ({ status: 200, headers: new Headers() }),
        }),
        /must be a string or \{ label, raw \} object/u,
    );

    // Rejects untrusted URL before ever calling fetchImpl.
    let called = false;
    await assert.rejects(
        () => verifyExternalEvidenceLinks(['https://example.com/evil'], {
            fetchImpl: async () => {
                called = true;
                return { status: 200, headers: new Headers() };
            },
        }),
        /untrusted host/u,
    );
    assert.equal(called, false);
});

test('CLI supports --check-links, --repo-root, and --check-remote-links fail-closed', () => {
    const parsed = parseCliArgs(['--check-links', '--repo-root=/tmp/repo', '--check-remote-links', 'pack.md']);
    assert.equal(parsed.options.checkLinks, true);
    assert.equal(parsed.options.repoRoot, '/tmp/repo');
    assert.equal(parsed.options.checkRemoteLinks, true);
    assert.equal(parsed.path, 'pack.md');

    const badCases = [
        [['--repo-root', '.'], /--repo-root requires --check-links/u],
        [['--check-links=true'], /--check-links does not accept a value/u],
        [['--check-remote-links=true'], /--check-remote-links does not accept a value/u],
        [['--check-links', '--check-links'], /duplicate option: --check-links/u],
        [['--check-links', '--repo-root'], /--repo-root requires a value/u],
        [['--check-links', '--repo-root', '   '], /--repo-root must be a non-empty string/u],
    ];
    for (const [args, pattern] of badCases) {
        assert.throws(() => parseCliArgs(args), (error) => error instanceof CliUsageError && pattern.test(error.message));
    }

    assert.throws(() => validateEvidencePack(markdown(), { repoRoot: '.' }), /--repo-root requires --check-links/u);

    const committedLinks = spawnSync(process.execPath, [cli, '--check-links'], { encoding: 'utf8' });
    assert.equal(committedLinks.status, 0, committedLinks.stderr);
    assert.match(committedLinks.stdout, /link-rot checks are valid/u);

    const badRepoRootFlag = spawnSync(process.execPath, [cli, '--repo-root', '.'], { encoding: 'utf8' });
    assert.equal(badRepoRootFlag.status, 2);
    assert.match(badRepoRootFlag.stderr, /--repo-root requires --check-links/u);

    const sandbox = mkdtempSync(join(tmpdir(), 'frontcomposer-a11y-cli-links-'));
    try {
        mkdirSync(join(sandbox, 'approvals'), { recursive: true });
        writeFileSync(join(sandbox, 'approvals', 'signoff.md'), '# Approval\n');
        const validPackFile = join(sandbox, 'pack.md');
        writeFileSync(validPackFile, readyPack({ sha: commit, evidenceRef: 'approvals/signoff.md' }));

        const passLinks = spawnSync(process.execPath, [cli, '--check-links', '--repo-root', sandbox, validPackFile], { encoding: 'utf8' });
        assert.equal(passLinks.status, 0, passLinks.stderr);
        assert.match(passLinks.stdout, /link-rot checks are valid/u);

        const missingPackFile = join(sandbox, 'missing-pack.md');
        writeFileSync(missingPackFile, readyPack({ sha: commit, evidenceRef: 'approvals/missing.md' }));
        const failLinks = spawnSync(process.execPath, [cli, '--check-links', '--repo-root', sandbox, missingPackFile], { encoding: 'utf8' });
        assert.equal(failLinks.status, 1);
        assert.match(failLinks.stderr, /link rot detected/u);
    } finally {
        rmSync(sandbox, { recursive: true, force: true });
    }
});

test('README and manual log template document trusted-domain, immutability, and link-rot rules without altering YAML example count', () => {
    const readme = readFileSync(new URL('../../docs/accessibility-verification/README.md', import.meta.url), 'utf8');
    const template = readFileSync(new URL('../../docs/accessibility-verification/manual-log-template.md', import.meta.url), 'utf8');

    const yamlBlocks = [...readme.matchAll(/^```yaml\r?\n([\s\S]*?)^```$/gmu)];
    assert.equal(yamlBlocks.length, 2);

    for (const [name, content] of [['README.md', readme], ['manual-log-template.md', template]]) {
        assert.match(content, /https:\/\/github\.com\/Hexalith\/Hexalith\.FrontComposer\//u, `${name} must document trusted GitHub repo allowlist`);
        assert.match(content, /\/blob\/main\//u, `${name} must document mutable /blob/main/ rejection`);
        assert.match(content, /\/tree\/main\//u, `${name} must document mutable /tree/main/ rejection`);
        assert.match(content, /--check-links/u, `${name} must document --check-links`);
        assert.match(content, /--check-remote-links/u, `${name} must document --check-remote-links`);
        assert.match(content, /link-rot/iu, `${name} must document link-rot verification/remediation`);
    }
});
