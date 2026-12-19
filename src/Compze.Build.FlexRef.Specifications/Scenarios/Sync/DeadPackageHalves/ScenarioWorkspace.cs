using System.Runtime.CompilerServices;
using Compze.Build.FlexRef.Domain;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.DeadPackageHalves;

/// <summary>A copy of the start state of one of the sync scenarios, to sync, and to read what the sync wrote and printed.</summary>
public abstract class ScenarioWorkspace : IDisposable
{
   static string ThisFilePath([CallerFilePath] string? path = null) => path!;
   static readonly DirectoryInfo ScenariosDirectory = new(Path.Combine(Path.GetDirectoryName(ThisFilePath())!, "..", "SyncScenarios"));

   readonly DirectoryInfo _scenarioDirectory;
   readonly DirectoryInfo _workspaceDirectory = new(Path.Combine(Path.GetTempPath(), $"flexref-dead-package-half-{Guid.NewGuid():N}"));

   protected ScenarioWorkspace(string scenarioName)
   {
      _scenarioDirectory = new DirectoryInfo(Path.Combine(ScenariosDirectory.FullName, scenarioName));

      var startState = new DirectoryInfo(Path.Combine(_scenarioDirectory.FullName, "start-state"));
      foreach(var sourceFile in startState.GetFiles("*", SearchOption.AllDirectories))
      {
         var destinationFile = new FileInfo(Path.Combine(_workspaceDirectory.FullName, Path.GetRelativePath(startState.FullName, sourceFile.FullName)));
         destinationFile.Directory!.Create();
         sourceFile.CopyTo(destinationFile.FullName);
      }

      _workspaceDirectory.Refresh();
   }

   protected string PathInTheWorkspace(string relativePath) => Path.GetFullPath(Path.Combine(_workspaceDirectory.FullName, relativePath));

   /// <summary>Syncs the workspace, and returns what the sync printed.</summary>
   protected string Sync()
   {
      var testOutput = TestContext.Current.TestOutputHelper!;
      var outputBeforeTheSync = testOutput.Output.Length;

      new FlexRefWorkspace(_workspaceDirectory).Sync();

      return testOutput.Output[outputBeforeTheSync..];
   }

   protected string TheFile(string relativePath) => WithLfLineEndings(File.ReadAllText(PathInTheWorkspace(relativePath)));

   /// <summary>The file as the scenario's expected state has it.</summary>
   protected string TheExpectedFile(string relativePath) => WithLfLineEndings(File.ReadAllText(Path.Combine(_scenarioDirectory.FullName, "expected-state", relativePath)));

   /// <summary>The path and text of every file in the workspace.</summary>
   protected string EveryFile() =>
      string.Join("\n",
                  _workspaceDirectory.GetFiles("*", SearchOption.AllDirectories)
                                     .OrderBy(file => file.FullName, StringComparer.Ordinal)
                                     .Select(file => $"{Path.GetRelativePath(_workspaceDirectory.FullName, file.FullName)}:\n{File.ReadAllText(file.FullName)}"));

   static string WithLfLineEndings(string text) => text.Replace("\r\n", "\n");

   public void Dispose()
   {
      if(Directory.Exists(_workspaceDirectory.FullName))
         Directory.Delete(_workspaceDirectory.FullName, recursive: true);
   }
}
