using System.ComponentModel;
using System.Text.Json;

using Hexalith.FrontComposer.Shell.Tests.Governance;

if (args.Length != 1 && (args.Length != 2 || args[1] != "--entries"))
{
    Console.Error.WriteLine("Usage: analyzer-identifier-inventory <repository-root> [--entries]");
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
    var options = new JsonSerializerOptions { WriteIndented = true };
    string output = args.Length == 2
        ? JsonSerializer.Serialize(new
        {
            identifierInventory = seal,
            testEntries = tests.Declarations,
            contractsEntries = contracts.Declarations,
        }, options)
        : JsonSerializer.Serialize(seal, options);
    Console.WriteLine(output);
    return 0;
}
catch (Exception exception) when (exception is ArgumentException or IOException or InvalidOperationException or Win32Exception)
{
    Console.Error.WriteLine($"Unable to measure the CA1707 inventory: {exception.Message}");
    return 1;
}
