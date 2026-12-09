# Story 12.2 split-row rationales

Story 12.2 used one explanation for all 142 rows it split from the MCP
certification. The notes below explain what made each concern a separate
decision, change or evidence task. They are a reading of the individual
findings in the [sealed Story 12.2 source][source], not claims that the
certification originally recorded these reasons or that it resolved the
underlying findings.

Use the [split-row handoff inventory][inventory] to translate each original ID
to its current ledger entry. The current ledger, not this companion, controls
ownership, prerequisites, and disposition.

| Original ID | Why the finding belonged in separate work |
| --- | --- |
| `DW-0058` | Including type descriptions changes the producer's baseline material, so it needs a generator and fingerprint compatibility decision rather than more runtime-gate evidence. |
| `DW-0067` | Rename the resolver test around observable behavior, and change its expectation only when the default provider materializes baselines. This is separate from verifying the current no-snapshot path. |
| `DW-0068` | Comparing each adapter bound to its setting strengthens rendering integration evidence. It does not decide schema request admission. |
| `DW-0069` | Make fixture discovery work outside the repository checkout in test packaging. The fixture lookup mechanism does not ship in the runtime. |
| `DW-0070` | Removing the legacy boolean from matrix fixtures depends on the obsolete input's compatibility decision. The snapshot-based result can be checked without retiring the input. |
| `DW-0072` | Explicitly reject fixture records without an ID to strengthen the test catalog's completeness check. This is fixture validation, not production schema handling. |
| `DW-0073` | Add coverage at the invalid and default truncation budgets in the analyzer's boundary tests, independently of the already-exercised smaller-budget examples. |
| `DW-0074` | A uniqueness fixture for a family with one member cannot distinguish duplicates. A meaningful negative case depends on extending the family or building a dedicated fixture. |
| `DW-0075` | Add a negative assertion for the lower-priority version category while exercising an algorithm mismatch. This strengthens the matrix oracle without adding a new precedence rule. |
| `DW-0076` | Replace fragile Markdown table parsing if the catalog cell representation starts permitting separators. The reported representation did not occur in the identifier set then used. |
| `DW-0077` | Strengthen tests around the baseline identifier length and excluded characters. The finding asked for explicit tests of an existing grammar rather than a new grammar. |
| `DW-0078` | Test client and server algorithm rejection independently so either branch can fail the test. The gap was an omitted matrix case. |
| `DW-0079` | Pin the exact additive-compatibility message key alongside its result kind. This is stronger evidence for the existing permitted path, not a new permitted category. |
| `DW-0080` | Remove the unrelated corpus provider from the manifest integrity fixture so a failure can be attributed to the nested manifest check. |
| `DW-0081` | Make test-only manifest scenarios choose fingerprints explicitly. This removes hidden coupling to fixture naming without changing fingerprint selection in production. |
| `DW-0083` | Unicode normalization must agree on both sides of the fingerprint contract. Treat it as a coordinated producer/material change with parity evidence. |
| `DW-0084` | Generator dependency metadata has to be qualified at the analyzer-packaging boundary. Whether consumers inherit the Schema reference is not an MCP negotiation decision. |
| `DW-0085` | The analyzer's historical path sources could not produce malformed UTF-16. Harden display truncation if those sources expand to user input. This concerns path fidelity, not schema category selection. |
| `DW-0086` | Decide what diagnostic detail a one-entry budget guarantees when findings compete with a truncation marker. That is an analyzer output contract separate from admission. |
| `DW-0088` | Correct the deferred note to distinguish the unchanged marker length from the surrogate-boundary change. The discrepancy was in the account of the change, not the marker itself. |
| `DW-0095` | Determine whether duplicate or null manifests signal invalid emitter input before changing aggregation. Silently filtering them could change the integrity contract. |
| `DW-0097` | Review the pre-existing Roslyn test helper independently. Its mere appearance in transform and emitter tests was not a new product dependency. |
| `DW-0099` | A different validation-result shape changes how corpus consumers distinguish parsing and reference failure. That consumer contract has to be settled before reshaping the result. |
| `DW-0102` | Overflow already produced a parse failure. The separate task was to pin that behavior with an explicit boundary fixture. |
| `DW-0103` | Requiring a leading letter and an ID length cap changes which corpus resources are accepted, so it belongs with identifier policy and compatibility tests. |
| `DW-0104` | Define whether the corpus diagnostic source is safe for external logging before exposing it there. The finding did not identify a current tenant-facing diagnostic sink. |
| `DW-0105` | Make the parse-time trimming and ordinal lookup invariant explicit so caller expectations match the frozen set. This is a lookup contract record, not resource discovery work. |
| `DW-0106` | Qualify per-file metadata through the aggregate manifest that derives the resource inventory, instead of duplicating ownership metadata in the certification record. |
| `DW-0107` | A live compiler proof needs a harness with a toolchain and owned execution limits. A string or syntax check alone cannot establish warnings-as-errors build behavior. |
| `DW-0110` | Attribute the emitter and schema-failure changes from the coalesced pull request to their own schema story. Path overlap was not a defect in the projection-read change. |
| `DW-0111` | Verify skill-provider registration against the corpus story's service wiring. Its presence in a shared diff did not make it projection-reader behavior. |
| `DW-0112` | Specify and verify the projection URI grammar independently of exact descriptor lookup. Registry matching and input classification prove different things. |
| `DW-0113` | Qualify the renderer's text classifier and redaction together before broadening what is classified as a link or command. This is an output-safety boundary separate from resource admission. |
| `DW-0114` | Changing which prose a credential redactor suppresses trades readability against disclosure risk. Calibrate that choice in the redactor rather than the release matrix. |
| `DW-0115` | Verify valid Unicode when clipping a custom marker. Ordinary rendered content and the custom-marker edge need separate truncation evidence. |
| `DW-0116` | The reader was registered with a scope. The remaining concern was how consumers resolve it, which calls for hosting guidance or a scope-misconfiguration check. |
| `DW-0117` | Test a document budget of exactly one separately from the already-tested zero and negative failures; it distinguishes a valid tiny output from an invalid argument. |
| `DW-0118` | Preserving a host-supplied dictionary comparer needs an explicit descriptor snapshot contract. The normal ordinal maps were not affected. |
| `DW-0119` | Improve acronym humanization in rendered labels without changing descriptor identity or schema acceptance. |
| `DW-0120` | Decide whether enumerable formatting should even be exposed before turning its item cap into an option. Visible formatting and configurable limits are separate questions. |
| `DW-0121` | The emitter's normal descriptor supplied an empty badge map. Additional null handling calls for evidence about which producers are allowed to supply null. |
| `DW-0122` | Changing zero from a fallback to a configuration error changes host startup and the existing option contract. Qualify that change with option validation rather than output tests alone. |
| `DW-0123` | Preserve branded or acronym casing in empty-state text, or require an explicit label. This is a fallback-copy choice for the renderer. |
| `DW-0124` | Decide how to report a skipped status grouping before adding a diagnostic. The partial document and a new observable report are different contracts. |
| `DW-0125` | Moving lifecycle reservation before acknowledgement requires a durable owner and explicit ordering across dispatch. A per-process tracker cannot prove that guarantee on its own. |
| `DW-0126` | The failure after a successful dispatch is the same allocation-order problem seen from the error path. Verify it with the reservation change rather than patching only the symptom. |
| `DW-0127` | Hoisting the per-invocation ULID lookup is a DI and performance improvement. The lookup already supplies the required identity source. |
| `DW-0128` | Changing which registration provides the ULID factory affects cross-package hosts. Settle that composition boundary before moving the factory. |
| `DW-0129` | Decide how to report message collisions if the lifecycle registration contract can receive conflicting IDs. The historical design relied on generated IDs. |
| `DW-0130` | Timeouts and other cancellation causes imply different retry behavior. The result taxonomy must be agreed before changing their classification. |
| `DW-0131` | Retention and per-handle visibility already bounded parts of the lookup surface. Rate limiting and negative-lookup behavior need an independent policy and performance evidence. |
| `DW-0132` | Configured timeout and capacity coverage did not establish cancellation, disconnect, or restart recovery. Those outcomes depend on dispatch and recovery coordination. |
| `DW-0133` | Pin history ordering and truncation when a synthetic terminal state fills the last slot. It is an additional lifecycle state oracle, not a new recovery path. |
| `DW-0134` | An infinite timeout sentinel changes public options and needs agreement on parsing, defaults, and compatibility. The existing finite range remains usable. |
| `DW-0135` | Decide which layer owns the lower-bound guard before removing defensive clamping or asserting lock ownership. No failure under the validated option was identified. |
| `DW-0136` | Skipping old terminal entries is an internal cost issue. Change the data structure only after demonstrating a benefit while retaining eviction order and the capacity bound. |
| `DW-0137` | Add positive evidence of safe lifecycle telemetry only after choosing its fields and sinks. The absence of emitted records could not prove the positive telemetry requirement. |
| `DW-0138` | Sharing the Shell's pending-command resolver would change the MCP lifecycle dependency and ownership. Current idempotency behavior and cross-package convergence can be verified separately. |
| `DW-0139` | Establish the expected response-size parity before altering variable lifecycle snapshots. This needs dedicated privacy or benchmark evidence, not just outcome assertions. |
| `DW-0140` | Clarify whether the truncation flag means history was ever lost, rather than how full the current buffer is. Changing that meaning affects snapshot consumers. |
| `DW-0141` | Preserve enough rejection detail for operators only after defining how to redact it. A new diagnostic must not turn a controlled failure into disclosure. |
| `DW-0142` | Establish whether lifecycle callbacks can re-enter while a transition is being processed before changing per-entry locking. The reported behavior depended on that callback contract. |
| `DW-0143` | Review EventStore and Tenants revisions in a separate dependency change so the reviewed story is not credited with unrelated gitlinks. |
| `DW-0144` | Reserve and document a filterable authorization diagnostic in the registry rather than inventing an ID inside Shell logging or the MCP release record. |
| `DW-0145` | Diagnose lookalike policy attributes at the generator symbol-binding boundary. That decision is separate from runtime evaluation of a successfully bound policy. |
| `DW-0146` | Align policy normalization across parser, catalog and provider before broadening equality. A parser-only normalization change could disagree with the host's policy contract. |
| `DW-0147` | Qualify prerender-to-interactive presentation timing independently. Submit-time authorization remains a separate check even when a button is temporarily stale. |
| `DW-0148` | Joining presentation and submit records would require an interaction-scoped identifier across both phases. Changing the telemetry key alone would not create that link. |
| `DW-0149` | Any reuse across executable checks needs a separate freshness and invalidation design. The existing rule requires a fresh decision before execution. |
| `DW-0150` | Test the formatting boundary if labels become runtime-derived. The reported formatting risk was keyed to a source of input not used by the compiled labels then. |
| `DW-0151` | Define safe rendering and logging of bidirectional label text as a label-handling decision, separate from whether the underlying command is authorized. |
| `DW-0152` | Review cancellation-source cleanup for denied rapid submits in the generated form lifetime. It is a bounded component resource concern, not a missing submit gate. |
| `DW-0153` | Revalidating late registration needs a rule on when new manifests may become active and how strict mode reports them. The startup validator covered its boot-time inventory. |
| `DW-0154` | Decide whether policy options may mutate after startup and whether validation observes a snapshot. Mutability and host policy enforcement are distinct concerns. |
| `DW-0155` | Qualify warning text with localized labels and grammatical forms. Neither the command's authorization outcome nor the resource key alone verifies natural copy. |
| `DW-0156` | Tightening the projection subscription constructor requires auditing directly constructed adopters and fixtures. A test-only construction path does not by itself establish the production DI behavior. |
| `DW-0157` | Route command, query and subscription through one tenant accessor only after verifying identical scope validation and lifetime semantics across all callers. |
| `DW-0158` | Add tenant propagation snapshots across the generated fixture families. The generated caller boundary must prove propagation independently of downstream Shell isolation tests. |
| `DW-0159` | Re-check the snapshot after async subscription lock acquisition if needed, without weakening the existing side-effect checks. The concurrency concern is distinct from initial tenant resolution. |
| `DW-0160` | Add observers for the named serializer, fallback, polling, reconciliation and group mutation effects. A zero HTTP send counter does not alone verify those other effects. |
| `DW-0161` | Pin the runtime diagnostic ID for each tenant validation outcome. Resolver behavior and observable log identifiers need separate assertions. |
| `DW-0162` | Extend redaction evidence to credentials, cache keys and payload-related fields, not just tenant and user sentinels. This is an evidence expansion at the telemetry boundary. |
| `DW-0163` | Protect the command service itself with an authorization decorator and registration checks. The backend enforcement seam is independent of every generated command's presentation. |
| `DW-0164` | Wire authorization into generated control rendering and regenerate affected fixtures. That work changes emitted UI and should not substitute for the submit-time evaluation. |
| `DW-0165` | Qualify policy filtering in home capability discovery as its own surface. The command palette's visibility result does not prove that the Home effect uses the same boundary. |
| `DW-0166` | Unify CTA and form presentation via authorized, denied and pending fragments, then verify both surfaces. A shared UI abstraction is separate from runtime command admission. |
| `DW-0167` | Exercise actual generated triggers with a dispatch observer. The tests depended on emitted authorization wiring and could not be established by evaluator unit tests alone. |
| `DW-0168` | Verify authorization freshness under the distinct state changes between render and submit. They require the generated integration path, not another static matrix row. |
| `DW-0169` | Measure per-query palette authorization latency before caching or batching. An optimization must preserve the separate fresh check for execution. |
| `DW-0170` | Refresh generated presentation when the tenant changes without an authentication event, while preserving the existing fresh tenant check at submit. |
| `DW-0171` | Test navigation restoration as a separate presentation refresh point. Initialization coverage cannot establish behavior when component parameters are applied again. |
| `DW-0172` | Prove that an anonymous user cannot reach command dispatch through a generated protected form. A denied evaluator result is not the same as observing zero backend calls. |
| `DW-0173` | Verify manifest policy metadata as a published enumeration contract. Whether an agent surface later consumes it is an integration decision of its own. |
| `DW-0174` | Add separate protected and unprotected emitter snapshots once the authorization wiring is in place. Incidental snapshot changes did not prove the intended comparison. |
| `DW-0175` | Confirm a mounted generated warning is announced by assistive technology or exposes the required semantics. The Fluent control default was not a test of the composed result. |
| `DW-0176` | Establish a reachable HFC1057 case across partial declarations without confusing Roslyn's duplicate-attribute error for the generator diagnostic. |
| `DW-0177` | Document that Shell's policy attribute does not inherit like ASP.NET authorization attributes. That adopter assumption can be corrected without changing runtime behavior. |
| `DW-0178` | A build-time policy check requires host catalog metadata to make the answer knowable. Startup validation was a different, available source of evidence. |
| `DW-0179` | Confirm the lifetime of the palette and its resolved evaluator before changing activation. The issue is preventing scoped state capture, not changing which policies apply. |
| `DW-0180` | Successful authorization audits need a specific configuration and privacy policy. Logging denied operations did not authorize broad logging of successful ones. |
| `DW-0181` | Define maximum identifier length at the shared identity boundary before capping individual operations. Adopter-provided values need an explicit acceptance contract. |
| `DW-0182` | Resolve permitted identifier characters and migration implications at the identity contract. A local change would otherwise risk disagreeing with other readers of persisted or transported IDs. |
| `DW-0183` | Inventory callers of the legacy identity helper before removing it in favor of a validated snapshot. The current checked path could be certified without establishing whether the older path was still consumed. |
| `DW-0184` | Choose correlation format and trace interoperability through observability policy. Changing a diagnostic identifier's entropy does not alter tenant validation. |
| `DW-0185` | Decide how to represent failures that occur before dispatch starts in tracing. A logged tenant mismatch and a dispatch span are distinct observations. |
| `DW-0186` | Measure operator-visible volume during scope loss before rate limiting. Limiting repeated notices must still leave enough information to diagnose a broken subscription. |
| `DW-0187` | Verify that invalid context yields an empty tool inventory at the enumeration adapter. Testing the lower-level result alone cannot prove which tools are exposed. |
| `DW-0188` | Specify the placement and language of a tenant-context failure separately from the exception used to stop the operation. It is a recovery affordance decision for the Shell. |
| `DW-0189` | Consolidate duplicate idempotent registrations only while preserving service lifetimes and override behavior at both entry points. |
| `DW-0190` | Changing when a query revalidates scope affects the network side-effect boundary. Establish that the existing before-and-after checks are insufficient before changing the ordering. |
| `DW-0191` | Decide whether an already-in-flight notification may finish during unsubscribe, or whether unsubscribe promises stronger synchronization. Callers need an explicit delivery contract. |
| `DW-0192` | Evict a rejected cached validator instead of just excluding it from requests if cache hygiene warrants it. This concerns retained quota, not a cache hit on an invalid validator. |
| `DW-0193` | Remove duplicate segment validation with the legacy identity-helper cleanup so the remaining snapshot contract still owns the checks. |
| `DW-0194` | Define how adopter accessor failures are classified before translating exceptions. A throwing provider and a provider reporting missing context are distinct cases. |
| `DW-0195` | Live option updates need a policy for active connections and credential refresh. Reading startup options once was within the implemented subscription contract. |
| `DW-0196` | Optimize duplicate token acquisition only after deciding whether preflight and connection start may safely share a token. They serve separate phases. |
| `DW-0197` | Qualify automatic reconnect using its token callback before adding a separate preflight. It runs under a different lifecycle from first subscription. |
| `DW-0198` | Publish an authentication options reference for the validator links. A missing help destination is a documentation issue independent of option validation. |
| `DW-0199` | Attach lesson markers to the appropriate tests for traceability. The absence of a marker does not itself describe a runtime or coverage failure. |
| `DW-0200` | Supporting a scoped token broker requires an approved identity source when a reconnect runs outside a circuit. Changing DI lifetime alone is not that contract. |
| `DW-0201` | A custom broker's state handling depends on its provider integration. Do not change the default challenge behavior without that concrete host and its verification. |
| `DW-0202` | Resolve accessor visibility and DI exposure in an API review. Internal/public symmetry is not a provider behavior change by itself. |
| `DW-0203` | A WASM-friendly user-context adapter needs a nonblocking, host-appropriate implementation. The server wiring did not provide or certify a browser-hosted equivalent. |
| `DW-0253` | Simplify the palette's exception filters independently while retaining its normal recovery behavior. The extra fatal-exception clause was a code clarity issue. |
| `DW-0254` | Make any lock change against actual navigation attach/detach readers. An idempotent detach does not prove the assignment race can be ignored. |
| `DW-0255` | Verify the badge DTO's equality and validation behavior when changing positional record syntax. The original concern was about shared event values, not MCP response shape. |
| `DW-0341` | Qualify a stable package against its prerelease UI dependency at pack time. Runtime tests cannot establish the package metadata that triggers the pack restriction. |
| `DW-0342` | Prove checkout reproducibility at exact root-declared revisions. Nested shallow-checkout risk belongs to dependency initialization rather than product behavior. |
| `DW-0343` | Define how publication waits for CI evidence before permitting a release. The independence of the workflow triggers was a governance decision. |
| `DW-0344` | Verify publisher authentication for the actual semantic-release Git operation in its owning workflow. Source branch credentials and deployment authentication must not be inferred from product tests. |
| `DW-0576` | Plugin loading in a separate assembly load context has a discovery and lifetime contract. Extending existing assembly scanning without that decision would be a new host capability. |
| `DW-0577` | Add alternate awaitable support only when the query contract supplies that shape. The existing task return type was compatible with the path being certified. |
| `DW-0578` | Qualify the rich projection rendering roles with their own formatting and bounds evidence instead of making them prerequisites for basic projection reading. |
| `DW-0579` | Version negotiation and fingerprints change independently of the manifest's constant schema version. They need a tested compatibility contract. |
| `DW-0580` | A separate subscription operation changes the lifecycle API and recovery model. It was explicitly outside the acknowledged-command operation's scope. |
| `DW-0581` | Verify tenant-filtered discovery and near-match suggestions at the tool admission boundary. They are distinct from invoking an already known tool. |
| `DW-0582` | Choose secret sourcing and rotation with security owners while keeping existing configuration ownership explicit. Passing invocation checks does not prove operational credential management. |
| `DW-0583` | Verify corpus assets and generated agent resources when packaging and registering them. Existing command and projection discovery was not evidence for the separate resource inventory. |
| `DW-0584` | Review host DI probing in the full composition graph before removing it. Existing registrations and override semantics could change even if the request path stays the same. |
| `DW-0585` | Decide whether suggestions should expose an unsupported-name category before changing normalization or denial shapes. The existing matching policy deliberately discarded those forms. |
| `DW-0586` | Pin whether a missing tool description survives the SDK serialization round trip. A mapper-level null value is not proof of the wire representation. |
| `DW-0587` | Detect collisions where tools are registered, rather than relying on whichever suggestion wins. That requires an explicit uniqueness rule for normalized tool identities. |

[source]: https://github.com/Hexalith/Hexalith.FrontComposer/blob/bf9636639c1acb5ca60b485e06ac2e17e0b2f85f/_bmad-output/implementation-artifacts/deferred-work.md
[inventory]: story-12-2-split-row-handoff.md#inventory-on-december-3-2026
