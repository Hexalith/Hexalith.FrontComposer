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
sanitization_status: "Reviewed"
`;

function markdown(body = yaml, marker = '```') {
    return `# Example\n\n${heading}\n\n${marker}yaml\n${body}${marker}\n`;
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
    for (const [, body] of examples) {
        assert.doesNotThrow(() => validateEvidencePack(markdown(body.replace('0'.repeat(40), commit))));
    }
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
    assert.throws(() => validateEvidencePack(`${markdown()}\n\`\`\`yaml\n${yaml}\`\`\`\n`), /expected exactly one/u);
    assert.throws(() => validateEvidencePack(markdown().slice(0, -4)), /expected exactly one/u);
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

test('CLI validates the real pack and fails closed without echoing invalid YAML contents', () => {
    const real = spawnSync(process.execPath, [cli, packPath], { encoding: 'utf8' });
    assert.equal(real.status, 0, real.stderr);
    assert.match(real.stdout, /YAML schema is valid/u);

    const directory = mkdtempSync(join(tmpdir(), 'frontcomposer-a11y-pack-'));
    try {
        const path = join(directory, 'invalid.md');
        writeFileSync(path, markdown(`${yaml}classification_reason: SENSITIVE_INVALID_YAML_FIXTURE\n`));
        const bad = spawnSync(process.execPath, [cli, path], { encoding: 'utf8' });
        assert.equal(bad.status, 1);
        assert.match(bad.stderr, /duplicate mapping key/u);
        assert.doesNotMatch(bad.stderr, /SENSITIVE_INVALID_YAML_FIXTURE/u);
    } finally {
        rmSync(directory, { recursive: true, force: true });
    }
});
