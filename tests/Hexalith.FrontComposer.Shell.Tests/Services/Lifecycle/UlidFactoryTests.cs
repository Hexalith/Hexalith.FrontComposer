using System.Text.RegularExpressions;

using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.Lifecycle;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using NUlid.Rng;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Services.Lifecycle;

/// <summary>
/// Story 3.3 Task 3 — unit tests for the <see cref="UlidFactory"/> command identity contract.
/// </summary>
public class UlidFactoryTests {
    private static readonly Regex UlidPattern = new("^[0-9A-HJKMNP-TV-Z]{26}$", RegexOptions.Compiled);

    [Fact]
    public void NewUlid_ReturnsValidCrockfordBase32_26Chars() {
        UlidFactory factory = new();

        string ulid = factory.NewUlid();

        UlidPattern.IsMatch(ulid).ShouldBeTrue($"'{ulid}' must be a 26-char Crockford Base32 ULID");
    }

    [Fact(DisplayName = "NewUlid sorts ordinally when the encoded timestamp increases")]
    public void NewUlid_ReturnsMonotonicStrings_WhenCalledRapidly()
    {
        DateTimeOffset earlierTime = new(2026, 4, 16, 0, 0, 0, TimeSpan.Zero);
        TimeSpan elapsed = TimeSpan.FromMilliseconds(1);
        FakeTimeProvider clock = new(earlierTime);
        byte[] highEntropy = new byte[10];
        byte[] lowEntropy = new byte[10];
        Array.Fill(highEntropy, byte.MaxValue);
        UlidFactory factory = new(new RecordingUlidRng(highEntropy, lowEntropy), clock);

        string earlier = factory.NewUlid();
        clock.Advance(elapsed);
        string later = factory.NewUlid();

        NUlid.Ulid earlierUlid = NUlid.Ulid.Parse(earlier);
        NUlid.Ulid laterUlid = NUlid.Ulid.Parse(later);
        earlierUlid.Time.ShouldBe(earlierTime);
        laterUlid.Time.ShouldBe(earlierTime + elapsed);
        earlierUlid.ToByteArray()[6..].ShouldBe(highEntropy);
        laterUlid.ToByteArray()[6..].ShouldBe(lowEntropy);
        StringComparer.Ordinal.Compare(earlier, later).ShouldBeLessThan(
            0, "the earlier timestamp must sort first even when its entropy is greater");
    }

    [Fact]
    public async Task NewUlid_IsThreadSafe() {
        UlidFactory factory = new();
        string[] values = new string[100];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, 100),
            (i, _) => {
                values[i] = factory.NewUlid();
                return ValueTask.CompletedTask;
            });

        values.Distinct().Count().ShouldBe(100, "100 parallel NewUlid calls must yield 100 distinct values");
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void UlidFactory_ProductionRegistrationUsesOneCryptographicSingleton(bool addShell, bool addEventStore)
    {
        ServiceCollection services = [];
        _ = services.AddLogging();
        if (addShell)
        {
            _ = services.AddHexalithFrontComposerQuickstart();
        }

        if (addEventStore)
        {
            _ = services.AddHexalithEventStore();
        }

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using IServiceScope firstScope = provider.CreateScope();
        using IServiceScope secondScope = provider.CreateScope();
        IUlidFactory resolved = provider.GetServices<IUlidFactory>().ShouldHaveSingleItem();

        resolved.ShouldBeOfType<UlidFactory>().EntropySource.ShouldBeOfType<CSUlidRng>();
        firstScope.ServiceProvider.GetRequiredService<IUlidFactory>().ShouldBeSameAs(resolved);
        secondScope.ServiceProvider.GetRequiredService<IUlidFactory>().ShouldBeSameAs(resolved);
    }

    [Fact]
    public void ProductionCommandIdentityPaths_DoNotUseGuidIdentityApis() {
        string root = ProjectRoot();
        string[] relativePaths = [
            "src/Hexalith.FrontComposer.SourceTools/Emitters/CommandFormEmitter.cs",
            "src/Hexalith.FrontComposer.Shell/Services/Lifecycle/UlidFactory.cs",
            "src/Hexalith.FrontComposer.Shell/Services/StubCommandService.cs",
            "src/Hexalith.FrontComposer.Shell/Infrastructure/EventStore/EventStoreCommandClient.cs",
        ];
        string[] forbidden = [
            "Guid.NewGuid()",
            "Guid.Parse(",
            "Guid.TryParse(",
            ".ToString(\"N\")",
            ".ToString(\"D\")",
        ];

        foreach (string relativePath in relativePaths) {
            string text = File.ReadAllText(Path.Combine(root, relativePath));
            foreach (string token in forbidden) {
                string identitySource = text;
                if (token == "Guid.TryParse(" && relativePath.EndsWith("/CommandFormEmitter.cs", StringComparison.Ordinal)) {
                    // An adopter's Guid-valued form field is parsed separately from command identity.
                    // Keep every other emitter method and every other forbidden API under this guard.
                    SyntaxNode source = CSharpSyntaxTree.ParseText(text, cancellationToken: TestContext.Current.CancellationToken)
                        .GetRoot(TestContext.Current.CancellationToken);
                    MethodDeclarationSyntax fieldConverter = source.DescendantNodes()
                        .OfType<MethodDeclarationSyntax>()
                        .Single(method => method.Identifier.ValueText == "EmitGuidConverters");
                    identitySource = source.RemoveNode(fieldConverter, SyntaxRemoveOptions.KeepNoTrivia)!.ToFullString();
                }

                identitySource.ShouldNotContain(token, Case.Sensitive, $"{relativePath} must not use {token} for command MessageId/CorrelationId identity.");
            }
        }
    }

    [Fact]
    public void NewUlid_EncodesEachPayloadFromItsOwnEntropySource()
    {
        byte[] firstPayload = [0x00, 0x01, 0x23, 0x45, 0x67, 0x89, 0xAB, 0xCD, 0xEF, 0xFF];
        byte[] nextPayload = [0xFF, 0xEF, 0xCD, 0xAB, 0x89, 0x67, 0x45, 0x23, 0x01, 0x00];
        byte[] otherPayload = [0xA1, 0xB2, 0xC3, 0xD4, 0xE5, 0xF6, 0x17, 0x28, 0x39, 0x4A];
        RecordingUlidRng firstEntropy = new(firstPayload, nextPayload);
        RecordingUlidRng otherEntropy = new(otherPayload);
        UlidFactory firstFactory = new(firstEntropy);
        UlidFactory otherFactory = new(otherEntropy);

        NUlid.Ulid.Parse(firstFactory.NewUlid()).ToByteArray()[6..].ShouldBe(firstPayload);
        NUlid.Ulid.Parse(otherFactory.NewUlid()).ToByteArray()[6..].ShouldBe(otherPayload);
        NUlid.Ulid.Parse(firstFactory.NewUlid()).ToByteArray()[6..].ShouldBe(nextPayload);

        firstEntropy.RequestCount.ShouldBe(2);
        otherEntropy.RequestCount.ShouldBe(1);
    }

    private static string ProjectRoot() {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hexalith.FrontComposer.slnx"))) {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Could not locate Hexalith.FrontComposer.slnx by walking up from " + AppContext.BaseDirectory);
    }
}
