import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { validateEvidencePack } from '../../eng/validate-accessibility-evidence-pack.mjs';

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
