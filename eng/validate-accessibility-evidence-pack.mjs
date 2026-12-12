import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { CORE_SCHEMA, load, types } from 'js-yaml';
import { marked } from 'marked';

export const defaultPackPath = fileURLToPath(
    new URL('../docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md', import.meta.url),
);

const classificationHeading = 'Machine-Readable Classification';
const finalClassificationHeading = 'Final Release Classification';
// Recognize unquoted dates as a different type, but do not enable YAML merge keys.
const packSchema = CORE_SCHEMA.extend({ implicit: [types.timestamp] });
const classifications = ['ready', 'blocked', 'ready-with-accepted-constraints'];
const sanitizationStatuses = ['passed', 'pending', 'failed'];
const msPerDay = 86_400_000;
const maxNegativeTimezoneOffsetMs = 12 * 60 * 60 * 1000;
const embeddedCommitPattern = /(?<![0-9a-f])[0-9a-f]{40}(?![0-9a-f])/giu;
const isoTimestampPattern = /^(\d{4}-\d{2}-\d{2})T(\d{2}):(\d{2}):(\d{2})(?:\.(\d{1,9}))?(Z|([+-])(\d{2}):(\d{2}))$/u;
const supportedOptionKeys = new Set([
    'expectedCommit',
    'checkHead',
    'resolveHead',
    'cwd',
    'expectedBranchOrTag',
    'expectedCommitDate',
    'maxAgeDays',
    'now',
]);
const roles = {
    'STAKEHOLDER-PRODUCT': 'Product',
    'STAKEHOLDER-QUALITY': 'Quality/Test',
    'STAKEHOLDER-RELEASE-OWNER': 'Release Owner',
    'STAKEHOLDER-ACCESSIBILITY': 'Accessibility/Stakeholder',
};

const usageText = [
    'Usage: node eng/validate-accessibility-evidence-pack.mjs [options] [<evidence-pack.md>]',
    '',
    'Options:',
    '  --expected-commit <40-hex-sha>        Require release_candidate.commit to match this immutable SHA.',
    '  --check-head                          Resolve current Git HEAD and enforce staleness checks against it.',
    '  --expected-branch-or-tag <ref>        Require release_candidate.branch_or_tag to match this exact ref.',
    '  --expected-commit-date <YYYY-MM-DD>   Require signed stakeholder sign-offs on or after this calendar date.',
    '  --max-age-days <positive-int>         Require signed stakeholder sign-offs within this many days of --now (or today UTC).',
    '  --now <YYYY-MM-DD|ISO-8601-with-tz>   Reference date/timestamp for --max-age-days.',
    '  -h, --help                            Show this usage message.',
].join('\n');

export class CliUsageError extends Error {}

function normalizeCommitSha(value, label, ErrorType = Error) {
    if (typeof value !== 'string' || !/^[0-9a-f]{40}$/iu.test(value) || !/[1-9a-f]/iu.test(value)) {
        throw new ErrorType(`${label} must be a 40-character non-zero hexadecimal commit SHA`);
    }
    return value.toLowerCase();
}

function parseCalendarDate(value, label, ErrorType = Error) {
    if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}$/u.test(value)) {
        throw new ErrorType(`${label} must be a YYYY-MM-DD string representing a calendar date`);
    }
    const utcMs = Date.parse(`${value}T00:00:00Z`);
    if (!Number.isFinite(utcMs) || new Date(utcMs).toISOString().slice(0, 10) !== value) {
        throw new ErrorType(`${label} must be a YYYY-MM-DD string representing a calendar date`);
    }
    return { date: value, utcMs };
}

