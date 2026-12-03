# Platform adapter

Everything runtime-specific in the eval-runner lives here, behind one seam. The rest of the skill, the scripts, the case format, the grader, and the modes are written against this seam and stay platform-agnostic. No model name is hardcoded anywhere; a model is just a value the adapter forwards if a runtime needs one, never a list this skill maintains.

## The adapter config file

An adapter is a JSON file the scripts read. A working Claude Code adapter ships at `assets/adapter-claude-code.json`:

```json
{
  "name": "claude-code",
  "invocation": ["claude", "-p", "{prompt}", "--output-format", "stream-json",
                 "--verbose", "--dangerously-skip-permissions"],
  "auth_env": "ANTHROPIC_API_KEY",
  "transcript": { "format": "stdout-jsonl" },
  "skill_dir": ".claude/skills",
  "load_signal": { "skill_tool": "Skill", "read_tool": "Read" },
  "env_passthrough": []
}
```

| Key | Required | Meaning |
|---|---|---|
| `invocation` | yes | argv template for one non-interactive run. `{prompt}` (alias `{query}`) is replaced with the composed input, `{cwd}` with the case's clean working directory. |
| `auth_env` | no | name of the one env var the runtime reads for its credential. Forwarded from the host **only when set non-empty** — forwarding an empty string overrides the runtime's own credential fallback and breaks auth. |
| `transcript` | no | `{"format": "stdout-jsonl"}` (default; stdout captured as the JSONL transcript) or `{"format": "file", "path": "transcript.jsonl"}` (runtime writes a file in the cwd). |
| `skill_dir` | no | directory under the cwd where the runtime discovers skills. Default `.claude/skills`. Used to stage the skill under test and trigger mode's synthetic skill. |
| `load_signal` | trigger mode | which tool calls count as a skill load: `{"skill_tool": "Skill", "read_tool": "Read"}` (the defaults). See trigger detection below. |
| `env_passthrough` | no | extra host env var names to forward into the run, for runtimes that need more than the auth var. Empty unless a runtime forces it. |

### Discovery

`run_evals.py` and `run_triggers.py` locate the adapter in this order:

1. `--adapter <path>` on the command line.
2. `BMAD_EVAL_ADAPTER` env var pointing at a config file.
3. `adapter.json` or `.bmad-eval-adapter.json` beside the cases/queries file.

When no adapter is configured, quality evaluation prepares the cases and records them as skipped, and trigger evaluation records an unscored skip. Trigger evaluation rejects an invalid or missing explicitly configured adapter instead of reporting a skip. When the current runtime is Claude Code and no project adapter exists, pass `--adapter {skill-root}/assets/adapter-claude-code.json`.

## Invocation and isolation

The runner fills the invocation template with the input (any `state_prefix` already prepended) and the clean working directory, runs the command from that directory, and waits for completion. Before invoking, it stages into the cwd: the skill under test at `<cwd>/<skill_dir>/<skill-name>/`, and any case fixtures.

For quality, variant, and baseline evaluation, the runner creates a new run directory outside all selected skill sources. Run IDs have a random suffix, and a collision still fails rather than reusing an existing workspace. The adapter's `skill_dir` is a nonempty relative path with forward-slash separators, such as `.claude/skills`. Empty, dot and parent components, platform-reserved names or characters, trailing spaces or periods, and symlink redirections are not allowed. The runner copies the selected skill into a new entry rather than linking back to the original. Links within the selected skill are copied as file or directory contents, not as links. External, dangling, and cyclic links are rejected. A fixture or preexisting entry cannot substitute for the skill copy. Invalid staging prevents every adapter invocation in the evaluation, including its bare baseline runs.

The subprocess environment is built from scratch, never inherited, so host shell config, memories, and tokens cannot bias the result. It contains exactly: `PATH`, a fresh empty `HOME` at `<case>/.home`, `CLAUDE_CONFIG_DIR` inside that HOME, the `auth_env` var when set non-empty on the host, and any `env_passthrough` keys present on the host. There is no container, no terminal emulation, and no credential file staging.

For a baseline run the runner issues the same command twice from the same input: once with the selected skill staged in the working directory and once without that skill. Both configurations receive the same configured fixtures. For a variant run it stages the full skill in one config and the `--variant-path` skill in the other.

## Transcript schema

The transcript tells `run_evals.py` where timing and token counts live and tells the grader how to read tool calls and the final message. The scripts read line-delimited JSON events: `assistant` events carry `message.content[]` items (a `tool_use` item has `name` and `input`; usage blocks carry token counts), and a `result` event's usage block is authoritative for totals. A runtime whose events differ needs its own accounting branch — that branch belongs here, behind the seam, not in a mode or the grader.

## Trigger detection: "did the skill load"

Trigger mode does not measure output; it measures whether the description caused the skill to fire. `run_triggers.py` stages a synthetic skill (unique name) in `skill_dir`, sends each query through the invocation command, and scans the transcript for a load. Each query runs several times because firing is probabilistic; the trigger rate is the fraction of runs that loaded the skill.

Trigger mode uses the same portable relative `skill_dir` spelling in a fresh query workspace. It rejects symlink redirection and never reuses a run or query directory. The plain or quoted skill frontmatter name must represent a single portable path component, and both generated directory names must fit within 255 UTF-8 bytes. Cleanup removes only the unchanged synthetic manifest owned by that query and its directory if empty. Siblings, edits, replacement files, and redirected paths are left untouched.

Only `tool_use` events count as a load: a `skill_tool` call whose `skill` input (or its `name` input if `skill` is absent) exactly names the synthetic skill, or a `read_tool` call whose `file_path` identifies the exact staged synthetic `SKILL.md`. A native absolute path or a path relative to the query working directory is accepted. Paths using parent traversal, links to the manifest from elsewhere, replacement files, and Read events from a replaced query working directory do not count. Recognized tools must supply the corresponding identifier as a nonempty string, even when they did not load the synthetic skill. A mention in other arguments or in the runtime's init event is not a load.

A trigger query passes only after every requested run exits with code zero and supplies a complete UTF-8 JSONL transcript. A file transcript must be created during the run at its configured portable relative path in the query working directory, without symlink redirection or other hard links. Both transcript sources use LF or CRLF line separators. Every nonblank line must be a typed JSON object, with at least one inspectable nonempty assistant event before the final `result`. If present, the result's `is_error` must be `false` and its `subtype` must be `"success"`. A complete transcript with no load event is a valid non-trigger observation.

The trigger runner requires a nonempty query list, a positive `--runs-per-query`, and an invocation with a `{query}` or `{prompt}` placeholder. Each placeholder in the argv template is expanded once, so braces in the query itself are passed literally. An incomplete query has `pass: false`, a null trigger rate, and per-attempt errors in `triggers-result.json`. The command exits nonzero if any query lacks complete evidence. If every query has complete evidence, the command writes the measured scores normally, even when a score misses its expectation.

## Adding a runtime

Write an adapter file declaring the keys above; add `skill_dir` and `load_signal` if you want trigger mode. Add no model list and no provider branch anywhere else; if a value beyond these is needed, it belongs in the adapter, not in a script or a prompt.
