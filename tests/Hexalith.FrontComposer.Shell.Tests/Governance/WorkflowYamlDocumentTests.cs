using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Verifies structural YAML parsing and GitHub Actions workflow queries in
/// <see cref="WorkflowYamlParser"/> and <see cref="WorkflowYamlDocument"/>, including resistance
/// to legal YAML reformatting and fail-closed rejection of security regressions (DW-1549).
/// </summary>
[Trait("Category", "Governance")]
public sealed class WorkflowYamlDocumentTests
{
    /// <summary>
    /// Verifies that every repository workflow under <c>.github/workflows/*.yml</c> parses cleanly
    /// as a structural mapping with declared triggers and jobs.
    /// </summary>
    [Fact]
    public void RepositoryWorkflowsParseCleanlyAsStructuralMappings()
    {
        string workflowsDirectory = Path.Combine(CiGovernanceTests.RepositoryRoot(), ".github", "workflows");
        string[] workflowFiles = [.. Directory
            .EnumerateFiles(workflowsDirectory, "*.yml", SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal)];

        workflowFiles.ShouldNotBeEmpty();

        foreach (string workflowFile in workflowFiles)
        {
            string raw = File.ReadAllText(workflowFile);
            WorkflowYamlDocument document = WorkflowYamlDocument.Parse(raw);

            document.GetTriggerNames().ShouldNotBeEmpty(
                $"workflow '{Path.GetFileName(workflowFile)}' must declare at least one trigger under 'on'.");
            document.GetAllJobs().ShouldNotBeEmpty(
                $"workflow '{Path.GetFileName(workflowFile)}' must declare at least one job under 'jobs'.");
        }
    }

