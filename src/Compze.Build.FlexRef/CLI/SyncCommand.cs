using Compze.Build.FlexRef.Domain;
using Compze.Build.FlexRef.Domain.Exceptions;

namespace Compze.Build.FlexRef.CLI;

static class SyncCommand
{
    public static int Execute(FlexRefWorkspace workspace)
    {
        Console.WriteLine($"Syncing FlexRef in: {workspace.RootDirectory.FullName}");

        try
        {
            workspace.Sync();
        }
        catch(ConfigurationNotFoundException)
        {
            Console.Error.WriteLine($"Error: {DomainConstants.ConfigurationFileName} not found.");
            Console.Error.WriteLine($"Run '{CliConstants.CommandName} {CliConstants.Commands.Init}' first to create the configuration.");
            return 1;
        }
        catch(FlexReferencesToRemovedProjectsCannotBeReplacedException exception)
        {
            Console.Error.WriteLine("Error: flex references whose project no longer exists, which sync cannot replace with a PackageReference:");
            Console.Error.WriteLine(exception.Message);
            Console.Error.WriteLine("Nothing was changed. Replace each with a PackageReference or a ProjectReference by hand, then sync again.");
            return 1;
        }

        Console.WriteLine();
        Console.WriteLine("Sync complete.");
        return 0;
    }
}