function parseIsoTimestamp(value, label, ErrorType = Error) {
    if (typeof value !== 'string') {
        throw new ErrorType(`${label} must be an ISO-8601 timestamp with timezone`);
    }
    const match = isoTimestampPattern.exec(value);
    if (!match) {
        throw new ErrorType(`${label} must be an ISO-8601 timestamp with timezone`);
    }
    const [, datePart, hourRaw, minuteRaw, secondRaw, fraction, tz, sign, offsetHourRaw, offsetMinuteRaw] = match;
    parseCalendarDate(datePart, label, ErrorType);
    const hour = Number(hourRaw);
    const minute = Number(minuteRaw);
    const second = Number(secondRaw);
    if (hour > 23 || minute > 59 || second > 59) {
        throw new ErrorType(`${label} must be an ISO-8601 timestamp with timezone`);
    }
    let offsetMs = 0;
    if (tz !== 'Z') {
        const offsetHour = Number(offsetHourRaw);
        const offsetMinute = Number(offsetMinuteRaw);
        if (offsetHour > 23 || offsetMinute > 59) {
            throw new ErrorType(`${label} must be an ISO-8601 timestamp with timezone`);
        }
        offsetMs = (sign === '+' ? 1 : -1) * ((offsetHour * 60 + offsetMinute) * 60 * 1000);
    }
    const [year, month, day] = datePart.split('-').map(Number);
    const millis = fraction ? Math.floor(Number(`0.${fraction}`) * 1000) : 0;
    const utcMs = Date.UTC(year, month - 1, day, hour, minute, second, millis) - offsetMs;
    return { iso: value, utcMs, utcDate: new Date(utcMs).toISOString().slice(0, 10) };
}

function parseReferenceDate(value, label, ErrorType = Error) {
    if (value === undefined) {
        const today = new Date().toISOString().slice(0, 10);
        return { date: today, dayUtcMs: Date.parse(`${today}T00:00:00Z`) };
    }
    if (value instanceof Date) {
        if (!Number.isFinite(value.getTime())) {
            throw new ErrorType(`${label} must be a valid YYYY-MM-DD calendar date or ISO-8601 timestamp with timezone`);
        }
        const utcDate = value.toISOString().slice(0, 10);
        return { date: utcDate, dayUtcMs: Date.parse(`${utcDate}T00:00:00Z`) };
    }
    if (typeof value === 'string') {
        if (/^\d{4}-\d{2}-\d{2}$/u.test(value)) {
            const parsed = parseCalendarDate(value, label, ErrorType);
            return { date: parsed.date, dayUtcMs: parsed.utcMs };
        }
        if (isoTimestampPattern.test(value)) {
            const parsed = parseIsoTimestamp(value, label, ErrorType);
            return { date: parsed.utcDate, dayUtcMs: Date.parse(`${parsed.utcDate}T00:00:00Z`) };
        }
    }
    throw new ErrorType(`${label} must be a valid YYYY-MM-DD calendar date or ISO-8601 timestamp with timezone`);
}

function parsePositiveInteger(value, label, ErrorType = Error) {
    if (typeof value === 'number') {
        if (Number.isSafeInteger(value) && value >= 1) return value;
        throw new ErrorType(`${label} must be a positive integer`);
    }
    if (typeof value === 'string' && /^[1-9]\d*$/u.test(value)) {
        const parsed = Number(value);
        if (Number.isSafeInteger(parsed) && parsed >= 1) return parsed;
    }
    throw new ErrorType(`${label} must be a positive integer`);
}

/** Resolves the current Git HEAD commit SHA and committer ISO-8601 timestamp fail-closed. */
export function resolveGitHead(cwd = process.cwd()) {
    let output;
    try {
        output = execFileSync('git', ['log', '-1', '--format=%H%n%cI', 'HEAD'], {
            cwd,
            encoding: 'utf8',
            stdio: ['ignore', 'pipe', 'pipe'],
        });
    } catch {
        throw new Error('unable to resolve Git HEAD commit (git is unavailable or not in a Git repository with commits)');
    }
    const [rawCommit = '', rawTimestamp = '', ...extra] = output.replace(/\r?\n$/u, '').split(/\r?\n/u);
    if (!rawCommit || !rawTimestamp || extra.length) {
        throw new Error('unable to parse Git HEAD commit identity and timestamp');
    }
    const commit = normalizeCommitSha(rawCommit, 'Git HEAD commit');
    const timestamp = parseIsoTimestamp(rawTimestamp, 'Git HEAD committer timestamp');
    return { commit, commitTimestamp: timestamp.iso, commitUtcMs: timestamp.utcMs };
}

