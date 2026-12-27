---
title: "FrontComposer HFC1002 publication"
ticket: "Hexalith/Hexalith.CiCd#46"
status: built
interactive: true
review: medium
baseline_revision: "42c40d695232f76a1421882595e3510c04d0209b"
---

# FrontComposer HFC1002 publication

[HFC1002](https://hexalith.github.io/FrontComposer/diagnostics/HFC1002) returned HTTP 200 with no redirect. GitHub recorded [deployment 8877928081](https://github.com/Hexalith/FrontComposer/actions/runs/52083404717/job/161045292222) as successful on **2026-12-27 at 08:47:22 UTC**. The [Pages run](https://github.com/Hexalith/FrontComposer/actions/runs/52083404717) records approval by `jpiquot`.

| Revision | Identity |
| --- | --- |
| [FrontComposer documentation source](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4486ef32b385927f674c2fc0e76ed4459dd3ec5a) | `4486ef32b385927f674c2fc0e76ed4459dd3ec5a` |
| [Builds v6.24.3](https://github.com/Hexalith/Hexalith.Builds/commit/f2b7186a7c9e95a74236320d12aa7ef2db4b38e5) | `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` |
| [Static site deployed from main](https://github.com/Hexalith/FrontComposer/commit/fd2ebb36e87c59688890e03e12ae2cf8108475d4) | `fd2ebb36e87c59688890e03e12ae2cf8108475d4` |
| Published article SHA-256 | `c0f272e1f8f76568a942959747825c9dcf2528bad17d417f3be144ae4c65f6ff` |

FrontComposer Documentation owns the article. The Hexalith Pages administrator controls the destination. Hexalith.CiCd owns the publication procedure. The original host had no site serving this prefix. The product repository's default project path would include `Hexalith.`. The approved, dedicated public [FrontComposer repository](https://github.com/Hexalith/FrontComposer) supplies the required path with built-in branch publication. Only static output and `.nojekyll` went to GitHub. I excluded the machine-specific DocFX manifest and source maps. No product, diagnostic, test or hosted workflow changes were needed.

## Verification & AC Proof

| ID | Implementation | Executed test or command | Observed result |
| --- | --- | --- | --- |
| Source and contract | [Registry](https://github.com/Hexalith/Hexalith.FrontComposer/blob/4486ef32b385927f674c2fc0e76ed4459dd3ec5a/docs/diagnostics/diagnostic-registry.json#L107-L123), CiCd `tools/frontcomposer_pages.py:41` | [Push CI 51967603068](https://github.com/Hexalith/Hexalith.FrontComposer/actions/runs/51967603068/attempts/1), `pwsh -NoProfile ./eng/validate-docs.ps1` | Push CI passed. Two clean builds passed with SDK 11.0.101 and DocFX 2.82.0. The HTML retained the registry URL. |
| Publication | CiCd `docs/frontcomposer-pages.md:9` and `tools/frontcomposer_pages.py:27` | Pages, environment and deployment APIs, Builds v6.24.3 guard commitlint | Public HTTPS, root of main, no custom domain, only main allowed, mandatory owner review, administrator bypass off. Commitlint passed with zero warnings. Built-in Pages published after approval. No remaining administrator action for this deployment. |
| Static content | CiCd `tools/frontcomposer_pages.py:60` | Compare the full second export against `git archive` of the deployed commit | 1,126 files identical. No workflow files in the static site. |
| HTTP | CiCd `tools/frontcomposer_pages.py:105` | Direct GET and `curl -fsSL --max-redirs 0` on 2026-12-27 at 08:50:19 UTC | 200 text/html, zero redirects, exact extensionless URL. Body matched the artifact byte for byte. CSS, JS, navigation JSON and HFC1001 also returned 200. |
| F25 320×225 | [Live keyboard test](https://github.com/Hexalith/Hexalith.FrontComposer/blob/4486ef32b385927f674c2fc0e76ed4459dd3ec5a/tests/e2e/specs/responsive-accessibility.spec.ts#L1317-L1336) | Firefox, ArrowRight, Tab, Enter at 08:47:34 UTC | Passed on the first attempt. The popup kept the exact URL and HTTP 200. The title contained “Unsupported field type”. The body showed HFC1002 and “How To Fix” with a supported projection property type and a custom renderer. |
| F25 1280×900 | Same live keyboard test | Firefox, ArrowRight, Tab, Enter at 08:47:47 UTC | Passed the same URL, HTTP, title, diagnostic and both remedy checks on the first attempt. |
| Local CiCd checks | `tools/tests/test_frontcomposer_pages.py` | `python3 -B tools/tests/test_frontcomposer_pages.py -v` and `python3 -B tools/tests/test_repository_inputs.py` | 7 and 41 tests passed. Direct evidence, registry and pin checks on all three new files passed. The local patch applies to the recorded baseline. Full hosted CiCd validation was outside the local review scope. |

The Release Counter.Web host came from the approved source. From `tests/e2e` with Node 24.22.1 and the locked dependencies, both cases passed without retries, skips or interception.

```bash
FC_VERIFY_PUBLISHED_HELP=1 npx playwright test specs/responsive-accessibility.spec.ts --project=firefox --grep 'published HFC1002' --workers=1 --retries=0
```

## Review

An independent medium two-pass review covered the operator procedure, preparation and verification tool, tests, and FrontComposer callers. The reviewer found that the local check accepted the remedies in reverse order. A failing regression test confirmed this. The corrected check enforces the order required by Firefox within the same section. The revised export and live comparison passed. The GitHub deployment and reviewer records supplied the separate hosted proof. No findings were rejected.

The CiCd change stays local for review. The live route uses GitHub's built-in Pages service. Future refreshes require a new approved static export and environment review. [CiCd #46](https://github.com/Hexalith/Hexalith.CiCd/issues/46) and [FrontComposer #141](https://github.com/Hexalith/Hexalith.FrontComposer/issues/141) identify the owner and QA handoff.
