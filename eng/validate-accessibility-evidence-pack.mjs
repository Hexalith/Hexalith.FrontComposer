import { readFileSync } from 'node:fs';
import { CORE_SCHEMA, load, types } from 'js-yaml';
import { marked } from 'marked';

const classificationHeading = 'Machine-Readable Classification';
const finalClassificationHeading = 'Final Release Classification';
// Recognize unquoted dates as a different type, but do not enable YAML merge keys.
const packSchema = CORE_SCHEMA.extend({ implicit: [types.timestamp] });
const classifications = ['ready', 'blocked', 'ready-with-accepted-constraints'];
const sanitizationStatuses = ['passed', 'pending', 'failed'];
const roles = {
    'STAKEHOLDER-PRODUCT': 'Product',
    'STAKEHOLDER-QUALITY': 'Quality/Test',
    'STAKEHOLDER-RELEASE-OWNER': 'Release Owner',
    'STAKEHOLDER-ACCESSIBILITY': 'Accessibility/Stakeholder',
};

/** Returns the top-level Markdown tokens in a single named second-level section. */
export function evidenceSection(tokens, title) {
    const matches = [];
    for (const [index, token] of tokens.entries()) {
        if (token.type === 'heading' && token.depth === 2 && token.text === title) {
            matches.push(index);
        }
    }
    if (matches.length !== 1) {
        throw new Error(`expected exactly one ## ${title} section`);
    }

    const start = matches[0] + 1;
    const end = tokens.findIndex((token, index) => index >= start && token.type === 'heading' && token.depth <= 2);
    return tokens.slice(start, end === -1 ? tokens.length : end);
}

function hasClosingFence(token) {
    // Markdown treats an unclosed fence as continuing through EOF. The evidence block
    // must close explicitly so an accidentally truncated pack cannot look valid.
    const [opening, ...body] = token.raw.split('\n');
    const last = body.findLast(line => !/^[ \t]*$/u.test(line)) ?? '';
    const open = /^ {0,3}(`{3,}|~{3,})/u.exec(opening)?.[1];
    const close = /^ {0,3}(`{3,}|~{3,})[ \t]*$/u.exec(last)?.[1];
    return open && close && open[0] === close[0] && close.length >= open.length;
}

function extractClassification(tokens) {
    const section = evidenceSection(tokens, classificationHeading);
    const blocks = section.filter(token => token.type === 'code' && /^(?:yaml|yml)$/iu.test(token.lang?.trim() ?? ''));
    if (blocks.length !== 1 || !hasClosingFence(blocks[0])) {
        throw new Error(`expected exactly one fenced YAML block under ## ${classificationHeading}`);
    }
    return blocks[0].text;
}

class NonStringMappingKeyError extends Error {}

function rejectNonStringMappingKeys(event, state) {
    // js-yaml coerces keys to strings after composing each node. Inspect the completed
    // node before the mapping separator so a one-element sequence cannot alias a
    // required string key. The closed field sets then reject unrecognized string keys.
    if (event !== 'close' || typeof state.result === 'string') return;
    let position = state.position;
    while (position < state.input.length) {
        const character = state.input[position];
        if (character === '#') {
            const end = state.input.indexOf('\n', position);
            if (end < 0) return;
            position = end + 1;
        } else if (character === ' ' || character === '\t' || character === '\n' || character === '\r') {
            position++;
        } else {
            break;
        }
    }
    if (state.input[position] === ':') {
        throw new NonStringMappingKeyError('YAML mapping keys must be strings');
    }
}

function mapping(value, path, expectedKeys) {
    if (value === null || typeof value !== 'object' || Object.getPrototypeOf(value) !== Object.prototype) {
        throw new Error(`${path} must be a mapping`);
    }
    for (const key of expectedKeys) {
        if (!Object.hasOwn(value, key)) {
            throw new Error(`${path}.${key} is required`);
        }
    }
    if (Object.keys(value).length !== expectedKeys.length) {
        throw new Error(`${path} has unexpected keys`);
    }
}

function text(value, path) {
    if (typeof value !== 'string' || !value.trim()) {
        throw new Error(`${path} must be a non-empty string`);
    }
}

function textList(value, path) {
    if (!Array.isArray(value)) {
        throw new Error(`${path} must be an array of strings`);
    }
    for (const [index, item] of value.entries()) {
        text(item, `${path}[${index}]`);
    }
}

function visibleInlines(paragraph) {
    const inlines = [];
    for (const token of paragraph.tokens) {
        if (token.type === 'html' && token.raw.startsWith('<!--')) continue;
        const previous = inlines.at(-1);
        if (token.type === 'text' && previous?.type === 'text') {
            // Removing an inline comment can join the two text parts of a label.
            previous.text += token.text;
        } else {
            inlines.push({ ...token });
        }
    }
    return inlines.filter(inline => inline.type !== 'text' || inline.text.trim());
}

function validateProseFinalClassification(tokens, expected) {
    const section = evidenceSection(tokens, finalClassificationHeading);
    const nestedHeading = section.findIndex(token => token.type === 'heading');
    const directContent = nestedHeading < 0 ? section : section.slice(0, nestedHeading);
    const declarations = directContent.filter(token => token.type === 'paragraph')
        .map(visibleInlines)
        .filter(([leading]) => leading && ['text', 'strong', 'em'].includes(leading.type)
            && /^\s*Final\s+classification(?:\s*:|\s*$)/iu.test(leading.text));
    if (declarations.length !== 1) {
        throw new Error(`expected exactly one Final classification paragraph under ## ${finalClassificationHeading}`);
    }

    const [label, status, trailing, ...extra] = declarations[0];
    if (label?.type !== 'text' || label.text.trim().replace(/\s+/gu, ' ') !== 'Final classification:'
        || status?.type !== 'codespan' || !classifications.includes(status.text)
        || (trailing && (trailing.type !== 'text' || !/^[ \t]*\.?[ \t]*$/u.test(trailing.text)))
        || extra.length) {
        throw new Error('Final classification paragraph must contain one supported status formatted as inline code');
    }
    if (status.text !== expected) {
        throw new Error('Final classification paragraph does not match YAML final_classification');
    }
}