function normalizeValidationOptions(options) {
    if (options === undefined) return {};
    if (options === null || typeof options !== 'object'
        || (Object.getPrototypeOf(options) !== Object.prototype && Object.getPrototypeOf(options) !== null)) {
        throw new Error('validation options must be a plain object');
    }
    for (const key of Object.keys(options)) {
        if (!supportedOptionKeys.has(key)) {
            throw new Error(`unknown validation option: ${key}`);
        }
    }

    const normalized = {};
    if (options.expectedCommit !== undefined) {
        normalized.expectedCommit = normalizeCommitSha(options.expectedCommit, '--expected-commit');
    }
    if (options.checkHead !== undefined) {
        if (typeof options.checkHead !== 'boolean') {
            throw new Error('checkHead option must be a boolean');
        }
        normalized.checkHead = options.checkHead;
    }
    if (options.resolveHead !== undefined) {
        if (typeof options.resolveHead !== 'function') {
            throw new Error('resolveHead option must be a function');
        }
        normalized.resolveHead = options.resolveHead;
    }
    if (options.cwd !== undefined) {
        if (typeof options.cwd !== 'string' || !options.cwd.trim()) {
            throw new Error('cwd option must be a non-empty string');
        }
        normalized.cwd = options.cwd;
    }
    if (options.expectedBranchOrTag !== undefined) {
        if (typeof options.expectedBranchOrTag !== 'string' || !options.expectedBranchOrTag.trim()) {
            throw new Error('--expected-branch-or-tag must be a non-empty string');
        }
        normalized.expectedBranchOrTag = options.expectedBranchOrTag;
    }
    if (options.expectedCommitDate !== undefined) {
        normalized.expectedCommitDate = parseCalendarDate(options.expectedCommitDate, '--expected-commit-date').date;
    }
    if (options.maxAgeDays !== undefined) {
        normalized.maxAgeDays = parsePositiveInteger(options.maxAgeDays, '--max-age-days');
    }
    if (options.now !== undefined) {
        normalized.now = parseReferenceDate(options.now, '--now');
    }

    if (normalized.expectedCommit !== undefined && normalized.checkHead) {
        throw new Error('--expected-commit and --check-head are mutually exclusive');
    }
    if (normalized.expectedCommitDate !== undefined && normalized.checkHead) {
        throw new Error('--expected-commit-date cannot be combined with --check-head');
    }
    if (normalized.now !== undefined && normalized.maxAgeDays === undefined) {
        throw new Error('--now requires --max-age-days');
    }
    return normalized;
}