    /// <summary>
    /// Verifies that flow-style <c>on:</c> mappings (single-line, multiline, nested, and with
    /// inline comments) are parsed structurally identically to block-style mappings.
    /// </summary>
    [Fact]
    public void FlowStyleOnMappingsAreParsedStructurally()
    {
        const string dispatchOnly = """
            name: Release
            on: { workflow_dispatch: {} }
            jobs:
              release:
                runs-on: ubuntu-latest
            """;

        WorkflowYamlDocument dispatchDoc = WorkflowYamlDocument.Parse(dispatchOnly);
        dispatchDoc.GetTriggerNames().ShouldBe(["workflow_dispatch"]);
        dispatchDoc.HasTrigger("workflow_dispatch").ShouldBeTrue();
        dispatchDoc.HasTrigger("push").ShouldBeFalse();
        dispatchDoc.HasTrigger("workflow_run").ShouldBeFalse();

        const string pushAndPr = """
            name: CI
            on: {
              # inline comment with } and ] inside flow mapping
              push: { branches: [main] },
              pull_request: { branches: [main, 'release/*'] },
            }
            jobs:
              ci:
                runs-on: ubuntu-latest
            """;

        WorkflowYamlDocument ciDoc = WorkflowYamlDocument.Parse(pushAndPr);
        ciDoc.HasTrigger("push").ShouldBeTrue();
        ciDoc.HasTrigger("pull_request").ShouldBeTrue();
        ciDoc.TriggerCoversBranch("push", "main").ShouldBeTrue();
        ciDoc.TriggerCoversBranch("pull_request", "main").ShouldBeTrue();
        ciDoc.TriggerCoversBranch("push", "dev").ShouldBeFalse();
        ciDoc.HasOnMappingKey("paths").ShouldBeFalse();
        ciDoc.HasOnMappingKey("paths-ignore").ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that flow-style sequence, block-style sequence (both indented and same-indent),
    /// and scalar <c>on:</c> declarations are parsed structurally.
    /// </summary>
    [Fact]
    public void SequenceAndScalarOnDeclarationsAreParsedStructurally()
    {
        const string flowSequence = """
            name: Commitlint
            on: [push, pull_request]
            jobs:
              commitlint:
                runs-on: ubuntu-latest
            """;

        WorkflowYamlDocument flowDoc = WorkflowYamlDocument.Parse(flowSequence);
        flowDoc.GetTriggerNames().ShouldBe(["push", "pull_request"]);
        flowDoc.HasTrigger("push").ShouldBeTrue();
        flowDoc.HasTrigger("pull_request").ShouldBeTrue();
        flowDoc.TriggerCoversBranch("push", "main").ShouldBeTrue();
        flowDoc.TriggerCoversBranch("pull_request", "main").ShouldBeTrue();
        flowDoc.HasTrigger("workflow_dispatch").ShouldBeFalse();

        const string sameIndentBlockSequence = """
            name: Commitlint
            on:
            - pull_request
            - push
            jobs:
              commitlint:
                runs-on: ubuntu-latest
            """;

        WorkflowYamlDocument blockSeqDoc = WorkflowYamlDocument.Parse(sameIndentBlockSequence);
        blockSeqDoc.GetTriggerNames().ShouldBe(["pull_request", "push"]);
        blockSeqDoc.HasTrigger("push").ShouldBeTrue();
        blockSeqDoc.HasTrigger("pull_request").ShouldBeTrue();

        const string scalarTrigger = """
            name: Release
            on: workflow_dispatch
            jobs:
              release:
                runs-on: ubuntu-latest
            """;

        WorkflowYamlDocument scalarDoc = WorkflowYamlDocument.Parse(scalarTrigger);
        scalarDoc.GetTriggerNames().ShouldBe(["workflow_dispatch"]);
        scalarDoc.HasTrigger("workflow_dispatch").ShouldBeTrue();
        scalarDoc.HasTrigger("push").ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that reordered top-level keys (such as <c>concurrency:</c> or <c>jobs:</c> before
    /// <c>on:</c>, or <c>on:</c> on line 1) do not affect structural trigger or job lookups.
    /// </summary>
    [Fact]
    public void ReorderedTopLevelKeysAndFirstLineOnAreParsedStructurally()
    {
        const string concurrencyAndJobsBeforeOn = """
            concurrency:
              group: quality-${{ github.ref }}
              cancel-in-progress: true
            jobs:
              accessibility-visual:
                runs-on: ubuntu-latest
              build-and-test:
                runs-on: ubuntu-latest
                steps:
                  - name: 'Gate 2b: Story artifact validator tests'
                    run: python3 -m unittest eng.tests.test_validate_story_artifacts
            name: Quality
            on:
              pull_request:
                branches: [main]
              push:
                branches: [main]
            """;

        WorkflowYamlDocument reorderedDoc = WorkflowYamlDocument.Parse(concurrencyAndJobsBeforeOn);
        reorderedDoc.HasTrigger("pull_request").ShouldBeTrue();
        reorderedDoc.HasTrigger("push").ShouldBeTrue();
        reorderedDoc.TriggerCoversBranch("pull_request", "main").ShouldBeTrue();
        reorderedDoc.TriggerCoversBranch("push", "main").ShouldBeTrue();
        reorderedDoc.TryGetJob("build-and-test", out WorkflowYamlNode buildJob).ShouldBeTrue();
        buildJob.TryGetProperty("if", out _).ShouldBeFalse();
        WorkflowYamlDocument.MayContinueOnError(buildJob).ShouldBeFalse();
        IReadOnlyList<WorkflowYamlNode> steps = reorderedDoc.FindNamedSteps(
            "build-and-test",
            "Gate 2b: Story artifact validator tests");
        steps.Count.ShouldBe(1);
        steps[0].TryGetScalar("run", out string? run).ShouldBeTrue();
        run.ShouldBe("python3 -m unittest eng.tests.test_validate_story_artifacts");

        const string onAtLineOne = """
            on: { pull_request: { branches: [main] }, push: { branches: [main] } }
            jobs:
              build-and-test:
                runs-on: ubuntu-latest
            """;

        WorkflowYamlDocument lineOneDoc = WorkflowYamlDocument.Parse(onAtLineOne);
        lineOneDoc.HasTrigger("pull_request").ShouldBeTrue();
        lineOneDoc.HasTrigger("push").ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that single- and double-quoted keys, comments, quoted <c>#</c> characters, and
    /// block-scalar script bodies containing YAML-like lines do not distort parsed structure.
    /// </summary>
    [Fact]
    public void QuotedKeysCommentsAndBlockScalarsPreserveExactStructure()
    {
        const string yaml = """
            ---
            name: "Flaky # Test Governance"
            # push:
            #   branches: [main]
            'on':
              # workflow_run:
              "workflow_dispatch": # manual trigger only
                inputs:
                  'evidence':
                    description: 'Path # not a comment'
                    default: "a#b\"c"
            concurrency: { group: ${{ format('gov-{0}', github.run_id) }}, cancel-in-progress: false }
            jobs:
              'propose-quarantine':
                runs-on: ubuntu-latest
                strategy:
                  # reordered matrix before fail-fast with block sequence
                  matrix:
                    "engine":
                      - 'chromium' # browser 1
                      - "firefox"  # browser 2
                      - webkit
                  'fail-fast': false
                steps:
                  - name: 'Script with YAML-like heredoc'
                    run: |
                      # paths: ['docs/**']
                      cat <<'EOF'
                      on:
                        push:
                          paths-ignore: ['**']
                      strategy:
                        matrix:
                          include: []
                      EOF
            ...
            """;

        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(yaml);
        doc.HasTrigger("workflow_dispatch").ShouldBeTrue();
        doc.HasTrigger("push").ShouldBeFalse();
        doc.HasTrigger("workflow_run").ShouldBeFalse();
        doc.HasOnMappingKey("paths").ShouldBeFalse();
        doc.HasOnMappingKey("paths-ignore").ShouldBeFalse();

        doc.TryGetTriggerConfig("workflow_dispatch", out WorkflowYamlNode dispatchConfig).ShouldBeTrue();
        WorkflowYamlNode evidence = dispatchConfig.GetRequiredProperty("inputs").GetRequiredProperty("evidence");
        evidence.TryGetScalar("description", out string? description).ShouldBeTrue();
        description.ShouldBe("Path # not a comment");
        evidence.TryGetScalar("default", out string? defaultValue).ShouldBeTrue();
        defaultValue.ShouldBe("a#b\"c");

        doc.Root.GetRequiredProperty("concurrency").TryGetScalar("group", out string? group).ShouldBeTrue();
        group.ShouldBe("${{ format('gov-{0}', github.run_id) }}");

        doc.TryGetJobStrategy("propose-quarantine", out WorkflowYamlNode strategy).ShouldBeTrue();
        strategy.MappingEntries.Keys.Order(StringComparer.Ordinal).ShouldBe(["fail-fast", "matrix"]);
        WorkflowYamlNode failFast = strategy.GetRequiredProperty("fail-fast");
        failFast.IsPlainScalar.ShouldBeTrue();
        failFast.ScalarValue.ShouldBe("false");
        WorkflowYamlNode matrix = strategy.GetRequiredProperty("matrix");
        matrix.MappingEntries.Keys.Order(StringComparer.Ordinal).ShouldBe(["engine"]);
        matrix.GetRequiredProperty("engine").GetSequenceScalars().ShouldBe(["chromium", "firefox", "webkit"]);

        IReadOnlyList<WorkflowYamlNode> steps = doc.FindNamedSteps("propose-quarantine", "Script with YAML-like heredoc");
        steps.Count.ShouldBe(1);
        string runBody = steps[0].GetRequiredScalar("run");
        runBody.ShouldContain("# paths: ['docs/**']");
        runBody.ShouldContain("paths-ignore: ['**']");
    }

    /// <summary>
    /// Verifies that CRLF line endings and UTF-8 BOM inputs parse identically to LF inputs, and
    /// that folded/stripped block scalars (<c>&gt;-</c>, <c>|-</c>, <c>|+</c>) decode accurately.
    /// </summary>
    [Fact]
    public void CrlfBomAndBlockScalarStylesDecodeAccurately()
    {
        string yaml = "\uFEFF"
            + "name: Release\r\n"
            + "on: { workflow_dispatch: {} }\r\n"
            + "jobs:\r\n"
            + "  release:\r\n"
            + "    if: >-\r\n"
            + "      needs.verify.result == 'success' &&\r\n"
            + "      needs.prepare.outputs.publishable == 'true'\r\n"
            + "    permissions: { actions: read, contents: write, id-token: write }\r\n"
            + "    steps:\r\n"
            + "      - name: Run\r\n"
            + "        run: |-\r\n"
            + "          echo one\r\n"
            + "          echo two\r\n";

        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(yaml);
        doc.HasTrigger("workflow_dispatch").ShouldBeTrue();

        WorkflowYamlNode releaseJob = doc.GetRequiredJob("release");
        releaseJob.TryGetScalar("if", out string? condition).ShouldBeTrue();
        condition.ShouldBe("needs.verify.result == 'success' && needs.prepare.outputs.publishable == 'true'");

        doc.TryGetJobPermissions("release", out WorkflowYamlNode permissions).ShouldBeTrue();
        permissions.TryGetScalar("actions", out string? actionsPerm).ShouldBeTrue();
        actionsPerm.ShouldBe("read");
        permissions.TryGetScalar("contents", out string? contentsPerm).ShouldBeTrue();
        contentsPerm.ShouldBe("write");
        permissions.TryGetScalar("id-token", out string? idTokenPerm).ShouldBeTrue();
        idTokenPerm.ShouldBe("write");

        WorkflowYamlNode runStep = doc.FindNamedSteps("release", "Run").Single();
        runStep.TryGetScalar("run", out string? script).ShouldBeTrue();
        script.ShouldBe("echo one\necho two");
    }

    /// <summary>
    /// Verifies negative fail-closed cases: disallowed triggers in flow sequences/mappings,
    /// missing required triggers, disallowed branch exclusions, path filters inside flow mappings,
    /// missing matrix engines, unexpected matrix overrides, and non-canonical
    /// <c>continue-on-error</c> values.
    /// </summary>
    [Fact]
    public void NegativeSecurityRegressionsFailClosedAcrossYamlStyles()
    {
        // Disallowed trigger in flow sequence (old string check for "push:" missed this!).
        WorkflowYamlDocument flowSeqDisallowed = WorkflowYamlDocument.Parse("""
            name: Release
            on: [workflow_dispatch, push]
            jobs:
              release:
                runs-on: ubuntu-latest
            """);
        flowSeqDisallowed.HasTrigger("push").ShouldBeTrue();

        // Disallowed trigger in flow mapping.
        WorkflowYamlDocument flowMapDisallowed = WorkflowYamlDocument.Parse("""
            name: Release
            on: { workflow_dispatch: {}, workflow_run: { workflows: [CI] } }
            jobs:
              release:
                runs-on: ubuntu-latest
            """);
        flowMapDisallowed.HasTrigger("workflow_run").ShouldBeTrue();

        // Disallowed path filter inside flow mapping (old line-anchored `^\s*paths\s*:` missed this!).
        WorkflowYamlDocument flowPaths = WorkflowYamlDocument.Parse("""
            name: CI
            on: { push: { branches: [main], paths: ['src/**'] }, pull_request: { 'paths-ignore': ['docs/**'] } }
            jobs:
              ci:
                runs-on: ubuntu-latest
            """);
        flowPaths.HasOnMappingKey("paths").ShouldBeTrue();
        flowPaths.HasOnMappingKey("paths-ignore").ShouldBeTrue();

        // Branch filter that drops main, ignores main, or negates main fails closed.
        WorkflowYamlDocument wrongBranch = WorkflowYamlDocument.Parse("""
            name: Commitlint
            on:
              push:
                branches: [develop]
              pull_request:
                branches-ignore: [main]
              workflow_call:
                branches: [main, '!main']
            jobs:
              commitlint:
                runs-on: ubuntu-latest
            """);
        wrongBranch.TriggerCoversBranch("push", "main").ShouldBeFalse();
        wrongBranch.TriggerCoversBranch("pull_request", "main").ShouldBeFalse();
        wrongBranch.TriggerCoversBranch("workflow_call", "main").ShouldBeFalse();

        // Missing browser engine and unexpected matrix include override fail structural matrix checks.
        WorkflowYamlDocument weakenedMatrix = WorkflowYamlDocument.Parse("""
            name: Quality
            on: [push, pull_request]
            jobs:
              browser-regressions-linux:
                runs-on: ubuntu-latest
                strategy:
                  fail-fast: false
                  matrix:
                    engine: [chromium, firefox]
                    include:
                      - engine: webkit
            """);
        weakenedMatrix.TryGetJobStrategy("browser-regressions-linux", out WorkflowYamlNode strategy).ShouldBeTrue();
        WorkflowYamlNode matrix = strategy.GetRequiredProperty("matrix");
        matrix.MappingEntries.Keys.ShouldContain("include");
        matrix.GetRequiredProperty("engine").GetSequenceScalars().ShouldNotContain("webkit");

        // Quoted or block-scalar false for continue-on-error fails closed just like WorkflowContinueOnErrorMatcher.
        WorkflowYamlDocument continueOnErrorDoc = WorkflowYamlDocument.Parse("""
            name: Quality
            on: [push]
            jobs:
              plain-false:
                continue-on-error: false
              quoted-false:
                continue-on-error: 'false'
              block-false:
                continue-on-error: |-
                  false
              expr-directive:
                continue-on-error: ${{ inputs.allow }}
            """);
        WorkflowYamlDocument.MayContinueOnError(continueOnErrorDoc.GetRequiredJob("plain-false")).ShouldBeFalse();
        WorkflowYamlDocument.MayContinueOnError(continueOnErrorDoc.GetRequiredJob("quoted-false")).ShouldBeTrue();
        WorkflowYamlDocument.MayContinueOnError(continueOnErrorDoc.GetRequiredJob("block-false")).ShouldBeTrue();
        WorkflowYamlDocument.MayContinueOnError(continueOnErrorDoc.GetRequiredJob("expr-directive")).ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that flow-style job strategies, nested flow job definitions, and apostrophes inside
    /// plain flow scalars parse accurately.
    /// </summary>
    [Fact]
    public void FlowStyleStrategyAndNestedFlowJobsParseStructurally()
    {
        const string yaml = """
            name: Quality
            on: { push: { branches: [main] }, pull_request: { branches: [main] } }
            jobs:
              browser-regressions-linux: {
                runs-on: ubuntu-latest,
                timeout-minutes: 45,
                env: { NOTE: don't skip browsers },
                strategy: { matrix: { engine: [chromium, firefox, webkit] }, fail-fast: false },
                steps: [
                  { name: 'Run all specs for selected browser engine', run: 'npx playwright test --project=${{ matrix.engine }} --workers 2' }
                ]
              }
            """;

        WorkflowYamlDocument doc = WorkflowYamlDocument.Parse(yaml);
        doc.TryGetJobStrategy("browser-regressions-linux", out WorkflowYamlNode strategy).ShouldBeTrue();
        strategy.MappingEntries.Keys.Order(StringComparer.Ordinal).ShouldBe(["fail-fast", "matrix"]);
        strategy.GetRequiredScalar("fail-fast").ShouldBe("false");
        strategy.GetRequiredProperty("matrix").GetRequiredProperty("engine").GetSequenceScalars()
            .ShouldBe(["chromium", "firefox", "webkit"]);

        WorkflowYamlNode job = doc.GetRequiredJob("browser-regressions-linux");
        job.GetRequiredProperty("env").GetRequiredScalar("NOTE").ShouldBe("don't skip browsers");
        doc.FindNamedSteps("browser-regressions-linux", "Run all specs for selected browser engine")
            .Single()
            .GetRequiredScalar("run")
            .ShouldBe("npx playwright test --project=${{ matrix.engine }} --workers 2");
    }

    /// <summary>
    /// Verifies that malformed YAML inputs and duplicate mapping keys fail closed with
    /// <see cref="FormatException"/>.
    /// </summary>
    /// <param name="malformedYaml">The invalid YAML text under test.</param>
    [Theory]
    [InlineData("on: [push\njobs:\n  ci:\n    runs-on: ubuntu-latest")]
    [InlineData("on: { push: {} ]\njobs:\n  ci:\n    runs-on: ubuntu-latest")]
    [InlineData("name: 'unterminated\non: [push]")]
    [InlineData("name: 'quoted'#notcomment\non: [push]")]
    [InlineData("on: { push: {} }#notcomment")]
    [InlineData("on:\n  push:\n'on':\n  workflow_dispatch:")]
    [InlineData("on: { push: {}, push: {} }")]
    [InlineData("on:\n\tpush:")]
    public void MalformedYamlAndDuplicateKeysFailClosed(string malformedYaml)
    {
        Should.Throw<FormatException>(() => WorkflowYamlDocument.Parse(malformedYaml));
    }
}
