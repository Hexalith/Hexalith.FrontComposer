using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

using Hexalith.FrontComposer.Shell.Tests.Governance;

bool entries = args is [_, "--entries"];
bool compare = args is [_, "--compare", _];
if (args.Length != 1 && !entries && !compare)
{
    Console.Error.WriteLine("Usage: analyzer-identifier-inventory <repository-root> [--entries | --compare <sealed-baseline-root>]");
    return 2;
}

try
{
    (AnalyzerIdentifierInventory tests, AnalyzerIdentifierInventory contracts) =
        AnalyzerIdentifierInventory.ReadTrackedScopes(Path.GetFullPath(args[0]), requireCompleteCheckout: true);
    var seal = new
    {
        testPublicDeclarationIdentifiers = tests.Count,
        testInventorySha256 = tests.Hash,
        contractsPublicDeclarationIdentifiers = contracts.Count,
        contractsInventorySha256 = contracts.Hash,
    };
    var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    if (compare)
    {
        string baselineRoot = Path.GetFullPath(args[2]);
        string baselineRevision = (await ReadGitAsync(baselineRoot, "rev-parse", "--verify", "HEAD^{commit}").ConfigureAwait(false)).Trim();
        if (baselineRevision.Length is not (40 or 64) || !baselineRevision.All(char.IsAsciiHexDigit))
        {
            throw new InvalidOperationException("Git did not return a full baseline commit identifier.");
        }

        string committedLedger = await ReadGitAsync(baselineRoot, "cat-file", "blob",
            $"{baselineRevision}:_bmad-output/contracts/analyzer-policy-exception-ledger-v1.json").ConfigureAwait(false);
        (AnalyzerIdentifierInventory baselineTests, AnalyzerIdentifierInventory baselineContracts) =
            AnalyzerIdentifierInventory.ReadTrackedScopes(baselineRoot, requireCompleteCheckout: true);
        ValidateBaselineSeal(committedLedger, baselineRevision, baselineTests, baselineContracts);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            baselineRevision,
            identifierInventory = seal,
            changes = new
            {
                tests = AnalyzerIdentifierInventoryDelta.Compare(baselineTests, tests),
                contracts = AnalyzerIdentifierInventoryDelta.Compare(baselineContracts, contracts),
            },
        }, options));
    }
    else if (entries)
    {
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            identifierInventory = seal,
            testEntries = tests.Declarations,
            contractsEntries = contracts.Declarations,
        }, options));
    }
    else
    {
        Console.WriteLine(JsonSerializer.Serialize(seal, options));
    }

    return 0;
}
catch (Exception exception) when (exception is ArgumentException or IOException or InvalidOperationException or Win32Exception or JsonException or TimeoutException)
{
    Console.Error.WriteLine($"Unable to measure the CA1707 inventory: {exception.Message}");
    return 1;
}

static async Task<string> ReadGitAsync(string root, params string[] arguments)
{
    ProcessStartInfo startInfo = new("git") { WorkingDirectory = root };
    startInfo.ArgumentList.Add("--no-replace-objects");
    foreach (string argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    (int exitCode, string output, string errors) =
        await GovernanceProcessRunner.RunAsync(startInfo, TimeSpan.FromSeconds(30), CancellationToken.None).ConfigureAwait(false);
    return exitCode == 0
        ? output
        : throw new InvalidOperationException($"git {arguments[0]} exited {exitCode}: {errors.Trim()}");
}

// Do not advertise a delta from a baseline that cannot reproduce the seal at its committed HEAD.
static void ValidateBaselineSeal(
    string committedLedger,
    string baselineRevision,
    AnalyzerIdentifierInventory tests,
    AnalyzerIdentifierInventory contracts)
{
    using JsonDocument ledger = JsonDocument.Parse(committedLedger);
    if (ledger.RootElement.ValueKind != JsonValueKind.Object
        || !ledger.RootElement.TryGetProperty("identifierInventory", out JsonElement seal)
        || seal.ValueKind != JsonValueKind.Object
        || !MatchesSeal(seal, "testPublicDeclarationIdentifiers", "testInventorySha256", tests)
        || !MatchesSeal(seal, "contractsPublicDeclarationIdentifiers", "contractsInventorySha256", contracts))
    {
        throw new InvalidOperationException($"The baseline checkout does not reproduce the test and Contracts identifier seals recorded at {baselineRevision}.");
    }
}

static bool MatchesSeal(JsonElement seal, string countKey, string hashKey, AnalyzerIdentifierInventory inventory)
    => seal.TryGetProperty(countKey, out JsonElement count)
        && count.ValueKind == JsonValueKind.Number
        && count.TryGetInt32(out int expectedCount)
        && expectedCount == inventory.Count
        && seal.TryGetProperty(hashKey, out JsonElement hash)
        && hash.ValueKind == JsonValueKind.String
        && string.Equals(hash.GetString(), inventory.Hash, StringComparison.Ordinal);