/** Parses CLI arguments fail-closed, rejecting unknown, duplicate, malformed, or conflicting flags. */
export function parseCliArgs(argv) {
    const seen = new Set();
    const options = {};
    let path;
    let help = false;
    let endOfOptions = false;

    const valueOptions = new Set([
        '--expected-commit',
        '--expected-branch-or-tag',
        '--expected-commit-date',
        '--max-age-days',
        '--now',
    ]);

    const markSeen = (name) => {
        if (seen.has(name)) {
            throw new CliUsageError(`duplicate option: ${name}`);
        }
        seen.add(name);
    };

    for (let index = 0; index < argv.length; index++) {
        const arg = argv[index];
        if (endOfOptions || !arg.startsWith('-')) {
            if (!arg.trim()) {
                throw new CliUsageError('evidence pack path must be a non-empty string');
            }
            if (path !== undefined) {
                throw new CliUsageError(`unexpected positional argument: ${arg}`);
            }
            path = arg;
            continue;
        }
        if (arg === '--') {
            endOfOptions = true;
            continue;
        }

        const equalsIndex = arg.indexOf('=');
        const name = equalsIndex >= 0 ? arg.slice(0, equalsIndex) : arg;
        const inlineValue = equalsIndex >= 0 ? arg.slice(equalsIndex + 1) : undefined;

        if (name === '-h' || name === '--help') {
            if (inlineValue !== undefined) {
                throw new CliUsageError(`${name} does not accept a value`);
            }
            markSeen('--help');
            help = true;
            continue;
        }
        if (name === '--check-head') {
            if (inlineValue !== undefined) {
                throw new CliUsageError('--check-head does not accept a value');
            }
            markSeen('--check-head');
            options.checkHead = true;
            continue;
        }
        if (!valueOptions.has(name)) {
            throw new CliUsageError(`unknown option: ${name}`);
        }

        markSeen(name);
        let value = inlineValue;
        if (value === undefined) {
            const next = argv[index + 1];
            if (next === undefined || next.startsWith('--') || (name === '--expected-branch-or-tag' && next.startsWith('-'))) {
                throw new CliUsageError(`${name} requires a value`);
            }
            value = next;
            index++;
        } else if (!value) {
            throw new CliUsageError(`${name} requires a value`);
        }

        if (name === '--expected-commit') {
            options.expectedCommit = normalizeCommitSha(value, '--expected-commit', CliUsageError);
        } else if (name === '--expected-branch-or-tag') {
            if (!value.trim()) {
                throw new CliUsageError('--expected-branch-or-tag must be a non-empty string');
            }
            options.expectedBranchOrTag = value;
        } else if (name === '--expected-commit-date') {
            options.expectedCommitDate = parseCalendarDate(value, '--expected-commit-date', CliUsageError).date;
        } else if (name === '--max-age-days') {
            options.maxAgeDays = parsePositiveInteger(value, '--max-age-days', CliUsageError);
        } else if (name === '--now') {
            parseReferenceDate(value, '--now', CliUsageError);
            options.now = value;
        }
    }

    if (options.expectedCommit !== undefined && options.checkHead) {
        throw new CliUsageError('--expected-commit and --check-head are mutually exclusive');
    }
    if (options.expectedCommitDate !== undefined && options.checkHead) {
        throw new CliUsageError('--expected-commit-date cannot be combined with --check-head');
    }
    if (options.now !== undefined && options.maxAgeDays === undefined) {
        throw new CliUsageError('--now requires --max-age-days');
    }

    return { help, path: path ?? defaultPackPath, options };
}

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

function resolveHeadTarget(options) {
    const resolved = (options.resolveHead ?? resolveGitHead)(options.cwd);
    if (typeof resolved === 'string') {
        return {
            commit: normalizeCommitSha(resolved, 'Git HEAD commit'),
            commitTimestamp: null,
            commitUtcMs: null,
        };
    }
    if (resolved === null || typeof resolved !== 'object' || Array.isArray(resolved)) {
        throw new Error('Git HEAD resolver must return a commit SHA string or { commit, commitTimestamp } object');
    }
    const commit = normalizeCommitSha(resolved.commit, 'Git HEAD commit');
    if (resolved.commitTimestamp === undefined || resolved.commitTimestamp === null) {
        return { commit, commitTimestamp: null, commitUtcMs: null };
    }
    const parsed = parseIsoTimestamp(resolved.commitTimestamp, 'Git HEAD committer timestamp');
    return { commit, commitTimestamp: parsed.iso, commitUtcMs: parsed.utcMs };
}

