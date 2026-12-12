import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, realpathSync, statSync } from 'node:fs';
import { isAbsolute, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { CORE_SCHEMA, load, types } from 'js-yaml';
import { marked } from 'marked';

export const defaultRepoRoot = fileURLToPath(new URL('..', import.meta.url));
export const defaultPackPath = fileURLToPath(
    new URL('../docs/accessibility-verification/release-candidate-2026-05-15-evidence-pack.md', import.meta.url),
);
export const trustedGitHubHost = 'github.com';
export const trustedGitHubOwner = 'Hexalith';
export const trustedGitHubRepo = 'Hexalith.FrontComposer';

const classificationHeading = 'Machine-Readable Classification';
const finalClassificationHeading = 'Final Release Classification';
const evidenceManifestHeading = 'Evidence Manifest';
// Recognize unquoted dates as a different type, but do not enable YAML merge keys.
const packSchema = CORE_SCHEMA.extend({ implicit: [types.timestamp] });
const classifications = ['ready', 'blocked', 'ready-with-accepted-constraints'];
const sanitizationStatuses = ['passed', 'pending', 'failed'];
const artifactRedactionStatuses = ['clean', 'redacted', 'pending-redaction', 'failed', 'not-applicable'];
const allowedRedactionsByStatus = {
    passed: new Set(['clean', 'redacted', 'not-applicable']),
    pending: new Set(['pending-redaction']),
    failed: new Set(['failed']),
};
const artifactIdPattern = /^[A-Za-z0-9][A-Za-z0-9._-]*$/u;
const msPerDay = 86_400_000;
const maxNegativeTimezoneOffsetMs = 12 * 60 * 60 * 1000;
const embeddedCommitPattern = /(?<![0-9a-f])[0-9a-f]{40}(?![0-9a-f])/giu;
const isoTimestampPattern = /^(\d{4}-\d{2}-\d{2})T(\d{2}):(\d{2}):(\d{2})(?:\.(\d{1,9}))?(Z|([+-])(\d{2}):(\d{2}))$/u;
const positiveNumericIdPattern = /^[1-9]\d*$/u;
const safeReleaseTagPattern = /^[A-Za-z0-9][A-Za-z0-9._+-]*$/u;
const safeFragmentPattern = /^#[A-Za-z0-9._-]+$/u;
const controlOrWhitespacePattern = /[\s\u0000-\u001F\u007F]/u;
const windowsDrivePathPattern = /^[A-Za-z]:/u;
const uriSchemePattern = /^([A-Za-z][A-Za-z0-9+.-]*):/u;
const rawUrlInProsePattern = /(?:https?|ftp|file|javascript|data|mailto|ssh):[^\s`<>)\]"']+/giu;
const hasRawUrlSchemePattern = /(?:https?|ftp|file|javascript|data|mailto|ssh):/iu;
const manifestArtifactIdHeaderPattern = /^artifact\s+id$/iu;
const manifestArtifactTypeHeaderPattern = /^artifact\s+type$/iu;
const manifestRefHeaderPattern = /^(?:path|evidence\s+path|evidence\s+ref|path\s+or\s+(?:immutable\s+)?ref|artifact\s+(?:path|link|ref))$/iu;
const manifestSanitizationHeaderPattern = /^sanitization(?:\s+(?:result|status))?$/iu;
const sensitiveArtifactTypePattern = /\b(?:screenshot|screenshots|recording|recordings|video|videos|audio|image|images|capture|captures|transcript|transcripts|log|logs|trace|traces|har|dump|dumps|external|attachment|attachments)\b/iu;
const sensitiveArtifactExtensionPattern = /\.(?:png|jpe?g|gif|webp|svg|bmp|tiff?|heic|mp4|webm|mov|mkv|avi|mp3|wav|m4a|ogg|log|har|trace|zip|tar|gz|tgz|txt|json|html|xml|csv|pdf)$/iu;
const supportedOptionKeys = new Set([
    'expectedCommit',
    'checkHead',
    'resolveHead',
    'cwd',
    'expectedBranchOrTag',
    'expectedCommitDate',
    'maxAgeDays',
    'now',
    'checkLinks',
    'repoRoot',
    'checkRemoteLinks',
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
    '  --check-links                         Verify all referenced repository-relative evidence files exist on disk.',
    '  --repo-root <dir>                     Repository root directory for --check-links (defaults to repository root).',
    '  --check-remote-links                  Probe trusted external HTTPS evidence URLs for HTTP link rot (uses GITHUB_TOKEN if set).',
    '  -h, --help                            Show this usage message.',
].join('\n');

export class CliUsageError extends Error {}

function isNonZeroCommitSha(value) {
    return typeof value === 'string' && /^[0-9a-f]{40}$/iu.test(value) && /[1-9a-f]/iu.test(value);
}

function normalizeCommitSha(value, label, ErrorType = Error) {
    if (!isNonZeroCommitSha(value)) {
        throw new ErrorType(`${label} must be a 40-character non-zero hexadecimal commit SHA`);
    }
    return value.toLowerCase();
}

function validateSafeFragment(fragment, label) {
    if (!safeFragmentPattern.test(fragment)) {
        throw new Error(`${label} has invalid fragment "${fragment}" (only #[A-Za-z0-9._-]+ anchors are allowed)`);
    }
}

function validatePathSegments(segments, label, allowPercentEncoding = true) {
    if (segments.length === 0) {
        throw new Error(`${label} must contain at least one path segment`);
    }
    for (const segment of segments) {
        if (!segment || segment === '.' || segment === '..') {
            throw new Error(`${label} must not contain empty segments or "." / ".." traversal`);
        }
        if (segment.includes('%')) {
            if (!allowPercentEncoding) {
                throw new Error(`${label} must not contain percent-encoded characters in canonical path segment "${segment}"`);
            }
            let current = segment;
            for (let pass = 0; pass < 2; pass++) {
                if (/%[^0-9a-f]|%.?$/iu.test(current)) {
                    throw new Error(`${label} contains malformed percent-encoding in segment "${segment}"`);
                }
                let decoded;
                try {
                    decoded = decodeURIComponent(current);
                } catch {
                    throw new Error(`${label} contains malformed percent-encoding in segment "${segment}"`);
                }
                if (decoded === '.' || decoded === '..'
                    || decoded.includes('/') || decoded.includes('\\')
                    || /[\u0000-\u001F\u007F]/u.test(decoded)) {
                    throw new Error(`${label} must not contain encoded traversal, path separators, or control characters in segment "${segment}"`);
                }
                if (decoded === current) break;
                if (pass > 0 || decoded.includes('%')) {
                    throw new Error(`${label} must not contain nested percent-encoding in segment "${segment}"`);
                }
                current = decoded;
            }
        }
    }
}

function validateTrustedExternalUrl(value, label) {
    if (!/^https:\/\/[^/?#]/iu.test(value)) {
        throw new Error(`${label} must be a well-formed https:// URL`);
    }
    const withoutScheme = value.slice('https://'.length);
    const authorityEndMatch = /[/?#]/u.exec(withoutScheme);
    const authorityEnd = authorityEndMatch ? authorityEndMatch.index : withoutScheme.length;
    const rawAuthority = withoutScheme.slice(0, authorityEnd);
    const remainder = withoutScheme.slice(authorityEnd);

    if (rawAuthority.includes('@')) {
        throw new Error(`${label} must not contain embedded credentials or userinfo`);
    }
    if (rawAuthority.includes(':')) {
        throw new Error(`${label} must not specify an explicit port`);
    }

    let parsed;
    try {
        parsed = new URL(value);
    } catch {
        throw new Error(`${label} is not a valid URL`);
    }
    if (parsed.protocol !== 'https:' || parsed.username !== '' || parsed.password !== '' || parsed.port !== '') {
        throw new Error(`${label} must be an https:// URL without credentials or explicit ports`);
    }
    const normalizedAuthority = rawAuthority.toLowerCase();
    if (parsed.hostname !== trustedGitHubHost || normalizedAuthority !== trustedGitHubHost) {
        throw new Error(
            `${label} uses untrusted host "${rawAuthority}" (only https://${trustedGitHubHost}/${trustedGitHubOwner}/${trustedGitHubRepo}/ is allowed)`,
        );
    }

    if (remainder.includes('?') || parsed.search !== '') {
        throw new Error(`${label} must not contain query parameters (prevents token leaks and non-canonical links)`);
    }

    const hashIndex = remainder.indexOf('#');
    const rawPath = hashIndex >= 0 ? remainder.slice(0, hashIndex) : remainder;
    const rawFragment = hashIndex >= 0 ? remainder.slice(hashIndex) : '';
    if (rawFragment) {
        validateSafeFragment(rawFragment, label);
    }

    if (!rawPath.startsWith('/') || rawPath.length <= 1) {
        throw new Error(`${label} must reference a canonical immutable path under https://${trustedGitHubHost}/${trustedGitHubOwner}/${trustedGitHubRepo}/`);
    }
    if (rawPath.endsWith('/')) {
        throw new Error(`${label} must not end with a trailing slash`);
    }

    const segments = rawPath.slice(1).split('/');
    validatePathSegments(segments, label, true);

    if (segments.length < 3
        || segments[0].toLowerCase() !== trustedGitHubOwner.toLowerCase()
        || segments[1].toLowerCase() !== trustedGitHubRepo.toLowerCase()) {
        const repoLabel = segments.length >= 2 ? `${segments[0]}/${segments[1]}` : rawPath;
        throw new Error(
            `${label} must reference repository https://${trustedGitHubHost}/${trustedGitHubOwner}/${trustedGitHubRepo}/ (untrusted repository "${repoLabel}")`,
        );
    }

    const rest = segments.slice(2);
    const kind = rest[0];
    let validShape = false;

    if (kind === 'actions' && rest[1] === 'runs') {
        if (rest.length === 3 && positiveNumericIdPattern.test(rest[2])) {
            validShape = true;
        } else if (rest.length === 5
            && positiveNumericIdPattern.test(rest[2])
            && ['attempts', 'jobs', 'artifacts'].includes(rest[3])
            && positiveNumericIdPattern.test(rest[4])) {
            validShape = true;
        }
    } else if (kind === 'releases' && rest[1] === 'tag') {
        if (rest.length === 3 && safeReleaseTagPattern.test(rest[2]) && !rest[2].includes('%')) {
            validShape = true;
        }
    } else if (kind === 'commit') {
        if (rest.length === 2 && isNonZeroCommitSha(rest[1])) {
            validShape = true;
        } else {
            throw new Error(`${label} uses an invalid commit SHA "${rest[1] ?? ''}" in /commit/ URL (pin a 40-character non-zero hexadecimal SHA)`);
        }
    } else if (kind === 'blob') {
        if (rest.length < 3) {
            throw new Error(`${label} must include both a 40-character commit SHA and file path in /blob/ URL`);
        }
        if (!isNonZeroCommitSha(rest[1])) {
            throw new Error(`${label} uses a mutable or invalid ref "${rest[1]}" in /blob/ URL (pin a 40-character non-zero hexadecimal commit SHA)`);
        }
        validShape = true;
    } else if (kind === 'tree') {
        throw new Error(`${label} uses a mutable /tree/ URL (use /commit/<40-hex-sha> or /blob/<40-hex-sha>/<path>)`);
    } else if (kind === 'pull') {
        if (rest.length === 2 && positiveNumericIdPattern.test(rest[1])) {
            validShape = true;
        } else if (rest.length === 4 && positiveNumericIdPattern.test(rest[1]) && rest[2] === 'commits' && isNonZeroCommitSha(rest[3])) {
            validShape = true;
        }
    } else if (kind === 'issues' || kind === 'discussions') {
        if (rest.length === 2 && positiveNumericIdPattern.test(rest[1])) {
            validShape = true;
        }
    }

    if (!validShape) {
        throw new Error(
            `${label} must use an immutable canonical GitHub path (/actions/runs/<id>, /releases/tag/<tag>, /commit/<40-hex>, /blob/<40-hex>/<path>, /pull/<n>, /issues/<n>, or /discussions/<n>)`,
        );
    }

    const fetchUrl = `https://${trustedGitHubHost}${rawPath}`;
    return { kind: 'external-url', raw: value, fetchUrl, normalizedUrl: `${fetchUrl}${rawFragment}` };
}

/** Validates a single accessibility evidence reference against trusted external origin and safe repo-relative path rules. */
export function validateEvidenceReference(value, label = 'evidence_ref') {
    if (typeof value !== 'string' || !value.trim()) {
        throw new Error(`${label} must be a non-empty string`);
    }
    if (controlOrWhitespacePattern.test(value)) {
        throw new Error(`${label} must not contain whitespace or control characters`);
    }
    if (value.includes('\\')) {
        throw new Error(`${label} must not contain backslashes`);
    }
    if (value.startsWith('//')) {
        throw new Error(`${label} must not be a protocol-relative URL or absolute path`);
    }
    if (value.startsWith('/')) {
        throw new Error(`${label} must be a normalized repository-relative path, not an absolute path`);
    }

    const schemeMatch = uriSchemePattern.exec(value);
    if (schemeMatch) {
        const scheme = schemeMatch[1].toLowerCase();
        if (scheme === 'https') {
            return validateTrustedExternalUrl(value, label);
        }
        if (scheme === 'http') {
            throw new Error(`${label} must use HTTPS (insecure http:// URLs are not allowed)`);
        }
        if (scheme === 'file') {
            throw new Error(`${label} must not use local file:// URIs`);
        }
        if (windowsDrivePathPattern.test(value) && scheme.length === 1) {
            throw new Error(`${label} must be a normalized repository-relative path, not a local Windows path`);
        }
        throw new Error(`${label} uses unsupported URI scheme "${scheme}:" (only trusted https:// URLs or repository-relative paths are allowed)`);
    }

    if (value.includes(':')) {
        throw new Error(`${label} must not contain ":" in a repository-relative path`);
    }
    if (value.includes('?')) {
        throw new Error(`${label} must not contain query parameters`);
    }

    const hashIndex = value.indexOf('#');
    const rawPath = hashIndex >= 0 ? value.slice(0, hashIndex) : value;
    const rawFragment = hashIndex >= 0 ? value.slice(hashIndex) : '';
    if (rawFragment) {
        validateSafeFragment(rawFragment, label);
    }
    if (!rawPath) {
        throw new Error(`${label} must include a repository-relative file path`);
    }
    if (rawPath.endsWith('/')) {
        throw new Error(`${label} must reference a file path, not a directory (trailing "/" is not allowed)`);
    }

    const segments = rawPath.split('/');
    validatePathSegments(segments, label, true);
    return { kind: 'repo-path', raw: value, relativePath: rawPath };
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
    if (options.checkLinks !== undefined) {
        if (typeof options.checkLinks !== 'boolean') {
            throw new Error('checkLinks option must be a boolean');
        }
        normalized.checkLinks = options.checkLinks;
    }
    if (options.repoRoot !== undefined) {
        if (typeof options.repoRoot !== 'string' || !options.repoRoot.trim()) {
            throw new Error('--repo-root must be a non-empty string');
        }
        normalized.repoRoot = options.repoRoot;
    }
    if (options.checkRemoteLinks !== undefined) {
        if (typeof options.checkRemoteLinks !== 'boolean') {
            throw new Error('checkRemoteLinks option must be a boolean');
        }
        normalized.checkRemoteLinks = options.checkRemoteLinks;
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
    if (normalized.repoRoot !== undefined && !normalized.checkLinks) {
        throw new Error('--repo-root requires --check-links');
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
        '--repo-root',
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
        if (name === '--check-links') {
            if (inlineValue !== undefined) {
                throw new CliUsageError('--check-links does not accept a value');
            }
            markSeen('--check-links');
            options.checkLinks = true;
            continue;
        }
        if (name === '--check-remote-links') {
            if (inlineValue !== undefined) {
                throw new CliUsageError('--check-remote-links does not accept a value');
            }
            markSeen('--check-remote-links');
            options.checkRemoteLinks = true;
            continue;
        }
        if (!valueOptions.has(name)) {
            throw new CliUsageError(`unknown option: ${name}`);
        }

        markSeen(name);
        let value = inlineValue;
        if (value === undefined) {
            const next = argv[index + 1];
            if (next === undefined
                || next.startsWith('--')
                || ((name === '--expected-branch-or-tag' || name === '--repo-root') && next.startsWith('-'))) {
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
        } else if (name === '--repo-root') {
            if (!value.trim()) {
                throw new CliUsageError('--repo-root must be a non-empty string');
            }
            options.repoRoot = value;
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
    if (options.repoRoot !== undefined && !options.checkLinks) {
        throw new CliUsageError('--repo-root requires --check-links');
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

function collectInlineTokens(tokens, collected) {
    if (!Array.isArray(tokens)) return;
    for (const token of tokens) {
        if (token.type === 'link') {
            if (typeof token.href === 'string') {
                collected.links.push(token.href);
            }
            continue;
        }
        if (token.type === 'codespan') {
            collected.codespans.push(token.text);
            continue;
        }
        if (token.type === 'html') {
            if (!token.raw.startsWith('<!--')) {
                collected.htmlFragments.push(token.raw);
            }
            continue;
        }
        if (token.type === 'text' || token.type === 'escape') {
            if (Array.isArray(token.tokens) && token.tokens.length) {
                collectInlineTokens(token.tokens, collected);
            } else if (typeof token.text === 'string') {
                collected.rawTexts.push(token.text);
            }
            continue;
        }
        if (Array.isArray(token.tokens) && token.tokens.length) {
            collectInlineTokens(token.tokens, collected);
        }
    }
}

function extractUrlsFromHtml(html) {
    const urls = [];
    for (const match of html.matchAll(/\b(?:href|src)\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s>]+))/giu)) {
        const value = (match[1] ?? match[2] ?? match[3] ?? '').trim();
        if (value) urls.push(value);
    }
    for (const [raw] of html.matchAll(rawUrlInProsePattern)) {
        const cleaned = raw.replace(/[.,;:]+$/u, '');
        if (cleaned && !urls.includes(cleaned)) {
            urls.push(cleaned);
        }
    }
    return urls;
}

function extractRawUrlsFromText(input) {
    const urls = [];
    for (const [raw] of input.matchAll(rawUrlInProsePattern)) {
        const cleaned = raw.replace(/[.,;:]+$/u, '');
        if (cleaned) urls.push(cleaned);
    }
    return urls;
}

function extractCellPlainText(tokens, label, { allowLinks = false } = {}) {
    const parts = [];
    const walk = (nodes) => {
        if (!Array.isArray(nodes)) return;
        for (const token of nodes) {
            if (token.type === 'html') {
                if (token.raw.startsWith('<!--')
                    && token.raw.endsWith('-->')
                    && !token.raw.slice(4, -3).includes('-->')) {
                    continue;
                }
                throw new Error(`${label} must not contain raw HTML`);
            }
            if (token.type === 'link') {
                if (!allowLinks) {
                    throw new Error(`${label} must not contain Markdown links`);
                }
                if (Array.isArray(token.tokens) && token.tokens.length) {
                    walk(token.tokens);
                } else if (typeof token.text === 'string') {
                    parts.push(token.text);
                }
                continue;
            }
            if (token.type === 'codespan' || token.type === 'escape') {
                if (typeof token.text === 'string') {
                    parts.push(token.text);
                }
                continue;
            }
            if (Array.isArray(token.tokens) && token.tokens.length) {
                walk(token.tokens);
            } else if (typeof token.text === 'string') {
                parts.push(token.text);
            }
        }
    };
    walk(tokens);
    return parts.join('').replace(/\s+/gu, ' ').trim();
}

/** Parses and validates a single Evidence Manifest Sanitization result cell fail-closed. */
export function parseManifestSanitizationResult(value, label = 'Sanitization result') {
    if (typeof value !== 'string' || !value.trim()) {
        throw new Error(`${label} must be a non-empty sanitization result`);
    }
    const trimmed = value.trim();
    const statusMatch = /^(passed|pending|failed)(?=$|[\s:;(.])/iu.exec(trimmed);
    if (!statusMatch) {
        throw new Error(`${label} ("${trimmed}") must begin with a canonical sanitization status (Passed, Pending, or Failed)`);
    }

    const status = statusMatch[1].toLowerCase();
    const afterStatus = trimmed.slice(statusMatch[0].length);
    let redaction = null;
    let remainder = afterStatus;

    const parenMatch = /^\s*\(([^)]+)\)/u.exec(afterStatus);
    if (parenMatch) {
        const qualifier = parenMatch[1].trim().toLowerCase();
        if (!artifactRedactionStatuses.includes(qualifier)) {
            throw new Error(
                `${label} has unrecognized redaction qualifier "(${parenMatch[1].trim()})" (allowed: ${artifactRedactionStatuses.join(', ')})`,
            );
        }
        if (!allowedRedactionsByStatus[status].has(qualifier)) {
            throw new Error(
                `${label} redaction qualifier "${qualifier}" is incompatible with status "${status}"`,
            );
        }
        redaction = qualifier;
        remainder = afterStatus.slice(parenMatch[0].length);
    }

    if (status === 'passed') {
        if (/\b(?:pending-redaction|unredacted|not\s+redacted|pending|failed)\b/iu.test(remainder)) {
            throw new Error(`${label} contains contradictory status or redaction text for status "passed"`);
        }
        const mentionsNotApplicable = /\bnot[- ]applicable\b/iu.test(remainder) || /\bn\/a\b/iu.test(remainder);
        const mentionsRedacted = /(?<!\b(?:not|nothing|none)\s)\bredacted\b/iu.test(remainder);
        if (redaction === null) {
            if (mentionsNotApplicable) {
                redaction = 'not-applicable';
            } else if (mentionsRedacted) {
                redaction = 'redacted';
            } else if (/\bclean\b/iu.test(remainder)) {
                redaction = 'clean';
            }
        } else if ((redaction === 'clean' || redaction === 'redacted') && mentionsNotApplicable) {
            throw new Error(`${label} contains contradictory "not-applicable" text for redaction "${redaction}"`);
        } else if (redaction === 'not-applicable' && mentionsRedacted) {
            throw new Error(`${label} contains contradictory "redacted" text for redaction "not-applicable"`);
        }
    } else if (status === 'pending') {
        if (/\b(?:passed|failed|clean|not[- ]applicable)\b/iu.test(remainder)
            || /(?<!\bnot\s)\bredacted\b/iu.test(remainder)) {
            throw new Error(`${label} contains contradictory status or redaction text for status "pending"`);
        }
    } else if (status === 'failed') {
        if (/\b(?:passed|clean|not[- ]applicable)\b/iu.test(remainder)) {
            throw new Error(`${label} contains contradictory status or redaction text for status "failed"`);
        }
    }

    return { status, redaction, text: trimmed };
}

function isSensitiveOrExternalArtifact(artifactTypeText, rowReferences) {
    if (artifactTypeText && sensitiveArtifactTypePattern.test(artifactTypeText)) {
        return true;
    }
    for (const ref of rowReferences) {
        if (ref.kind === 'external-url') {
            return true;
        }
        if (ref.kind === 'repo-path') {
            let decodedPath = ref.relativePath;
            try {
                decodedPath = decodeURIComponent(ref.relativePath);
            } catch {
                decodedPath = ref.relativePath;
            }
            if (sensitiveArtifactExtensionPattern.test(decodedPath)) {
                return true;
            }
        }
    }
    return false;
}

function validateArtifactSanitizationMapping(pack) {
    const raw = pack.artifact_sanitization_status;
    if (raw === null || typeof raw !== 'object' || Object.getPrototypeOf(raw) !== Object.prototype) {
        throw new Error('artifact_sanitization_status must be a mapping');
    }

    const entries = [];
    const seenLower = new Map();
    for (const [artifactId, entry] of Object.entries(raw)) {
        if (!artifactIdPattern.test(artifactId)) {
            throw new Error(
                `artifact_sanitization_status key "${artifactId}" must be a valid artifact id matching ${artifactIdPattern.source}`,
            );
        }
        const lowerId = artifactId.toLowerCase();
        if (seenLower.has(lowerId)) {
            throw new Error(
                `artifact_sanitization_status contains case-colliding duplicate artifact ids "${seenLower.get(lowerId)}" and "${artifactId}"`,
            );
        }
        seenLower.set(lowerId, artifactId);

        const path = `artifact_sanitization_status.${artifactId}`;
        mapping(entry, path, ['status', 'redaction']);
        if (!sanitizationStatuses.includes(entry.status)) {
            throw new Error(`${path}.status must be one of ${sanitizationStatuses.join(', ')}`);
        }
        if (!artifactRedactionStatuses.includes(entry.redaction)) {
            throw new Error(`${path}.redaction must be one of ${artifactRedactionStatuses.join(', ')}`);
        }
        if (!allowedRedactionsByStatus[entry.status].has(entry.redaction)) {
            throw new Error(
                `${path}.redaction ("${entry.redaction}") is incompatible with ${path}.status ("${entry.status}")`,
            );
        }
        entries.push([artifactId, entry]);
    }
    return entries;
}

function validateSanitizationRollup(pack, artifactEntries) {
    if (pack.final_classification !== 'blocked' && pack.sanitization_status !== 'passed') {
        throw new Error('non-blocked classification requires sanitization_status to be passed');
    }
    if (pack.final_classification !== 'blocked' && artifactEntries.length === 0) {
        throw new Error('non-blocked classification requires at least one entry in artifact_sanitization_status');
    }
    if (artifactEntries.length === 0) {
        return;
    }

    const failedIds = artifactEntries.filter(([, entry]) => entry.status === 'failed').map(([id]) => id);
    const pendingIds = artifactEntries.filter(([, entry]) => entry.status === 'pending').map(([id]) => id);
    const derivedStatus = failedIds.length > 0 ? 'failed' : (pendingIds.length > 0 ? 'pending' : 'passed');

    if (pack.sanitization_status !== derivedStatus) {
        if (derivedStatus === 'failed') {
            throw new Error(
                `sanitization_status ("${pack.sanitization_status}") contradicts artifact_sanitization_status: expected "failed" (failed artifact(s): ${failedIds.join(', ')})`,
            );
        }
        if (derivedStatus === 'pending') {
            throw new Error(
                `sanitization_status ("${pack.sanitization_status}") contradicts artifact_sanitization_status: expected "pending" (pending artifact(s): ${pendingIds.join(', ')})`,
            );
        }
        throw new Error(
            `sanitization_status ("${pack.sanitization_status}") contradicts artifact_sanitization_status: expected "passed" (all ${artifactEntries.length} artifact(s) are passed)`,
        );
    }
}

function validateEvidenceManifest(tokens, evidenceReferences, pack, artifactEntries) {
    const matches = [];
    for (const [index, token] of tokens.entries()) {
        if (token.type === 'heading' && token.depth === 2 && token.text === evidenceManifestHeading) {
            matches.push(index);
        }
    }
    if (matches.length === 0) return [];
    if (matches.length > 1) {
        throw new Error(`expected at most one ## ${evidenceManifestHeading} section`);
    }

    const start = matches[0] + 1;
    const end = tokens.findIndex((token, index) => index >= start && token.type === 'heading' && token.depth <= 2);
    const section = tokens.slice(start, end === -1 ? tokens.length : end);
    const tables = section.filter(token => token.type === 'table');

    if (tables.length === 0) {
        if (artifactEntries.length > 0) {
            throw new Error(`## ${evidenceManifestHeading} must contain a manifest table matching artifact_sanitization_status`);
        }
        if (pack.sanitization_status === 'passed') {
            throw new Error(`## ${evidenceManifestHeading} must contain a manifest table with at least one artifact when sanitization_status is "passed"`);
        }
        return [];
    }

    const manifestArtifacts = [];
    const manifestById = new Map();
    const manifestByLowerId = new Map();

    for (const [tableIndex, table] of tables.entries()) {
        const refColumns = new Set();
        const artifactIdColumns = [];
        const sanitizationColumns = [];
        const artifactTypeColumns = [];
        for (const [colIndex, headerCell] of table.header.entries()) {
            const normalizedHeader = headerCell.text.trim().toLowerCase().replace(/\s+/gu, ' ');
            if (manifestRefHeaderPattern.test(normalizedHeader)) {
                refColumns.add(colIndex);
            }
            if (manifestArtifactIdHeaderPattern.test(normalizedHeader)) {
                artifactIdColumns.push(colIndex);
            }
            if (manifestSanitizationHeaderPattern.test(normalizedHeader)) {
                sanitizationColumns.push(colIndex);
            }
            if (manifestArtifactTypeHeaderPattern.test(normalizedHeader)) {
                artifactTypeColumns.push(colIndex);
            }
        }
        if (refColumns.size === 0) {
            throw new Error(`Evidence Manifest table #${tableIndex + 1} must include a "Path or immutable ref" column`);
        }
        if (artifactIdColumns.length !== 1) {
            throw new Error(`Evidence Manifest table #${tableIndex + 1} must include exactly one "Artifact id" column`);
        }
        if (sanitizationColumns.length !== 1) {
            throw new Error(`Evidence Manifest table #${tableIndex + 1} must include exactly one "Sanitization result" column`);
        }
        if (artifactTypeColumns.length > 1) {
            throw new Error(`Evidence Manifest table #${tableIndex + 1} must not include duplicate "Artifact type" columns`);
        }

        const artifactIdColumn = artifactIdColumns[0];
        const sanitizationColumn = sanitizationColumns[0];
        const artifactTypeColumn = artifactTypeColumns[0] ?? -1;

        for (const [rowIndex, row] of table.rows.entries()) {
            const fallbackLabel = `row ${rowIndex + 1}`;
            const rawArtifactIdCell = row[artifactIdColumn];
            const artifactId = rawArtifactIdCell
                ? extractCellPlainText(rawArtifactIdCell.tokens, `Evidence Manifest (${fallbackLabel}) Artifact id`)
                : '';
            if (!artifactId || !artifactIdPattern.test(artifactId)) {
                throw new Error(
                    `Evidence Manifest (${fallbackLabel}) Artifact id ("${artifactId}") must be a valid artifact id matching ${artifactIdPattern.source}`,
                );
            }
            const lowerArtifactId = artifactId.toLowerCase();
            if (manifestByLowerId.has(lowerArtifactId)) {
                throw new Error(
                    `Evidence Manifest contains duplicate Artifact id "${artifactId}" (conflicts with "${manifestByLowerId.get(lowerArtifactId)}")`,
                );
            }
            manifestByLowerId.set(lowerArtifactId, artifactId);

            const rowReferences = [];
            for (const [colIndex, cell] of row.entries()) {
                const headerName = table.header[colIndex]?.text?.trim() || `column ${colIndex + 1}`;
                const cellLabel = `Evidence Manifest (${artifactId}) ${headerName}`;
                const collected = { links: [], codespans: [], rawTexts: [], htmlFragments: [] };
                collectInlineTokens(cell.tokens, collected);
                const htmlUrls = collected.htmlFragments.flatMap(extractUrlsFromHtml);
                const rawTextUrls = collected.rawTexts.flatMap(extractRawUrlsFromText);

                if (refColumns.has(colIndex)) {
                    const candidates = [];
                    if (collected.links.length > 0 || htmlUrls.length > 0) {
                        candidates.push(...collected.links, ...htmlUrls, ...rawTextUrls);
                        for (const code of collected.codespans) {
                            if (hasRawUrlSchemePattern.test(code) || code.includes('/') || code.includes('\\') || code.includes('..')) {
                                candidates.push(code);
                            }
                        }
                    } else if (collected.codespans.length > 0) {
                        candidates.push(...collected.codespans, ...rawTextUrls);
                    } else {
                        const plain = cell.text.trim();
                        if (!plain) {
                            throw new Error(`${cellLabel} must be a non-empty evidence reference`);
                        }
                        candidates.push(plain);
                    }

                    for (const candidate of candidates) {
                        const validated = validateEvidenceReference(candidate, cellLabel);
                        const record = { label: cellLabel, ...validated };
                        evidenceReferences.push(record);
                        rowReferences.push(record);
                    }
                } else {
                    const proseCandidates = [
                        ...collected.links,
                        ...htmlUrls,
                        ...rawTextUrls,
                        ...collected.codespans.flatMap(extractRawUrlsFromText),
                    ];
                    for (const candidate of proseCandidates) {
                        const validated = validateEvidenceReference(candidate, cellLabel);
                        evidenceReferences.push({ label: cellLabel, ...validated });
                    }
                }
            }

            const sanitizationHeader = table.header[sanitizationColumn]?.text?.trim() || 'Sanitization result';
            const sanitizationCell = row[sanitizationColumn];
            const sanitizationCellLabel = `Evidence Manifest (${artifactId}) ${sanitizationHeader}`;
            const sanitizationText = sanitizationCell
                ? extractCellPlainText(sanitizationCell.tokens, sanitizationCellLabel, { allowLinks: true })
                : '';
            const parsedSanitization = parseManifestSanitizationResult(sanitizationText, sanitizationCellLabel);

            const artifactTypeCell = artifactTypeColumn >= 0 ? row[artifactTypeColumn] : null;
            const artifactTypeText = artifactTypeCell
                ? extractCellPlainText(artifactTypeCell.tokens, `Evidence Manifest (${artifactId}) Artifact type`, { allowLinks: true })
                : '';
            const sensitiveOrExternal = isSensitiveOrExternalArtifact(artifactTypeText, rowReferences);

            const manifestArtifact = {
                artifactId,
                artifactType: artifactTypeText,
                status: parsedSanitization.status,
                redaction: parsedSanitization.redaction,
                sanitizationText: parsedSanitization.text,
                isSensitiveOrExternal: sensitiveOrExternal,
                references: rowReferences,
            };
            manifestById.set(artifactId, manifestArtifact);
            manifestArtifacts.push(manifestArtifact);
        }
    }

    if (manifestArtifacts.length === 0 && pack.sanitization_status === 'passed') {
        throw new Error(`## ${evidenceManifestHeading} must list at least one artifact when sanitization_status is "passed"`);
    }

    for (const artifact of manifestArtifacts) {
        if (!Object.hasOwn(pack.artifact_sanitization_status, artifact.artifactId)) {
            throw new Error(
                `artifact_sanitization_status is missing entry for Evidence Manifest artifact "${artifact.artifactId}"`,
            );
        }
        const yamlEntry = pack.artifact_sanitization_status[artifact.artifactId];
        if (yamlEntry.status !== artifact.status) {
            throw new Error(
                `sanitization status mismatch for artifact "${artifact.artifactId}": YAML artifact_sanitization_status has "${yamlEntry.status}" but Evidence Manifest has "${artifact.status}"`,
            );
        }
        if (artifact.redaction !== null && yamlEntry.redaction !== artifact.redaction) {
            throw new Error(
                `redaction status mismatch for artifact "${artifact.artifactId}": YAML artifact_sanitization_status has "${yamlEntry.redaction}" but Evidence Manifest has "${artifact.redaction}"`,
            );
        }
        if (artifact.isSensitiveOrExternal) {
            if (yamlEntry.redaction === 'not-applicable') {
                throw new Error(
                    `artifact_sanitization_status.${artifact.artifactId}.redaction cannot be "not-applicable" for external, media, or log artifact "${artifact.artifactId}"`,
                );
            }
            if (yamlEntry.status === 'passed' && artifact.redaction === null) {
                throw new Error(
                    `Evidence Manifest (${artifact.artifactId}) Sanitization result must explicitly record redaction status ("clean" or "redacted") for external, media, or log artifacts`,
                );
            }
        }
    }

    for (const [artifactId] of artifactEntries) {
        if (!manifestById.has(artifactId)) {
            throw new Error(
                `artifact_sanitization_status contains unknown artifact "${artifactId}" not listed in ## ${evidenceManifestHeading}`,
            );
        }
    }

    return manifestArtifacts;
}

function validateRepoRelativePaths(evidenceReferences, repoRoot) {
    const resolvedRoot = resolve(repoRoot);
    let realRoot;
    try {
        if (!existsSync(resolvedRoot) || !statSync(resolvedRoot).isDirectory()) {
            throw new Error(`--repo-root "${repoRoot}" does not exist or is not a directory`);
        }
        realRoot = realpathSync(resolvedRoot);
    } catch (error) {
        if (error.message.startsWith('--repo-root')) throw error;
        throw new Error(`--repo-root "${repoRoot}" is not accessible: ${error.message}`);
    }

    for (const ref of evidenceReferences) {
        if (ref.kind !== 'repo-path') continue;
        const candidatePath = resolve(realRoot, ref.relativePath);
        const rel = relative(realRoot, candidatePath);
        if (!rel || rel === '..' || rel.startsWith(`..${process.platform === 'win32' ? '\\' : '/'}`) || isAbsolute(rel)) {
            throw new Error(`link rot check failed: ${ref.label} ("${ref.raw}") resolves outside repository root`);
        }
        if (!existsSync(candidatePath)) {
            throw new Error(`link rot detected: ${ref.label} ("${ref.raw}") does not exist in repository root "${repoRoot}"`);
        }
        let realTarget;
        let stats;
        try {
            realTarget = realpathSync(candidatePath);
            stats = statSync(realTarget);
        } catch (error) {
            throw new Error(`link rot detected: ${ref.label} ("${ref.raw}") cannot be inspected: ${error.message}`);
        }
        const realRel = relative(realRoot, realTarget);
        if (!realRel || realRel === '..' || realRel.startsWith(`..${process.platform === 'win32' ? '\\' : '/'}`) || isAbsolute(realRel)) {
            throw new Error(`link rot check failed: ${ref.label} ("${ref.raw}") symlink resolves outside repository root`);
        }
        if (!stats.isFile()) {
            throw new Error(`link rot detected: ${ref.label} ("${ref.raw}") must reference a regular file, not a directory`);
        }
    }
}

/** Probes validated trusted external HTTPS evidence URLs fail-closed for HTTP link rot. */
export async function verifyExternalEvidenceLinks(references, options = {}) {
    if (!Array.isArray(references)) {
        throw new Error('references must be an array');
    }
    const fetchImpl = options.fetchImpl ?? globalThis.fetch;
    if (typeof fetchImpl !== 'function') {
        throw new Error('HTTP fetch implementation is unavailable for remote link-rot verification');
    }
    const timeoutMs = options.timeoutMs ?? 10_000;
    if (!Number.isSafeInteger(timeoutMs) || timeoutMs < 1) {
        throw new Error('timeoutMs must be a positive integer');
    }
    const maxRedirects = options.maxRedirects ?? 3;
    if (!Number.isSafeInteger(maxRedirects) || maxRedirects < 0) {
        throw new Error('maxRedirects must be a non-negative integer');
    }
    const token = options.token ?? (process.env.GITHUB_TOKEN || process.env.GH_TOKEN || undefined);

    const grouped = new Map();
    for (const item of references) {
        let label = 'evidence_ref';
        let validated;
        if (typeof item === 'string') {
            validated = validateEvidenceReference(item, label);
        } else if (item && typeof item === 'object' && typeof item.raw === 'string') {
            label = typeof item.label === 'string' && item.label.trim() ? item.label : label;
            validated = validateEvidenceReference(item.raw, label);
        } else {
            throw new Error('each reference in verifyExternalEvidenceLinks must be a string or { label, raw } object');
        }
        if (validated.kind !== 'external-url') continue;
        const labels = grouped.get(validated.fetchUrl) ?? [];
        if (!labels.includes(label)) labels.push(label);
        grouped.set(validated.fetchUrl, labels);
    }

    for (const [initialUrl, labels] of grouped.entries()) {
        const labelText = labels.join(', ');
        let currentUrl = initialUrl;
        let response;

        for (let redirectCount = 0; redirectCount <= maxRedirects; redirectCount++) {
            const headers = {
                Accept: 'text/html, application/json;q=0.9, */*;q=0.1',
                'User-Agent': 'Hexalith.FrontComposer-EvidencePackValidator',
            };
            if (token && currentUrl.startsWith(`https://${trustedGitHubHost}/`)) {
                headers.Authorization = `Bearer ${token}`;
            }

            const probe = async (method) => {
                try {
                    return await fetchImpl(currentUrl, {
                        method,
                        headers,
                        redirect: 'manual',
                        signal: AbortSignal.timeout(timeoutMs),
                    });
                } catch (error) {
                    throw new Error(`link rot verification failed: ${labelText} ("${currentUrl}") request error: ${error.message}`);
                }
            };

            response = await probe('HEAD');
            if (response.status === 405 || response.status === 501) {
                await response.body?.cancel?.().catch(() => {});
                response = await probe('GET');
            }

            if (response.status >= 300 && response.status < 400) {
                const location = response.headers?.get?.('location');
                await response.body?.cancel?.().catch(() => {});
                if (!location) {
                    throw new Error(`link rot verification failed: ${labelText} ("${currentUrl}") returned HTTP ${response.status} without Location header`);
                }
                if (redirectCount === maxRedirects) {
                    throw new Error(`link rot verification failed: ${labelText} ("${initialUrl}") exceeded ${maxRedirects} redirects`);
                }
                let nextUrl;
                try {
                    nextUrl = new URL(location, currentUrl).toString();
                } catch {
                    throw new Error(`link rot verification failed: ${labelText} ("${currentUrl}") returned invalid redirect Location "${location}"`);
                }
                let validatedRedirect;
                try {
                    validatedRedirect = validateTrustedExternalUrl(nextUrl, `${labelText} redirect target`);
                } catch (error) {
                    const authHint = /^https:\/\/github\.com\/login(?:[/?#]|$)/iu.test(nextUrl)
                        ? ' (set GITHUB_TOKEN if repository authentication is required)'
                        : '';
                    throw new Error(
                        `link rot verification failed: ${labelText} ("${currentUrl}") redirected to untrusted or non-canonical URL "${nextUrl}": ${error.message}${authHint}`,
                    );
                }
                currentUrl = validatedRedirect.fetchUrl;
                continue;
            }
            break;
        }

        await response.body?.cancel?.().catch(() => {});
        if (response.status >= 200 && response.status < 300) {
            continue;
        }
        if (response.status === 404 || response.status === 410) {
            throw new Error(`link rot detected: ${labelText} ("${currentUrl}") returned HTTP ${response.status}`);
        }
        if (response.status === 401 || response.status === 403) {
            throw new Error(
                `link rot verification blocked: ${labelText} ("${currentUrl}") returned HTTP ${response.status} (set GITHUB_TOKEN if repository authentication is required)`,
            );
        }
        throw new Error(`link rot verification failed: ${labelText} ("${currentUrl}") returned unexpected HTTP ${response.status}`);
    }
}

/** Validates the YAML summary, final classification declaration, trusted evidence references, and optional staleness/link-rot constraints. */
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
        ...textKeys, ...listKeys, 'final_classification', 'release_candidate', 'stakeholder_sign_offs',
        'sanitization_status', 'artifact_sanitization_status',
    ]);
    for (const key of textKeys) text(pack[key], key);
    for (const key of listKeys) textList(pack[key], key);
    if (!classifications.includes(pack.final_classification)) {
        throw new Error(`final_classification must be one of ${classifications.join(', ')}`);
    }
    if (!sanitizationStatuses.includes(pack.sanitization_status)) {
        throw new Error(`sanitization_status must be one of ${sanitizationStatuses.join(', ')}`);
    }
    const artifactEntries = validateArtifactSanitizationMapping(pack);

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
    const evidenceReferences = [];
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
            const validatedRef = validateEvidenceReference(signOff.evidence_ref, `${path}.evidence_ref`);
            evidenceReferences.push({ label: `${path}.evidence_ref`, ...validatedRef });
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
    validateSanitizationRollup(pack, artifactEntries);
    validateProseFinalClassification(tokens, pack.final_classification);
    const manifestArtifacts = validateEvidenceManifest(tokens, evidenceReferences, pack, artifactEntries);
    validateStaleness(pack, signedEntries, normalizedOptions);
    if (normalizedOptions.checkLinks) {
        validateRepoRelativePaths(evidenceReferences, normalizedOptions.repoRoot ?? defaultRepoRoot);
    }
    return { evidenceReferences, manifestArtifacts };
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
            const { evidenceReferences } = validateEvidencePack(
                new TextDecoder('utf-8', { fatal: true }).decode(readFileSync(parsed.path)),
                parsed.options,
            );
            if (parsed.options.checkRemoteLinks) {
                await verifyExternalEvidenceLinks(evidenceReferences);
            }
            const hasStalenessChecks = Boolean(
                parsed.options.expectedCommit
                || parsed.options.checkHead
                || parsed.options.expectedBranchOrTag
                || parsed.options.expectedCommitDate
                || parsed.options.maxAgeDays,
            );
            const hasLinkChecks = Boolean(parsed.options.checkLinks || parsed.options.checkRemoteLinks);
            if (hasStalenessChecks && hasLinkChecks) {
                console.log('Accessibility evidence pack YAML schema, final classification, staleness, and link-rot checks are valid.');
            } else if (hasStalenessChecks) {
                console.log('Accessibility evidence pack YAML schema, final classification, and staleness checks are valid.');
            } else if (hasLinkChecks) {
                console.log('Accessibility evidence pack YAML schema, final classification, and link-rot checks are valid.');
            } else {
                console.log('Accessibility evidence pack YAML schema and final classification are valid.');
            }
        } catch (error) {
            console.error(`Accessibility evidence pack validation failed: ${error.message}`);
            process.exitCode = 1;
        }
    }
}
