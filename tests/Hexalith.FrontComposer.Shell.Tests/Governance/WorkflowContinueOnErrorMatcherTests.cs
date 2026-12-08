using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Verifies YAML normalization and fail-closed classification in
/// <see cref="WorkflowContinueOnErrorMatcher"/>.
/// </summary>
[Trait("Category", "Governance")]
public sealed class WorkflowContinueOnErrorMatcherTests
{
    /// <summary>
    /// Verifies that canonical and alternate YAML truthy boolean spellings are detected by both
    /// blocking and advisory checks.
    /// </summary>
    /// <param name="directiveLine">The YAML directive line under test.</param>
    [Theory]
    [InlineData("        continue-on-error: true")]
    [InlineData("        continue-on-error: True")]
    [InlineData("        continue-on-error: TRUE")]
    [InlineData("        continue-on-error: yes")]
    [InlineData("        continue-on-error: Yes")]
    [InlineData("        continue-on-error: YES")]
    [InlineData("        continue-on-error: y")]
    [InlineData("        continue-on-error: Y")]
    [InlineData("        continue-on-error: on")]
    [InlineData("        continue-on-error: On")]
    [InlineData("        continue-on-error: ON")]
    [InlineData("        continue-on-error:true")]
    [InlineData("        continue-on-error:True")]
    [InlineData("        continue-on-error:yes")]
    [InlineData("        continue-on-error:on")]
    [InlineData("        continue-on-error : true")]
    [InlineData("        continue-on-error: 'true'")]
    [InlineData("        continue-on-error: \"true\"")]
    [InlineData("        continue-on-error: 'True'")]
    [InlineData("        continue-on-error: \"YES\"")]
    [InlineData("        continue-on-error: 'on'")]
    [InlineData("        continue-on-error: \"y\"")]
    [InlineData("        continue-on-error: true # advisory lane")]
    [InlineData("        continue-on-error: 'true' # quoted with comment")]
    [InlineData("        continue-on-error: \"true\" # double-quoted with comment")]
    [InlineData("        'continue-on-error': true")]
    [InlineData("        \"continue-on-error\": true")]
    [InlineData("      - continue-on-error: true")]
    [InlineData("      - continue-on-error:true")]
    public void TruthyYamlSpellingsTriggerBothAdvisoryAndBlockingChecks(string directiveLine)
    {
        string step = $"""
                  - name: Example step
            {directiveLine}
                    run: dotnet test
            """;

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(step).ShouldBeTrue();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(step).ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that explicit unquoted false values do not trigger either blocking or advisory checks.
    /// </summary>
    /// <param name="directiveLine">The YAML directive line under test.</param>
    [Theory]
    [InlineData("        continue-on-error: false")]
    [InlineData("        continue-on-error: False")]
    [InlineData("        continue-on-error: FALSE")]
    [InlineData("        continue-on-error:false")]
    [InlineData("        continue-on-error : false")]
    [InlineData("        continue-on-error: false # explicitly blocking")]
    [InlineData("      - continue-on-error: false")]
    public void ExplicitUnquotedFalseDoesNotTriggerChecks(string directiveLine)
    {
        string step = $"""
                  - name: Blocking step
            {directiveLine}
                    run: dotnet test
            """;

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(step).ShouldBeFalse();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(step).ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that GitHub Actions expressions and non-canonical values fail closed on blocking
    /// checks without falsely satisfying unconditional advisory checks.
    /// </summary>
    /// <param name="directiveLine">The YAML directive line under test.</param>
    [Theory]
    [InlineData("        continue-on-error: ${{ inputs.allow_failure }}")]
    [InlineData("        continue-on-error: ${{ github.event_name == 'schedule' }} # conditional")]
    [InlineData("        continue-on-error: 'false'")]
    [InlineData("        continue-on-error: \"false\"")]
    [InlineData("        continue-on-error: no")]
    [InlineData("        continue-on-error: off")]
    [InlineData("        continue-on-error:")]
    [InlineData("        continue-on-error: true#notcomment")]
    public void ExpressionsAndNonCanonicalValuesFailClosedOnBlockingChecks(string directiveLine)
    {
        string step = $"""
                  - name: Conditional step
            {directiveLine}
                    run: dotnet test
            """;

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(step).ShouldBeFalse();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(step).ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that YAML comments, unrelated keys, and script bodies are ignored.
    /// </summary>
    [Fact]
    public void CommentsUnrelatedKeysAndScriptBodiesAreIgnored()
    {
        const string yaml = """
                  - name: Blocking step
                    # continue-on-error: true
            #continue-on-error:true
                    my-continue-on-error: true
                    continue-on-error-mode: true
                    run: echo "continue-on-error: true"
                  - name: Multiline script step
                    run: |
                      cat <<'EOF'
                      continue-on-error: true
                      EOF
            """;

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(yaml).ShouldBeFalse();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(yaml).ShouldBeFalse();
    }

    /// <summary>
    /// Verifies that an active directive placed after a block-scalar script is still detected.
    /// </summary>
    [Fact]
    public void DirectiveFollowingBlockScalarScriptIsDetected()
    {
        const string yaml = """
                  - name: Script then advisory flag
                    run: |
                      echo "running tests"
                    continue-on-error: Yes
            """;

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(yaml).ShouldBeTrue();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(yaml).ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that multiline scalar values under <c>continue-on-error</c> are evaluated
    /// accurately for plain scalars and fail closed for block scalars.
    /// </summary>
    [Fact]
    public void MultilineScalarValuesAreHandledAccurately()
    {
        const string multilineTrue = """
                  - name: Multiline true
                    continue-on-error:
                      # indented comment before value
                      True
                    run: dotnet test
            """;
        const string multilineFalse = """
                  - name: Multiline false
                    continue-on-error:
                      false
                    run: dotnet test
            """;
        const string blockScalarTrue = """
                  - name: Block scalar true
                    continue-on-error: |
                      true
                    run: dotnet test
            """;
        const string blockScalarFalse = """
                  - name: Block scalar false
                    continue-on-error: |
                      false
                    run: dotnet test
            """;

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(multilineTrue).ShouldBeTrue();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(multilineTrue).ShouldBeTrue();

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(multilineFalse).ShouldBeFalse();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(multilineFalse).ShouldBeFalse();

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(blockScalarTrue).ShouldBeTrue();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(blockScalarTrue).ShouldBeTrue();

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(blockScalarFalse).ShouldBeFalse();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(blockScalarFalse).ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that a multi-step slice fails blocking checks if any step enables continuation.
    /// </summary>
    [Fact]
    public void MultiStepSliceDetectsLaterTruthyDirectiveAfterExplicitFalse()
    {
        const string yaml = """
                  - name: First blocking step
                    continue-on-error: false
                    run: dotnet test
                  - name: Second advisory step
                    continue-on-error: on
                    run: dotnet test
            """;

        WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(yaml).ShouldBeTrue();
        WorkflowContinueOnErrorMatcher.MayContinueOnError(yaml).ShouldBeTrue();
    }

    /// <summary>
    /// Verifies that null inputs throw <see cref="ArgumentNullException"/>.
    /// </summary>
    [Fact]
    public void NullInputThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => WorkflowContinueOnErrorMatcher.MayContinueOnError(null!));
        Should.Throw<ArgumentNullException>(() => WorkflowContinueOnErrorMatcher.HasTruthyContinueOnError(null!));
    }
}