function validateStaleness(pack, signedEntries, options) {
    const commit = pack.release_candidate.commit;
    let targetCommit = options.expectedCommit;
    let headCommitTimestamp = null;
    let headCommitUtcMs = null;

    if (options.checkHead) {
        const head = resolveHeadTarget(options);
        targetCommit = head.commit;
        headCommitTimestamp = head.commitTimestamp;
        headCommitUtcMs = head.commitUtcMs;
    }

    if (targetCommit !== undefined && commit !== targetCommit) {
        const signOffNote = signedEntries.length
            ? ` (${signedEntries.length} signed stakeholder sign-off(s) must be revalidated or reset to pending)`
            : '';
        throw new Error(
            `stale evidence pack: release_candidate.commit is "${commit}", expected "${targetCommit}"${signOffNote}`,
        );
    }

    if (options.expectedBranchOrTag !== undefined && pack.release_candidate.branch_or_tag !== options.expectedBranchOrTag) {
        throw new Error(
            `stale evidence pack: release_candidate.branch_or_tag is "${pack.release_candidate.branch_or_tag}", expected "${options.expectedBranchOrTag}"`,
        );
    }

    if (options.expectedCommitDate !== undefined) {
        for (const { path, date } of signedEntries) {
            if (date < options.expectedCommitDate) {
                throw new Error(
                    `stale evidence pack: ${path}.date "${date}" predates expected commit date "${options.expectedCommitDate}"`,
                );
            }
        }
    } else if (headCommitUtcMs !== null) {
        const earliestValidDate = new Date(headCommitUtcMs - maxNegativeTimezoneOffsetMs).toISOString().slice(0, 10);
        for (const { path, date } of signedEntries) {
            if (date < earliestValidDate) {
                throw new Error(
                    `stale evidence pack: ${path}.date "${date}" predates HEAD commit timestamp "${headCommitTimestamp}" (earliest valid sign-off date is "${earliestValidDate}")`,
                );
            }
        }
    }

    if (options.maxAgeDays !== undefined) {
        const reference = options.now ?? parseReferenceDate(undefined, '--now');
        for (const { path, date, dateUtcMs } of signedEntries) {
            const ageDays = Math.round((reference.dayUtcMs - dateUtcMs) / msPerDay);
            if (ageDays > options.maxAgeDays) {
                throw new Error(
                    `stale evidence pack: ${path}.date "${date}" is ${ageDays} days old as of "${reference.date}", exceeding --max-age-days ${options.maxAgeDays}`,
                );
            }
            if (ageDays < -1) {
                throw new Error(
                    `stale evidence pack: ${path}.date "${date}" is in the future relative to reference date "${reference.date}"`,
                );
            }
        }
    }
}

/** Validates the YAML summary, final classification declaration, and optional staleness constraints. */
export function validateEvidencePack(markdown, options = undefined) {
    const normalizedOptions = normalizeValidationOptions(options);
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
    const signedEntries = [];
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
            const parsedDate = parseCalendarDate(signOff.date, `${path}.date`);
            text(signOff.evidence_ref, `${path}.evidence_ref`);
            for (const field of ['scope', 'evidence_ref']) {
                for (const [embedded] of signOff[field].matchAll(embeddedCommitPattern)) {
                    const normalized = embedded.toLowerCase();
                    if (normalized !== commit) {
                        throw new Error(
                            `stale evidence pack: ${path}.${field} references commit "${normalized}" which contradicts release_candidate.commit "${commit}"`,
                        );
                    }
                }
            }
            signedRefs.push(signOff.evidence_ref);
            signedEntries.push({ gate, path, date: parsedDate.date, dateUtcMs: parsedDate.utcMs });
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
    validateStaleness(pack, signedEntries, normalizedOptions);
}

if (import.meta.main) {
    let parsed;
    try {
        parsed = parseCliArgs(process.argv.slice(2));
    } catch (error) {
        console.error(`Accessibility evidence pack CLI error: ${error.message}`);
        console.error(usageText);
        process.exitCode = 2;
    }

    if (parsed?.help) {
        console.log(usageText);
    } else if (parsed) {
        try {
            validateEvidencePack(new TextDecoder('utf-8', { fatal: true }).decode(readFileSync(parsed.path)), parsed.options);
            const hasStalenessChecks = Object.keys(parsed.options).length > 0;
            console.log(hasStalenessChecks
                ? 'Accessibility evidence pack YAML schema, final classification, and staleness checks are valid.'
                : 'Accessibility evidence pack YAML schema and final classification are valid.');
        } catch (error) {
            console.error(`Accessibility evidence pack validation failed: ${error.message}`);
            process.exitCode = 1;
        }
    }
}