/** Validates the YAML summary and its consistency with the final classification declaration. */
export function validateEvidencePack(markdown) {
    const tokens = marked.lexer(markdown);
    const yaml = extractClassification(tokens);
    let pack;
    try {
        pack = load(yaml, { schema: packSchema, listener: rejectNonStringMappingKeys });
    } catch (error) {
        if (error instanceof NonStringMappingKeyError) throw error;
        const where = error.mark ? ` at block line ${error.mark.line + 1}, column ${error.mark.column + 1}` : '';
        const reason = error.reason === 'duplicated mapping key' ? 'duplicate mapping key' : 'invalid YAML';
        throw new Error(`${reason}${where}`);
    }

    const textKeys = ['evidence_pack_version', 'owner_story', 'classification_reason'];
    const listKeys = ['residual_gates', 'blockers', 'accepted_constraints', 'post_v1_roadmap_refs', 'sign_off_refs'];
    mapping(pack, 'classification', [
        ...textKeys, ...listKeys, 'final_classification', 'release_candidate', 'stakeholder_sign_offs', 'sanitization_status',
    ]);
    for (const key of textKeys) text(pack[key], key);
    for (const key of listKeys) textList(pack[key], key);
    if (!classifications.includes(pack.final_classification)) {
        throw new Error(`final_classification must be one of ${classifications.join(', ')}`);
    }
    if (!sanitizationStatuses.includes(pack.sanitization_status)) {
        throw new Error(`sanitization_status must be one of ${sanitizationStatuses.join(', ')}`);
    }

    const candidateKeys = ['branch_or_tag', 'commit', 'freshness_rule'];
    mapping(pack.release_candidate, 'release_candidate', candidateKeys);
    for (const key of candidateKeys) text(pack.release_candidate[key], `release_candidate.${key}`);
    const commit = pack.release_candidate.commit;
    const isCommit = /^[0-9a-f]{40}$/u.test(commit) && /[1-9a-f]/u.test(commit);
    if (!isCommit && !(commit === 'unbound' && pack.final_classification === 'blocked')) {
        throw new Error('release_candidate.commit must be an immutable SHA, or unbound in a blocked pack');
    }

    mapping(pack.stakeholder_sign_offs, 'stakeholder_sign_offs', Object.keys(roles));
    const signedRefs = [];
    for (const [gate, role] of Object.entries(roles)) {
        const signOff = pack.stakeholder_sign_offs[gate];
        const path = `stakeholder_sign_offs.${gate}`;
        mapping(signOff, path, ['role', 'status', 'date', 'scope', 'evidence_ref']);
        if (signOff.role !== role) throw new Error(`${path}.role must be ${role}`);
        text(signOff.scope, `${path}.scope`);

        if (signOff.status === 'pending') {
            if (signOff.date !== null || signOff.evidence_ref !== null) {
                throw new Error(`${path}.date and evidence_ref must be null when pending`);
            }
        } else if (signOff.status === 'signed') {
            if (!isCommit) throw new Error(`${path} requires an immutable release_candidate.commit when signed`);
            const date = signOff.date;
            if (typeof date !== 'string' || !/^\d{4}-\d{2}-\d{2}$/u.test(date)
                || !Number.isFinite(Date.parse(date)) || new Date(date).toISOString().slice(0, 10) !== date) {
                throw new Error(`${path}.date must be a YYYY-MM-DD string representing a calendar date`);
            }
            text(signOff.evidence_ref, `${path}.evidence_ref`);
            signedRefs.push(signOff.evidence_ref);
        } else {
            throw new Error(`${path}.status must be pending or signed`);
        }
    }
    if (pack.sign_off_refs.length !== signedRefs.length
        || signedRefs.some((reference, index) => reference !== pack.sign_off_refs[index])) {
        throw new Error('sign_off_refs must mirror signed evidence references in canonical gate order');
    }
    if (pack.final_classification !== 'blocked' && (pack.blockers.length || signedRefs.length !== Object.keys(roles).length)) {
        throw new Error('non-blocked classification requires all four sign-offs and no blockers');
    }
    if (pack.final_classification === 'ready' && pack.residual_gates.length) {
        throw new Error('ready classification must not have residual gates');
    }
    if (pack.final_classification !== 'blocked' && pack.sanitization_status !== 'passed') {
        throw new Error('non-blocked classification requires sanitization_status to be passed');
    }
    validateProseFinalClassification(tokens, pack.final_classification);
}

if (import.meta.main) {
    const [path, ...extra] = process.argv.slice(2);
    if (!path || extra.length) {
        console.error('Usage: node eng/validate-accessibility-evidence-pack.mjs <evidence-pack.md>');
        process.exitCode = 2;
    } else {
        try {
            validateEvidencePack(new TextDecoder('utf-8', { fatal: true }).decode(readFileSync(path)));
            console.log('Accessibility evidence pack YAML schema and final classification are valid.');
        } catch (error) {
            console.error(`Accessibility evidence pack validation failed: ${error.message}`);
            process.exitCode = 1;
        }
    }
}
