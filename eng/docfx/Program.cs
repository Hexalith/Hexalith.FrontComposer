using Docfx;
using Docfx.Common;
using Docfx.Dotnet;

switch (args)
{
    case ["metadata", string config]:
        await DotnetApiCatalog.GenerateManagedReferenceYamlFiles(config).ConfigureAwait(false);
        break;
    case ["build", string config]:
        await Docset.Build(config).ConfigureAwait(false);
        break;
    case ["--version"]:
        Console.WriteLine(typeof(Docset).Assembly.GetName().Version!.ToString(3));
        break;
    default:
        Console.Error.WriteLine("Expected metadata <config>, build <config> or --version.");
        return 2;
}

return Logger.HasError ? 1 : 0;
