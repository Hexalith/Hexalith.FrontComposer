## [4.0.1](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v4.0.0...v4.0.1) (2026-07-16)

### Bug Fixes

* update localization and identifier alignment for accessibility and governance compliance ([d9c19a4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d9c19a4fb837357af10f6f1aa630232f670557c4))

## [4.0.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v3.2.2...v4.0.0) (2026-07-15)

### ⚠ BREAKING CHANGES

* **mcp:** remove the public SkillBenchmark* surface from
Hexalith.FrontComposer.Mcp; repository maintainers now run the
non-packable Shell.Tests.Bench harness.

### Features

* **tests:** add BenchmarkHarnessGovernanceTests and update BenchmarkHarnessTests ([0a84e81](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0a84e818b0ce220f291510ad094340f7296bb488))

### Bug Fixes

* add logging governance tests and capturing logger implementations ([3356ae7](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3356ae7e9758fc95d86bcccf8b485d9a497ace91))
* add unit tests for FrontComposerHotPathLog telemetry events ([615605e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/615605e3a358a542dcbb49b5b82601e60db7eb28))
* add unit tests for FrontComposerWarningLog to validate logging behavior ([32db5c3](https://github.com/Hexalith/Hexalith.FrontComposer/commit/32db5c3460a4aa0ae6382ae9db36fa42e512ffd3))
* **ci:** restore MCP package baseline in boundary test ([a47041e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a47041e6b032264c6627706a8d404bfe3b752b82))
* realign CS1591 documentation policy and add governance tests for compliance ([d17cacd](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d17cacd2e1d2bdc1b439089290954a62615e4434))
* **shell:** implement route contract ([ddc32c0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ddc32c0ebfe18886a303558c9a3a038a1d65948d))
* **shell:** restore scope-skip attribution and guard fault fan-out ([65a72a6](https://github.com/Hexalith/Hexalith.FrontComposer/commit/65a72a62c51d406e0a06466d051e354bf496b914))
* update AppHost NuGet audit suppression policy and add governance tests ([84273ba](https://github.com/Hexalith/Hexalith.FrontComposer/commit/84273bac14c00e0051872d91ee9be8761317b2af))
* update subproject commits for Hexalith.Builds, Hexalith.Memories, and Hexalith.Tenants ([c410e4d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c410e4d109ca266b65c5525afd3960af68e488e8))
* update subproject references and add blocked status for branch mismatch ([426a864](https://github.com/Hexalith/Hexalith.FrontComposer/commit/426a864710a36a47dae2f6c542c9ad3455fe8cff))
* update subproject references for Hexalith.EventStore and Hexalith.Memories ([634d2de](https://github.com/Hexalith/Hexalith.FrontComposer/commit/634d2de66801ce1956e70b6c57052c805b31882e))
* update subproject references for Hexalith.EventStore and Hexalith.Memories ([bdc7779](https://github.com/Hexalith/Hexalith.FrontComposer/commit/bdc77790c46e6074ec279cd61c6dfbe2652775da))

### Code Refactoring

* **mcp:** relocate benchmark harness ([a7e9447](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a7e94471243a97bfe9493486ffff84a740a6f315))

## [3.2.2](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v3.2.1...v3.2.2) (2026-07-14)

### Bug Fixes

* **release:** prepare v3.2 suppression ledger ([832ba09](https://github.com/Hexalith/Hexalith.FrontComposer/commit/832ba09599e2da368f53e97c1251086ae1530e99))
* **release:** support immutable evidence bundles ([8045b34](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8045b34e0b4a6cd298c1755a41a6589789d7c163))

## [3.2.1](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v3.2.0...v3.2.1) (2026-07-14)

### Bug Fixes

* **release:** support immutable evidence bundles ([e0a56f8](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e0a56f81d07024097db976ab20371ca8e3ca6394))

## [3.2.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v3.1.1...v3.2.0) (2026-07-14)

### Features

* **cli:** add new review patches for CLI package split and update submodule references ([1142847](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1142847b4935c2a00d4c75a981483cd9c988a987))

### Bug Fixes

* **ci:** preserve visual diff merge base ([0d4ff6d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0d4ff6d06831cb5bcdc34bfb1be70b3f0d605bed))
* **cli:** update story status to in-progress and refresh sprint status timestamps ([5718f85](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5718f85b93ede05393219eae49dcc801b34323bd))
* **release:** prepare v3.2 suppression ledger ([c3636db](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c3636dbd570044275c8590175cfd466755ec7167))
* **release:** validate packages against 3.0 baseline ([5e3398c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5e3398cc1e36e6f5010df435223dadbaf86999a8))

## [3.1.1](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v3.1.0...v3.1.1) (2026-07-14)

### Bug Fixes

* **tooling:** accept deferred review paths ([0f8a6f2](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0f8a6f22a76df6a9a62e9f06a01270b15a1d6636))

## [3.1.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v3.0.0...v3.1.0) (2026-07-14)

### Features

* add core migration and file handling functionality to Hexalith FrontComposer CLI ([7f53cf3](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7f53cf3fede00fa1e4911bd0078b18d35b0b6978))

### Bug Fixes

* **release:** validate packages against 3.0 baseline ([bbdb02a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/bbdb02aac40a02104a15f064761ae27e3958d2a2))

## [3.0.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v2.0.4...v3.0.0) (2026-07-14)

### ⚠ BREAKING CHANGES

* update package validation baselines to 2.0.4 and adjust tests accordingly

### Features

* Add scripts for packing and validating FrontComposer NuGet packages ([54cd414](https://github.com/Hexalith/Hexalith.FrontComposer/commit/54cd4147e5bb6ab935a739979f7d7d156173e17c))
* Enhance release evidence workflow with LLM benchmark and signing verification improvements ([19f8903](https://github.com/Hexalith/Hexalith.FrontComposer/commit/19f8903774c619b75c609af71130557244b771ef))

### Bug Fixes

* **build:** build the Aspire AppHost in Debug only, not the Release CI build ([4e49e4a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4e49e4ab94fea71f63cc2d3747f76092cdbbc813))
* **build:** resolve Hexalith dependency mode independent of Configuration ([50d86fa](https://github.com/Hexalith/Hexalith.FrontComposer/commit/50d86fac88e8de9d18ecc819d7e7f6353d85ad1d))
* **build:** restore the Aspire AppHost by building it in all configurations ([f7c4503](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f7c45039e9a4e23d4854163f377e8ee3725cb82e))
* **release:** recognize conventional breaking markers ([67d7c19](https://github.com/Hexalith/Hexalith.FrontComposer/commit/67d7c19c0c2f588b6d56e1b655dab0eea6ab1327))
* **shell:** restore scope-skip attribution and guard fault fan-out ([#58](https://github.com/Hexalith/Hexalith.FrontComposer/issues/58)) ([6cfaad8](https://github.com/Hexalith/Hexalith.FrontComposer/commit/6cfaad8d687b8b36c1ba4b9f7d36213f34007c05))
* update ExceptionGuard to unwrap wrapped process-fatal exceptions and restore null/empty guard in GeneratedLiteral ([23a59ad](https://github.com/Hexalith/Hexalith.FrontComposer/commit/23a59ad919b1c67ee05eede5a130c396841f6bbe))
* update package validation baselines to 2.0.4 and adjust tests accordingly ([9ca3c82](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9ca3c825a851ebbdd158e7ae13f5e91446da4fe7))
* update status to review and restore subproject references for EventStore and Memories ([daa667f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/daa667f8ac9a18cec39fcba32e6eb0dbd80e84b8))
* update subproject reference for Hexalith.Builds ([3c6542f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3c6542fb9805e2613c12ae765cfc557b05f6bbf8))
* update subproject references and document review findings for storage scope and snapshot publisher consolidation ([8af6e14](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8af6e141aed0df941a6f0a8299e995191045a0b6))
* update subproject references for Hexalith.Builds and Hexalith.Memories ([d05d723](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d05d723d0732ef062c9a1b18be9af971136c3086))
* update subproject references for Hexalith.EventStore and Hexalith.Memories ([5560bc5](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5560bc5340def0e0cbaba7fa8f597e5b28f2d6da))
* update subproject references for Hexalith.EventStore and Hexalith.Memories ([def2724](https://github.com/Hexalith/Hexalith.FrontComposer/commit/def2724572e098eee7577f1191e43945b218c073))
* update subproject references for Hexalith.EventStore and Hexalith.Parties ([e914c61](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e914c615ea395b469c6ca3fd53dafdad159e559e))
* update subproject references for Hexalith.EventStore and Hexalith.Tenants ([91873c0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/91873c0c845fa97cdb380109efdf200ed7e2a2e2))

## [2.0.4](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v2.0.3...v2.0.4) (2026-07-12)


### Bug Fixes

* update status of Story 11.13 to done and adjust migration target to v3.0.0 ([32ac411](https://github.com/Hexalith/Hexalith.FrontComposer/commit/32ac411b074678c30087318d095a10c4e58d6580))
* update subproject reference for Hexalith.Memories ([f4fdfa0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f4fdfa0074046c95bd74dceaf2a31b1a242960b3))

## [2.0.3](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v2.0.2...v2.0.3) (2026-07-12)


### Bug Fixes

* update subproject references for Hexalith.EventStore and Hexalith.Memories ([5a27c40](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5a27c40d90f543ac1e44bd2ec9b8858534fc3a7c))

## [2.0.2](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v2.0.1...v2.0.2) (2026-07-12)


### Bug Fixes

* update subproject references for Hexalith.Builds, Hexalith.Commons, Hexalith.Memories, and Hexalith.Parties ([ff0095b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ff0095b900647df4f3cf2f90896d52e827e0f822))

## [2.0.1](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v2.0.0...v2.0.1) (2026-07-12)


### Bug Fixes

* update status to done for Story 11.11 and adjust related documentation ([8f28078](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8f2807821218adedec87f88f2a237256e8db2088))

# [2.0.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.12.0...v2.0.0) (2026-07-12)


* refactor!: govern the FrontComposer 2.0 package split ([b6e985f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b6e985f40ec697dd1927dabf14152c318cd931d9))


### Bug Fixes

* CI/CD ([723e3e1](https://github.com/Hexalith/Hexalith.FrontComposer/commit/723e3e1640dfb7e083b31b6481f88f8461500d10))
* **ci:** pin clean consumers to fluent v5 ([3eafa3f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3eafa3fa34de19bc599ae5471066e2b2d072b9a4))
* correct link path for hexalith-llm-instructions.md in copilot instructions ([522d835](https://github.com/Hexalith/Hexalith.FrontComposer/commit/522d83573d36fb24b321922356d2b3c627f8e6fd))
* **release:** build contracts test prerequisite ([f32a986](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f32a9862a0b39d09cc45589750e278c67a49d9c3))
* update subproject reference for Hexalith.EventStore ([cf3ff8c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/cf3ff8ca8cf4829f7ec18f9ab3347b2ac701de97))
* update subproject reference for Hexalith.EventStore ([5023637](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5023637fa3e89f8cc738c6afae3d18a8ad1ffb77))
* update subproject references for Hexalith.AI.Tools, Hexalith.EventStore, and Hexalith.Memories ([8c638df](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8c638df712d3b09a9376949cf9de8c11d02513c4))


### Features

* Add review findings and decisions for Story 11.5; update subproject references for Hexalith.Builds and Hexalith.EventStore ([0c7e5c7](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0c7e5c74f18b2a5c11c70a77a727713373720964))
* Add Story 11.14 for updating architecture, project context, UX trace, and package compatibility documentation; update sprint status and subproject references ([b39c891](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b39c891874caee06239d1fa01061af3e5216dc6f))
* Introduce Typography and TypographyStyle for Fluent UI integration ([4d24036](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4d24036d6c59fd53a76761ffdef8c797509f4008))
* Reopen Story 11.5 for rework; update baseline and add normal/reduced motion visual evidence ([f1d8d73](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f1d8d73edc7fe69cf3cc3220ec5b29f144c55c37))


### BREAKING CHANGES

* UI, runtime, and testing-owned types now resolve from
Contracts.UI, Shell, and Testing packages instead of Contracts.

# [1.12.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.11.0...v1.12.0) (2026-07-11)


### Bug Fixes

* update testing harness status to done ([df16faa](https://github.com/Hexalith/Hexalith.FrontComposer/commit/df16faa5a446e5e75c727f4f9bf9008b1d154ca0))


### Features

* **testing:** harden harness failure modes ([8086851](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8086851e47215d658489d9dd318d473063abbd7e))

# [1.11.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.10.0...v1.11.0) (2026-07-11)


### Features

* Add BMAD configuration and skill manifests for version 6.10.0 ([26b125a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/26b125a00e5b7664a70d84289a5f2d77af30b6f8))

# [1.10.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.9.3...v1.10.0) (2026-07-10)


### Features

* add initial Playwright configuration for navigation and workflow UI ([7bbdddb](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7bbdddbdf187936b95f1671d8c8f52f21444a9fe))

## [1.9.3](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.9.2...v1.9.3) (2026-07-10)


### Bug Fixes

* refresh accessibility visual baselines ([92faf6d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/92faf6d3af9ffc662405751a70ccf00799c39bc0))

## [1.9.2](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.9.1...v1.9.2) (2026-07-09)


### Bug Fixes

* update last_updated timestamp and add story 11.6 for testing harness failure modes ([ee0fe69](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ee0fe69cefe2949096b91c980a27b938dd6725c0))

## [1.9.1](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.9.0...v1.9.1) (2026-07-09)


### Bug Fixes

* update story status to review and adjust sprint tracking for dead-CSS remediation ([289bb09](https://github.com/Hexalith/Hexalith.FrontComposer/commit/289bb099b8305be513b8e1ce0e88f5f574cc50cf))

# [1.9.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.8.1...v1.9.0) (2026-07-09)


### Features

* Align FrontComposer CI/CD with Tenants reusable workflows ([d79d767](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d79d7675a80d0436677f8ebd82f5c588a286dd55))

## [1.8.1](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.8.0...v1.8.1) (2026-07-08)


### Bug Fixes

* update subproject commits for Hexalith references ([c505baa](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c505baa9b99fa01eb0a9a09e0b4d324ed40d44c9))

# [1.8.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.7.0...v1.8.0) (2026-07-08)


### Features

* add specification for running all tests and fixing failures ([1e06627](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1e0662767a6df9da971b0ed50b450524d5a4782f))

# [1.7.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.6.1...v1.7.0) (2026-07-08)


### Bug Fixes

* **docs:** update Node.js and .NET SDK references in documentation to reflect current requirements ([92edc30](https://github.com/Hexalith/Hexalith.FrontComposer/commit/92edc300e5de8778c81d60bbc781613d9e1d1f21))
* update .NET SDK version from 10.0.302 to 10.0.302 across workflows and evidence files ([9ca8772](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9ca8772424c06ced8875619e930ac13970e06c52))


### Features

* harden MCP lifecycle and validation ([238aaa3](https://github.com/Hexalith/Hexalith.FrontComposer/commit/238aaa37c1ef56a95437d3b522026394017ddc85))

## [1.6.1](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.6.0...v1.6.1) (2026-07-06)


### Bug Fixes

* **shell:** improve header action contrast ([7fd8204](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7fd820410f2daeda2ef51709ebbfbbb5bd14aa4e))

# [1.6.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.5.0...v1.6.0) (2026-07-06)


### Features

* Enhance Status Overview and When State Typo projections with filtering capabilities ([16f1ff4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/16f1ff4197843ee580584da9746172285789c0ac))
* Refactor projection templates to use tables for rendering and enhance detail section handling; update styles and tests for improved functionality ([7cba197](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7cba19794617d917a260a08e853e4f06af458f65))

# [1.5.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.4.0...v1.5.0) (2026-07-06)


### Features

* add HttpClient service and refactor form field handling in tests ([310b26c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/310b26cb68a146eae1ea78f0942334f3b42a0f99))
* add support for static web assets in test environment and include Fluent UI script in App.razor ([c0bba42](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c0bba428195990e7d55650a1abdc9f5fae7a5136))
* Enhance IncrementCommandForm with interactive field notifications and improved rendering ([e0bee30](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e0bee309b1e1e4a98fc974bde37fa421a53abcf7))
* Implement IDisposable in FcPendingCommandSummary and add event for PendingCommandState changes; enhance dialog title rendering and update tests ([2a8fd7c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2a8fd7c1b74665710c361df290cadfa3e7b67896))

# [1.4.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.3.0...v1.4.0) (2026-07-05)


### Bug Fixes

* **auth:** harden EventStore token relay lifecycle ([faedff0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/faedff03a9490d38af821ccd32c0175d9681ffb4))
* **references:** update subproject commits for Hexalith.EventStore and Hexalith.Memories ([b8229a5](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b8229a533ff668d9df97bf1889f4f3c9943c9dd8))
* **shell:** derive nav routes from the canonical kebab slug contract ([daaa3d7](https://github.com/Hexalith/Hexalith.FrontComposer/commit/daaa3d7699989b01e37645cbc5456c023dc2045a))
* **shell:** harden system theme watcher against disposal races ([276597c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/276597ce5ca402e9f7421bd64da489c59abdc04a))
* **shell:** link projection empty-state stylesheet globally ([4c98670](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4c9867084b678686c2ac6885d24e9fedb3541176))
* **sourcetools:** harden generated-code emission ([cb481aa](https://github.com/Hexalith/Hexalith.FrontComposer/commit/cb481aa831ac490838e60c2745aa5a4badc8eba7))
* **ui:** render page headers with real FcPageHeader parameters ([535823d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/535823ddf15d3793e4cdbf4d3ea90a6c5f132a99))


### Features

* Update Hexalith.Builds subproject reference and enhance CI governance tests ([cdf4048](https://github.com/Hexalith/Hexalith.FrontComposer/commit/cdf40484ca044504a32d0499f7ab966d18734f34))


### Performance Improvements

* **shell:** key reordering home and navigation loops ([ce3ed65](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ce3ed654b4f664aecf4000fa157c478a7c0204af))

# [1.3.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.2.0...v1.3.0) (2026-07-05)


### Features

* Update adapter configuration and review model in policy.toml; update Hexalith.Memories subproject reference ([30e5823](https://github.com/Hexalith/Hexalith.FrontComposer/commit/30e58238ce9268e4f4d99e5c104fdcabed18c4e9))

# [1.2.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.1.0...v1.2.0) (2026-07-05)


### Features

* Update Hexalith.Builds subproject reference and enhance CI governance tests ([#49](https://github.com/Hexalith/Hexalith.FrontComposer/issues/49)) ([e36b96a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e36b96a4a87db9cdd743de88d59cf475a614dfba))

# [1.1.0](https://github.com/Hexalith/Hexalith.FrontComposer/compare/v1.0.0...v1.1.0) (2026-07-05)


### Features

* Add UX design validation report, PRD addendum, and detailed UX artifacts ([b42ab49](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b42ab4919e74f51798d44777c4075b66bf51b557))

# 1.0.0 (2026-07-05)

### Retrospective upgrade note

* **MCP schema negotiation:** FrontComposer 1.0.0 contains a [prerelease change](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e468fcd9060211c56db5c4a113cfd0e539662d2f)
  to the stale-descriptor `McpSchemaNegotiationResult.AgentCategory`. If your code consumes that
  result directly, update category filters to match `projection_unavailable` instead of
  `projection temporarily unavailable`. The negotiation diagnostic code
  `HFC-MCP-STALE-DESCRIPTOR` did not change. Ordinary MCP projection resource reads report stale
  descriptors with the separate wire category `stale_descriptor`.

### Bug Fixes

* **8-6a:** apply chunk-4 review patches and flip story to done ([746c54f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/746c54f4c5eb711d9aa1ac3fab04f25392b3a48e))
* add missing packing for Hexalith.FrontComposer.Contracts DLL and PDB files ([087b9c2](https://github.com/Hexalith/Hexalith.FrontComposer/commit/087b9c2ed960a4b2e4102e4c997ff8722575d489))
* **apphost:** wire Tenants__BaseAddress and run the sample domain service ([aa45072](https://github.com/Hexalith/Hexalith.FrontComposer/commit/aa45072a0ffba394963b50acc59768eaba680a02))
* correct submodule name for Hexalith.Parties in .gitmodules ([7b4235c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7b4235c4b87eae253e2a7061cb05ee4579c38e24))
* mark Hexalith.Parties subproject as dirty ([96fde94](https://github.com/Hexalith/Hexalith.FrontComposer/commit/96fde94b92a91f7fca97ae57b3373bc1bcfeec80))
* **navigation:** ensure only a single active sidebar item via longest-prefix match ([0d535f7](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0d535f76b43d0b10d384708d3f6a6bffb613f2ee))
* **pact:** normalize PowerShell path examples to forward slashes ([0fed269](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0fed269ef36ec34b1df33259ace572e3e0ec22d0)), closes [#13](https://github.com/Hexalith/Hexalith.FrontComposer/issues/13)
* pin fluent v5 in package-boundary test and relax commitlint rules ([1de4394](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1de43942b1b56a1735d794d01f0aa09183d73e7c))
* pin host proxy ports to avoid conflicts with Windows reserved ranges ([7f964e8](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7f964e869b91d742f3223dcde249fbf41ed1e989))
* refactor FcHamburgerToggle to improve CSS scoping and visibility of navigation toggle ([3bdaa17](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3bdaa179fe768cafc926bbbc7a74082d0ee5dae5))
* **release:** apply Story 12.4 round-11 review CR-12-4-P250..P264 ([471c7fc](https://github.com/Hexalith/Hexalith.FrontComposer/commit/471c7fcc5d013b5eb7ed2e0fa1b1edb68cd36e38))
* remove non-existent Commons.UniqueIds project from solution ([b294f85](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b294f8598eed952261fbc273fb3e7d15966aafd9))
* remove unused .fc-page-header__actions class from CSS ([f4910d7](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f4910d793e6ff0b2f844e50ecb78e2ac28e2305d))
* remove unused fc-page-header CSS file ([e070553](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e070553667291579abae99e04934227370ef381c))
* **schema:** apply 8-6a Group C review patches ([dbe8ba4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/dbe8ba420a79f657caba4f269cc325b1e670262a))
* **shell:** keep a single active sidebar item via longest-prefix nav match ([2c9eb7b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2c9eb7bb69ae214bd6f6b90b1f4ad632227c2ed6))
* **shell:** right-align header actions and move user name into the account menu ([#46](https://github.com/Hexalith/Hexalith.FrontComposer/issues/46)) ([3c45bee](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3c45bee05fef33252bff412122279b6bf3291555))
* **shell:** suppress route-heading focus ring for keyboard focus too ([01938d9](https://github.com/Hexalith/Hexalith.FrontComposer/commit/01938d99cb5c861d5964034e9df6e055d4536607))
* stack navigation menu labels below icons ([4ae67b5](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4ae67b5889f8f4070634671add5c3ea93bf1619a))
* Story 11.6 code review patches and close to done ([076d69e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/076d69ef821109de4aa4a0682303389e6b4eb3fd))
* Story 11.7 code review patches and close to done ([652c68f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/652c68f3ae944af997c04fe5ec3d56a3caf2908b))
* **tenants-ui:** bump Hexalith.Tenants to register EventStore gateway client ([5ebcda5](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5ebcda5c0c2dbd842ad41023ac5d46b72289f175))
* **tests:** extract Story 12.4 red-phase tests out of Governance class ([43239aa](https://github.com/Hexalith/Hexalith.FrontComposer/commit/43239aa95a2a7fce497e4cd04af13ef38d2898ff))
* update AI assistant instructions and submodule references ([d102550](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d102550548b3464985fea66214ed9ca8ce2e23b7))
* update attestation action references from v2 to v4 in governance tests and documentation ([74ef1d9](https://github.com/Hexalith/Hexalith.FrontComposer/commit/74ef1d98e4fde2368f40cc22b13f014a0e530711))
* update event handling for FluentMenuItem to use OnClick instead of [@onclick](https://github.com/onclick) ([d807268](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d807268bb25ca7180ce04edabef4f02dc8888efd))
* update FluentAccordionItem from Heading to Header parameter across components and tests ([1509fc0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1509fc02cc1da07e21c1482b48f10ab9db877e4f))
* update FrontComposerNavigation layout for improved CSS isolation and styling ([6402ad7](https://github.com/Hexalith/Hexalith.FrontComposer/commit/6402ad7576d5c3c85dc70e058b6a754318de4cf1))
* update global CSS for skip links and add stylesheet reference in FrontComposerShell ([048e793](https://github.com/Hexalith/Hexalith.FrontComposer/commit/048e793e6fbfd0f902fc1c084027f78b0dbe42f3))
* update Hexalith.EventStore.Aspire to version 3.21.0 ([3e40d8b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3e40d8b2747de90210eb5b6b58d68030781f55c8))
* update Microsoft.FluentUI.AspNetCore.Components to version 5.0.0-rc.4-26180.1 ([07a52e8](https://github.com/Hexalith/Hexalith.FrontComposer/commit/07a52e8f0bfd751397999b36e713466e21e9cc2d))
* update namespace from IdeParityCounter to IdeParity.Counter for consistency ([90602b2](https://github.com/Hexalith/Hexalith.FrontComposer/commit/90602b2be297a970469a9279394edf4abfd672c4))
* update READY_BUFFER_TARGET to maintain a minimum of 5 ready-for-dev stories ([5353408](https://github.com/Hexalith/Hexalith.FrontComposer/commit/53534088bfff48053ee7180453ba1ad752a66014))
* update redirect URIs and disable inbound claim mapping for OIDC ([1dd7231](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1dd7231dee41eb07631a611de5768d0fe62d75fc))
* update sprint status and change proposals with approval status and implementation evidence ([79373f4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/79373f4dd74f17695ef0fbd1d0186a18497b836b))
* update sprint status and mark Epic 12 as done in retrospective ([7681ab1](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7681ab104251b36a155d92b667df5b075782f337))
* update styles in FrontComposerShell for better text visibility ([9b94c81](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9b94c812ce8ab35df0731dacdc84b60e1d148c22))
* update submodule references for Hexalith.EventStore and Hexalith.Tenants ([7639885](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7639885f9d8fbb034fc5c2e1618c1c9875ff52bb))
* update subproject commit reference for Hexalith.Tenants ([c057a00](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c057a00c27cbb21152644187dba4b0e899923783))
* update subproject commit reference for Hexalith.Tenants ([e064573](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e06457377dae4f69747c267699f6889754ec1f80))
* update subproject commit reference for Hexalith.Tenants ([2574b01](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2574b017406da7b11e701d30e718e6ae6ae40dee))
* update subproject commit reference for Hexalith.Tenants ([a3df148](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a3df1482b9df144997f62d4515e1dc466c0f7047))
* update subproject reference for Hexalith.AI.Tools to latest commit c120a32 ([4ea118b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4ea118b0c86a0053b52e70baadf2421999704715))


### Features

* add action items for Epic 11 regarding command/projection route-contract unification and Contracts kernel split ([b773573](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b7735733344c0ee1987057bc3a01a942aa417de5))
* add AppTitle configuration and update footer copyright formatting ([512c708](https://github.com/Hexalith/Hexalith.FrontComposer/commit/512c708f89a48b787c59bf21a6e4175bc48933f3))
* add aspire.config.json for appHost configuration ([9a7cbff](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9a7cbff0f357b6ddf2d617900f423411256d9db8))
* add BuildingPeople icon to FcFluentIcons ([24eff50](https://github.com/Hexalith/Hexalith.FrontComposer/commit/24eff5023e616cd5e0deeda6f9b17e7772b6f365))
* Add CSS for FC-DTL aggregate detail back-link affordances with focus styles ([c730389](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c730389c44930d83ee82cd28f3cfec407bc84a92))
* Add destructive confirmation dialog and form abandonment guard components ([70c206a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/70c206a89094dff79b153e8f1cebe3ceffea38fe))
* Add Epic 12 for Release Certification and Evidence Alignment ([f46e30b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f46e30bdc57d82327693f0f611d7fab9aa432b38))
* Add FcHomeCard component for per-card rendering in Home directory ([5dc89d5](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5dc89d5a2a435b281d9ea66b4383176cae657504))
* Add FcPageHeader component with styling and tests for document title and route-level heading ([80afcd9](https://github.com/Hexalith/Hexalith.FrontComposer/commit/80afcd92fb764251d2337defeb3877ee2341fb76))
* add focus restoration styles for accessibility in FcPageHeader ([322aa72](https://github.com/Hexalith/Hexalith.FrontComposer/commit/322aa72fa3204fa60aacf2f222883745358e7583))
* Add FrontComposer UI for Tenants and Parties modules ([d7c65ed](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d7c65edf700eff0b08b7273a18030da6c0fc6f5d))
* add GitHub workflows for Dependabot, CodeQL, Commitlint, and Dependency Review ([5adc17e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5adc17ea73dfe1c9b86f42826d77256186cb6f3d))
* Add global search and status filter components for enhanced data grid functionality ([41637c0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/41637c0adb22cf0e65d19fc4d6defb57e93aa357))
* Add implementation readiness report and sprint change proposal ([e94ed93](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e94ed936ef80475bd616db43f1754cbf8f20e9d0))
* add initial project documentation for Hexalith.FrontComposer ([451830b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/451830b5d20ec207cd14d268f493de486c144b5c))
* Add Level 1 format annotations for currency and relative time ([248343a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/248343ab47d50477d73e8e267e30cbf3b7696c26))
* Add multiple sprint change proposals for process improvements and governance ([712c583](https://github.com/Hexalith/Hexalith.FrontComposer/commit/712c5838a420756600185ed47c0da968106b1a3f))
* add OIDC configuration handling and tests for FrontComposer UI ([165eb42](https://github.com/Hexalith/Hexalith.FrontComposer/commit/165eb42b0e670f8ac88bb74af1603e435a68a93e))
* add orchestration and complexity files for Epic 8 breakdown ([e118a62](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e118a6279e1f07b411b94ba68763b33d3fa51ac5))
* add orchestration and complexity files for Epic 9, update agent configuration timestamps ([b85aec6](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b85aec624624b7128096d5ce645118c6f8f1d4e8))
* add Page Toolbar component documentation for search, filters, and actions ([462b029](https://github.com/Hexalith/Hexalith.FrontComposer/commit/462b0291af4a8023c2d58aa669f2ea44709cd87e))
* Add pending command polling and summary components ([2c194c2](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2c194c2149bdd20ece3e1623ae89484e3651d4fc))
* Add ProjectionEmptyStateCtaAttribute for empty state call to action ([c5c8461](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c5c8461da96c2d43fc699e57c6e097279fd7e915))
* Add recurring BMAD story code review job documentation ([a7de977](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a7de977e2d2eb64ab9c70608c726786f59d123b7))
* Add retrospectives for Epic 8 and Epic 9, and create Epic 11 for deferred hardening ([bb06655](https://github.com/Hexalith/Hexalith.FrontComposer/commit/bb06655f833ba27b321b7a4f4f65906a6ff0cef4))
* add reusable FcPageToolbar component with search, filter, and tab functionality ([ff8a2af](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ff8a2afa2cb30088d8b910c42478681df08e09a0))
* Add sprint change proposal to pin .NET SDK to 10.0.302 ([02e267c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/02e267c99750afda5bff0820582108123c79f830))
* Add sprint change proposals for E11 Contracts kernel split, route-contract decision, PRD-AI-1 disposition, and REL-AI-1 release evidence gate ([3b96613](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3b96613811791b86e815d1ecf5eb318900a79acc))
* Add sprint change proposals for Tenants UI and Row-Level New-Item Producer ([401e857](https://github.com/Hexalith/Hexalith.FrontComposer/commit/401e857f3a2d4404630e79731a24d99708fd98b4))
* **auth:** Implement authentication services and options validation ([7296206](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7296206893f3f46d8b1660bb5ef913e98ed54a40))
* **cli:** close Story 9-2 with code-fix tests, tool-packaging smoke, and migration safety hardening ([df24d7a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/df24d7a2eb6bbf2c9bfa7bc486a28eaa7ea93df8))
* **cli:** introduce Hexalith FrontComposer CLI for migration and inspection ([2b2ed62](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2b2ed62f89ea01af195c3a09764582cc528af3a8))
* Close DW-0666 and update tests for UNC and drive-relative slug normalization policy ([c57cce0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c57cce06f1d2b08048c897f43dfc4f5423d4df88))
* Complete mutation and property testing implementation with enhanced validation and reporting ([5c9a4ff](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5c9a4ffe37c04df4d3b41e9c747fc8994d096405))
* Complete story 5-5 on command idempotency and optimistic updates ([143cae2](https://github.com/Hexalith/Hexalith.FrontComposer/commit/143cae282c9d032968eafd6f2ac415e58ee85629))
* Complete story 5-6 build-time infrastructure enforcement and observability ([c9613d4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c9613d459b68cf202f1ba6b786940b46d0f2b92b))
* **devmode:** convert buttons and inputs to Fluent UI components in DevMode annotations ([80994ac](https://github.com/Hexalith/Hexalith.FrontComposer/commit/80994ac72b128f3315337970109b6a799ea2f8b8))
* document accepted submodule pointer bumps for Story 9.2 and update orchestration state ([f30a8ec](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f30a8ec4cf15740eaaa46b81008de4d9d3f61158))
* enforce configuration-driven Hexalith dependency mode ([a0e3310](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a0e33109753846dbdaa993084227cfad385b905a))
* Enhance command authorization and localization support ([cda325d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/cda325d951c80da5b6e144f277d3812d17a516f3))
* enhance FcPageHeader role handling and add diagnostics for blank headings ([61b3b65](https://github.com/Hexalith/Hexalith.FrontComposer/commit/61b3b65baef9f85a9e5065123587ffdfac81acac))
* enhance FcSettingsDialog with Done button and corresponding tests ([a36cd9f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a36cd9f35afd6afae86b5e3ff939789eaffe0ed4))
* Enhance LLM benchmark and release governance ([0cbd31a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0cbd31a175eed182054408524a35b428a3d884f2))
* Enhance MCP Manifest and Projection Rendering ([7a69cdf](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7a69cdf9201a8fd4bc6bd89eb82dc75a77dede53))
* enhance navigation behavior to support direct navigation for single entry contexts and improve flyout rendering ([1456f57](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1456f5751fb4247bf78067bb91f89ab74cbd4455))
* Enhance pending command handling during reconnections ([db55b1c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/db55b1ce44a79d138de3ef4db2c42008b2ec3c64))
* enhance project references and package configurations for Hexalith modules ([a2b209c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a2b209c21fb3e140e9294870a4ae189b28a28a54))
* Enhance provider verification and contract validation in CI workflow ([1873fde](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1873fdeeeff0c70bf9a88e2cff7e02a3d94fb934))
* Enhance quarantine governance with batch reintroduction and CI-diet improvements ([cf087d0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/cf087d0aef34fe353dfa0a5900c615d9f372be37))
* enhance release process with Python script for packaging and update test workflow ([1792100](https://github.com/Hexalith/Hexalith.FrontComposer/commit/179210014f2267fe507c4d3e995948aae4f6d755))
* Enhance release workflow with attestations and id-token permissions; add regression tests for release evidence scenarios ([9a2c6b6](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9a2c6b6f184e1e6f768275d11bbd483c6522ab0e))
* Implement authorization for command dispatching ([66bfd76](https://github.com/Hexalith/Hexalith.FrontComposer/commit/66bfd76681ac92673fac1065a6ef42d23125b509))
* Implement badge system for enum statuses with localization support ([35d2b60](https://github.com/Hexalith/Hexalith.FrontComposer/commit/35d2b60d26f931e5324e16ccd6378f02fce38784))
* Implement D2 follow-up for Two-Call Lifecycle & Agent Command Semantics ([1a9fbae](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1a9fbaeeec5c4a1c7d9cc96bdd1cd25f695a0fdb))
* Implement DataGrid navigation state management with persistence effects ([3a52986](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3a529869cbd4106c8072c4e8576cde1737f5802d))
* Implement density management components and settings dialog ([6f52f22](https://github.com/Hexalith/Hexalith.FrontComposer/commit/6f52f22a7b5b362046eb8da033ee7f10fca3bd56))
* implement Epic 8 - Aspire-grade visual refresh with neutral chrome and colored status icons ([1d1f93f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1d1f93f6c6efe5cf8a6728aabddc136b179dfd98))
* Implement EventStore integration with command and query services ([1b8f383](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1b8f383cbcea24332ef8accf79a2be617d137ddc))
* Implement expanded row functionality with reducers and state management ([7a0c30b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7a0c30bd77296ef74c97e952d216c5fb9e53c5c2))
* Implement FC-LST and FC-DTL aggregate page components with state management and tests ([e1ae065](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e1ae065c653c8ce1aaeac8dca712367c2b26f082))
* Implement flaky test quarantine and CI governance enhancements ([4d36036](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4d360361548d69b1fed2f327505d457f936c8dff))
* Implement IDE parity matrix revalidation and diagnostics ([79bb837](https://github.com/Hexalith/Hexalith.FrontComposer/commit/79bb83711d67c8669424beb471425a3e6e8470e6))
* Implement Level 3 field-slot functionality with registry and rendering support ([1ffff20](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1ffff205aa86bb47614dd97198fc32fcd1a33d19))
* Implement lifecycle tracking and ULID generation for MCP commands ([0ce65c9](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0ce65c923806919b440cb7325e0a41f300262714))
* Implement LLM benchmark gate and enhance release governance ([84fb905](https://github.com/Hexalith/Hexalith.FrontComposer/commit/84fb905572f25f9ce1793152a63d520c59b1b884))
* Implement MCP schema negotiation and agent contract hardening (Story 11.5) ([0246689](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0246689d8f268ddd4cb04ef0faa490e51b791f1a))
* Implement navigation state management and viewport handling ([27e3b32](https://github.com/Hexalith/Hexalith.FrontComposer/commit/27e3b327718a3ed75c5fb4ff7c92fe24a9c510b9))
* implement pending-status reopen governance test and update story status to review ([c8cbd2c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c8cbd2cfcf0cf92353a81e3d037f1f1ccb6877ad))
* Implement project-wide governance policy for UI components to use FrontComposer or Fluent UI v5 ([6edc855](https://github.com/Hexalith/Hexalith.FrontComposer/commit/6edc855211224d355a6166a248e69953f8eb3106))
* Implement projection connection state management and UI components ([de4298e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/de4298eca6e302e62ec309beff040da0a764740b))
* Integrate specimen support into Counter application ([0f6f4ab](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0f6f4ab02d8422f22b05a97045e64db4cdd8eb60))
* Introduce scoped projection subscriptions and detail notifications ([98f8072](https://github.com/Hexalith/Hexalith.FrontComposer/commit/98f8072823a97f55d0eef584cd60fa22b76de7a8))
* **nav:** implement declarative navigation entries for global shell menu ([5393e58](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5393e5850768f2338b28cdb39fe0387906ba0f69))
* **pact:** Add consumer-driven contract tests for EventStore interactions ([5e9730a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5e9730a4ff2ee743dd309409d262ec5327446dec))
* pin Aspire.Hosting.Keycloak version and enhance comment for clarity ([6abeee0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/6abeee021acaefb39d255ab851026438d9e91b3e))
* Reconcile legacy epic numbering and close readiness residuals in planning artifacts ([893a0bb](https://github.com/Hexalith/Hexalith.FrontComposer/commit/893a0bbbfe88f25a0434a96395689de12effa218))
* **schema:** Introduce SchemaContractFamilyNames and enhance schema migration diagnostics ([6727646](https://github.com/Hexalith/Hexalith.FrontComposer/commit/67276462455eab089000944f3e83c98e7def522a))
* **shell:** harden FcPageHeader landmarks and page-header contract ([c6c3c39](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c6c3c3919deac8aa584f669a002bb4e79dcfe595))
* **shell:** implement always-visible navigation hamburger and account menu ([8396b04](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8396b046c4b107b7c3f2fdddf66b487777ff9ed7))
* **story-1.0:** Shell-integration spike — verify the bootstrap & table APIs ([0db0fb0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/0db0fb05ca662f752a538a3b012b617e2bb72fe6))
* **story-1.1:** Bootstrap a minimal, bootable shell ([f40dece](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f40dece9298eb154c1b6df2b605703300b913915))
* **story-1.2:** Confirm and apply the FC-LYT page-layout contract ([68034f1](https://github.com/Hexalith/Hexalith.FrontComposer/commit/68034f1be194eebf629466d1128f0b12f7b31e12))
* **story-1.3:** Establish FC-A11Y accessibility primitives as a ready-gate ([df37313](https://github.com/Hexalith/Hexalith.FrontComposer/commit/df3731344566ae096c671752b92933a2e6cde9ff))
* **story-1.4:** Establish FC-L10N shell-string ownership ([251a0b5](https://github.com/Hexalith/Hexalith.FrontComposer/commit/251a0b5edaaf380dda4c67af3c4e7719d5f40da7))
* **story-1.5:** Produce the FC-DOC component documentation contract ([c88b362](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c88b3623e3bbee1862c9b71bf54ddf3e29c87d18))
* **story-1.6:** Theme, density, and settings persistence ([76fc6da](https://github.com/Hexalith/Hexalith.FrontComposer/commit/76fc6da7e66adb79c789d67bd3cd47460441a9c3))
* **story-10.1:** reconcile story review evidence ([86b6a92](https://github.com/Hexalith/Hexalith.FrontComposer/commit/86b6a92ddea32c67de589da710133f9e1f77f76e))
* **story-10.3:** CLI text-output parity guard ([4ca6bbd](https://github.com/Hexalith/Hexalith.FrontComposer/commit/4ca6bbd214e62b2232f8cef272f78c9104b072e3))
* **story-10.5:** harden testing evidence redaction ([5617203](https://github.com/Hexalith/Hexalith.FrontComposer/commit/5617203f97a6870b1786a1ea1ef778877cee1485))
* **story-2.1:** Render a projection from a [Projection] type ([a0cbab2](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a0cbab2f136e35e4c43d593b44ad32f1b827b1a4))
* **story-2.2:** Registry-driven navigation and home directory ([8036c3c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8036c3c5ea1b44ddc2e8f6ccf8af97da4c74999d))
* **story-2.3:** DataGrid filtering, status, and empty/loading states ([81eebf9](https://github.com/Hexalith/Hexalith.FrontComposer/commit/81eebf9192c65beb662c39427d3945cda98458b4))
* **story-2.4:** Accessible expand-in-row detail ([d417501](https://github.com/Hexalith/Hexalith.FrontComposer/commit/d4175017bd0dc8dc5acf40836861f680cf86d6eb))
* **story-2.4:** add tests for expand-in-row functionality in CounterProjectionView ([695f895](https://github.com/Hexalith/Hexalith.FrontComposer/commit/695f8956c644363728e2530690e6b1215776f1b1))
* **story-2.5:** Column prioritization for wide projections ([ea23187](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ea23187bba3d0f18006ea8db9df26842c19b1597))
* **story-2.6:** Live projection updates with reconnect reconciliation ([ad6c78e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ad6c78e7a23a43a08af2864f6fd452ad8a856360))
* **story-2.7:** Command palette discovery and global search ([3a4eb59](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3a4eb5912fb9c5b315fdb9fe3f9e676165a00607))
* **story-2.8:** Confirm the FC-TBL table API contract ([fd71723](https://github.com/Hexalith/Hexalith.FrontComposer/commit/fd7172324ad12cc84857ff18bbbdf7ab47048491))
* **story-3.1:** Generate a command form from a Command type ([8cfcc80](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8cfcc8070356af049e5bc68ee70f8ba9319e4fef))
* **story-3.2:** Apply the density rule to command forms ([c6ff094](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c6ff094e5f5badff5021d381439810d5d7938b67))
* **story-3.3:** Confirm the FC-CMD pending identity and correlation contract ([cbe4d42](https://github.com/Hexalith/Hexalith.FrontComposer/commit/cbe4d42d8334c46beb806ed53a0a39b0534a0e3d))
* **story-3.4:** Command lifecycle UI ([78aab5a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/78aab5a36fd33b5cb1f302463837705b452bdd7a))
* **story-3.5:** Bind the polling coordinator to the EventStore status endpoint ([537cbd4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/537cbd4cdd8f03eb4cc8ec47268b5186ac961450))
* **story-3.6:** Apply confirming degraded and polling budgets ([ba4101f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ba4101f59de42c4a2f9c885ae491aa68e0d4774d))
* **story-4.1:** Destructive command confirmation ([3efea6d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3efea6d12e5774a572bc8329301949553ed2faae))
* **story-4.2:** Unsaved form abandonment guard ([437d3e9](https://github.com/Hexalith/Hexalith.FrontComposer/commit/437d3e97cf07abc1310f6363781a62b7e52fc008))
* **story-4.3:** One-at-a-time execution policy FC-CNC ([7f5d056](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7f5d056d4b68497a63587f77621e7c04e5e259b9))
* **story-4.4:** Policy-gated command authorization ([db5e045](https://github.com/Hexalith/Hexalith.FrontComposer/commit/db5e045f12217f4805d18164572a964dad6523d7))
* **story-4.5:** Retry and degraded state handling ([1be0a05](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1be0a0585fa185b54dec1dbf49bd11c5cfab7d38))
* **story-5.1:** Expose generated commands as MCP tools ([c221237](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c221237309dbcb3425d33abba91c1993390f029d))
* **story-5.2:** Lifecycle subscription tool ([e01697d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e01697d58ba94e55899d2482523cf1d65343c137))
* **story-5.3:** Projection and skill-corpus resources ([f1c69bd](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f1c69bd6f6ea6c320b137fee12d4c36dc83e2643))
* **story-5.4:** Fail-closed security gates ([f077899](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f0778996fdd78fe307e82f1d21aaf92884e9e6d0))
* **story-5.5:** Schema fingerprint negotiation ([1d6fe6d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/1d6fe6d284d38a0a6fdc988d6d99401c116a193b))
* **story-6.1:** Level-2 ProjectionTemplate overrides ([9c12f4e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9c12f4e264c4546ace7f072bb5b30b0e8af00a2c))
* **story-6.2:** Level-3 field-slot overrides ([02840a0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/02840a0b9223e7e1a7870616d7bf19ecbf5eb95b))
* **story-6.3:** Level-4 full-view overrides ([9f7276b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/9f7276bed4f6d34830b4a4523a50410cdd172ec3))
* **story-6.4:** Override-accessibility safety diagnostics ([a26a7f8](https://github.com/Hexalith/Hexalith.FrontComposer/commit/a26a7f8ce6f6e54d01b8f0936905860390cc666f))
* **story-7.1:** frontcomposer inspect ([3ce0e29](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3ce0e2983a41c2448e8ffcd4ad96e2a3141bcbfb))
* **story-7.2:** frontcomposer migrate ([395d747](https://github.com/Hexalith/Hexalith.FrontComposer/commit/395d747dca48485487ab41b56ae69672238cc50b))
* **story-7.3:** Surface the HFC diagnostic catalog ([3515474](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3515474f50cb2bede78c8a7c51ef517afeba511e))
* **story-7.4:** Opt-in drift detection vs. a baseline ([6791a5a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/6791a5a609f03da1e8e463b2644ae1b246be5b13))
* **story-7.5:** Testing library bUnit host and deterministic fakes ([44645d0](https://github.com/Hexalith/Hexalith.FrontComposer/commit/44645d03e8a54bb49f61b90c57f730ea7537b612))
* **story-8.1:** Neutral header chrome + footer framing ([14d4105](https://github.com/Hexalith/Hexalith.FrontComposer/commit/14d410505dd0d32462e4ca7b9421ee72556cbc58))
* **story-8.2:** Accent-as-thread policy + regression guard ([68a64e6](https://github.com/Hexalith/Hexalith.FrontComposer/commit/68a64e607e1fc5f0424ad5d9ed42c1ab28aaef88))
* **story-8.3:** Brand/logo cell in header-start ([8f90a5f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8f90a5f69558c5be251312237bfaa2a1261d30b1))
* **story-8.4:** Compact default density + grid polish ([7fe2d5a](https://github.com/Hexalith/Hexalith.FrontComposer/commit/7fe2d5a4ade285c4a4dac326f9b7775084c07d88))
* **story-8.5:** Icon+label navigation rail + projection flyout ([bde5476](https://github.com/Hexalith/Hexalith.FrontComposer/commit/bde5476d4b5272f362c3bd6e6742dd3153b7ab4c))
* **story-8.6:** implement reusable FcPageToolbar component and associated tests ([db6b8c1](https://github.com/Hexalith/Hexalith.FrontComposer/commit/db6b8c1a2e6d9352f9cf45a6a16eb3925f44bb3c))
* **story-8.6:** Reusable FcPageToolbar ([8e4bc8c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8e4bc8c10f17c0106dc2cc8b3a38f91461e4ebe9))
* **story-8.7:** Status as colored icon ([f0622e4](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f0622e46995d5f9e83fc491844592b8869cc95be))
* **story-9.1:** Confirm the FC-NIP row-identity producer contract ([e6dc465](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e6dc465fa238f9913bb6fe855da8744692c01cae))
* **story-9.2:** add tests and documentation for FcNewItemIndicator producer and generated-grid consumer ([c23a189](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c23a18909a18d369c9c55d6f2d16146fe54c2d76))
* **tenancy:** introduce tenant context management and validation ([13a24bb](https://github.com/Hexalith/Hexalith.FrontComposer/commit/13a24bbbe7e49bf583e057c5a6d40fdec50f5309))
* **tests:** add comprehensive tests for FrontComposerNavigation and related components ([195906b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/195906b18016f31408032fc1150549eb7b2717e2))
* update accessibility and stakeholder acceptance evidence pack for review status ([3f707c2](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3f707c29344937024758d9e648652980d903bc44))
* update Aspire.AppHost SDK version to 13.4.2 and adjust package version in Directory.Packages.props ([827bcbc](https://github.com/Hexalith/Hexalith.FrontComposer/commit/827bcbc25943a6cc7ac88314e46cfe6405451b35))
* update CI workflow and documentation for provider verification; enhance component accessibility ([e75f163](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e75f163cec2554696d5bd41ab054d287c3908530))
* update DAPR configuration to include Parties with unique ports and enhance state store scopes ([8e4202f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8e4202f61651759ff20f5a01aae2a85c45edd9d2))
* update FcPageToolbarTests to validate FluentMenuItem attributes and label ([fc9239b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/fc9239b30d2c6e2cabd968be4180789a0bec8dc7))
* update FrontComposer UI endpoints to create if not exists and add launch settings ([3c2103b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3c2103bdfa7b15be0644b92171329bf551f9c21f))
* update lastUpdated timestamp and mark story 8.5 as complete ([dccec20](https://github.com/Hexalith/Hexalith.FrontComposer/commit/dccec20851f162f04ae8aef4d794a43908cb5f85))
* update orchestration state for Story 9.2 and document submodule pointer bumps ([914279b](https://github.com/Hexalith/Hexalith.FrontComposer/commit/914279b40b4fcfc42115b12abb9a9666bc5aeb2c))
* update package versions and add DAPR configuration files for EventStore and Tenants ([01224c1](https://github.com/Hexalith/Hexalith.FrontComposer/commit/01224c1415b9da134066bfaa7f8a97cb14abb4cb))
* update package versions for System.Reactive, xUnit, and NSubstitute ([c61066c](https://github.com/Hexalith/Hexalith.FrontComposer/commit/c61066ceea5e073ca4523f7b20f09351547912aa))
* update pending-status reopen governance test and related documentation ([ed46d4d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/ed46d4de6e0ea936864453597eef38f0fa44abde))
* Update project context and enhance testing utilities ([b43ed1e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/b43ed1eca9d8d85e3b653baa5a2eda38000c59bc))
* Update sprint status and development progress ([873346e](https://github.com/Hexalith/Hexalith.FrontComposer/commit/873346e7cbb1cacf13d86e0fbef6d38aa7bd2f6d))
* Update sprint status and project details ([f7f6194](https://github.com/Hexalith/Hexalith.FrontComposer/commit/f7f6194d0201936a1f6b9fda5dda65d105731d62))
* Update sprint status and release evidence handling ([3bd2b2d](https://github.com/Hexalith/Hexalith.FrontComposer/commit/3bd2b2d16caa95df7827e8ba22f6559887835641))
* update sprint status for Story 8-6, moving from in-progress to review with implementation details for reusable FcPageToolbar component ([2e5847f](https://github.com/Hexalith/Hexalith.FrontComposer/commit/2e5847fcd8989281f893fa843dba05e99676a0a9))
* Update status of Story 9.2 to in-progress and add baseline commit reference ([8fff5ee](https://github.com/Hexalith/Hexalith.FrontComposer/commit/8fff5ee5fea051edd2a4a94d5e0454879b87ca80))
* update Story 8.6 documentation and test summary for reusable FcPageToolbar component ([db265a8](https://github.com/Hexalith/Hexalith.FrontComposer/commit/db265a84300eee98246e95a4053d8fef01ec5146))
* Update submodule references and enhance release evidence handling ([aa9ad94](https://github.com/Hexalith/Hexalith.FrontComposer/commit/aa9ad9448860a7faa4301ed2aa1dc99429f19a27))
* Update subproject commits for Hexalith modules ([00b95e5](https://github.com/Hexalith/Hexalith.FrontComposer/commit/00b95e531495cd9445fac8c6bfbf664af5286a6b))
* update subproject references and enhance FrontComposer UI OIDC configuration ([e064154](https://github.com/Hexalith/Hexalith.FrontComposer/commit/e064154ce47f6021345959e52a597b30f2319b22))
* Update validation report for PRD FrontComposer with new findings and recommendations ([60521f9](https://github.com/Hexalith/Hexalith.FrontComposer/commit/60521f918556ff65c7b81651a6c6267eb85b0699)), closes [hi#substance](https://github.com/hi/issues/substance) [hi#severity](https://github.com/hi/issues/severity)
