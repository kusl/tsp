using System.CommandLine;
using TravelingSalesman.Cli.Commands;
using TravelingSalesman.Cli.Rendering;

namespace TravelingSalesman.Cli;

internal static class CliApplication
{
    public const string Description = "Solve Traveling Salesman Problem instances with classic heuristics and metaheuristics.";

    public static RootCommand CreateRootCommand(TextWriter output, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var renderer = new ConsoleRenderer(output);
        var root = new RootCommand(Description);
        root.Subcommands.Add(SolveCommand.Create(renderer, timeProvider));
        root.Subcommands.Add(BenchmarkCommand.Create(renderer, timeProvider));
        root.Subcommands.Add(AlgorithmsCommand.Create(renderer));
        return root;
    }

    public static async Task<int> ExecuteAsync(TextWriter error, Action action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            await Task.Run(action, cancellationToken);
            return ExitCodes.Success;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            error.WriteLine("Cancelled.");
            return ExitCodes.Cancelled;
        }
    }
}
