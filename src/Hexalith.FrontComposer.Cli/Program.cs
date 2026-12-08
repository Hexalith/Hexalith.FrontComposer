using Hexalith.FrontComposer.Cli;

using CancellationTokenSource cancellation = new();
using ProcessCancellationScope signals = ProcessCancellationScope.Register(cancellation);

return await CliApplication.RunAsync(args, Console.Out, Console.Error, cancellation.Token)
    .ConfigureAwait(false);
