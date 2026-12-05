using System.Runtime.CompilerServices;
using Compze.Build.FlexRef.Domain;
using Compze.Build.FlexRef.Domain.Exceptions;
using Compze.Utilities.Testing.Must;
using Xunit;
using static Compze.Utilities.Testing.Must.MustActions;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.RemovedProject;

/// <summary>
/// The sync replaces a flex reference whose project has left the repository with its PackageReference: see the sync
/// scenario flex-reference-to-removed-project. Where it can't, it must not leave the flex reference resolving to the
/// project that is gone, nor half a sync behind it.
/// </summary>
public class When_sync_finds_a_flex_reference_to_a_removed_project_that_it_cannot_replace : IDisposable
{
   static string ThisFilePath([CallerFilePath] string? path = null) => path!;
   static readonly DirectoryInfo WorkspacesDirectory = new(Path.GetDirectoryName(ThisFilePath())!);

   readonly DirectoryInfo _workspaceDirectory = new(Path.Combine(Path.GetTempPath(), $"flexref-removed-project-{Guid.NewGuid():N}"));

   public static TheoryData<string, string> WorkspacesAndWhy => new()
   {
      { "without-a-package-reference", "it has no PackageReference to replace it with" },
      { "without-a-version", "its PackageReference to MyLib.Extensions names no version, and central package management gives none" },
   };

   public static TheoryData<string> Workspaces => new() { "without-a-package-reference", "without-a-version" };

   [Theory]
   [MemberData(nameof(WorkspacesAndWhy))]
   public void the_sync_refuses_naming_the_csproj_the_flex_reference_its_missing_project_and_why(string workspaceName, string why)
   {
      CopyWorkspace(workspaceName);
      var csprojFile = Path.Combine(_workspaceDirectory.FullName, "src", "MyApp", "MyApp.csproj");

      var exception = Invoking(() => new FlexRefWorkspace(_workspaceDirectory).Sync())
                     .Must().Throw<FlexReferencesToRemovedProjectsCannotBeReplacedException>().Which;

      exception.Message.Must().Be($@"{csprojFile}: the flex reference on UsePackageReference_MyLib_Extensions has a ProjectReference to ..\MyLib.Extensions\MyLib.Extensions.csproj, which does not exist, and {why}.");
   }

   [Theory]
   [MemberData(nameof(Workspaces))]
   public void the_sync_changes_no_file(string workspaceName)
   {
      CopyWorkspace(workspaceName);
      var contentBeforeTheSync = ReadEveryFile();

      Invoking(() => new FlexRefWorkspace(_workspaceDirectory).Sync())
        .Must().Throw<FlexReferencesToRemovedProjectsCannotBeReplacedException>();

      string.Join("\n", ReadEveryFile()).Must().Be(string.Join("\n", contentBeforeTheSync));
   }

   List<string> ReadEveryFile() =>
      _workspaceDirectory.GetFiles("*", SearchOption.AllDirectories)
                         .OrderBy(file => file.FullName, StringComparer.Ordinal)
                         .Select(file => $"{Path.GetRelativePath(_workspaceDirectory.FullName, file.FullName)}:{Environment.NewLine}{File.ReadAllText(file.FullName)}")
                         .ToList();

   void CopyWorkspace(string workspaceName)
   {
      var sourceWorkspace = new DirectoryInfo(Path.Combine(WorkspacesDirectory.FullName, workspaceName));
      foreach(var sourceFile in sourceWorkspace.GetFiles("*", SearchOption.AllDirectories))
      {
         var destinationFile = new FileInfo(Path.Combine(_workspaceDirectory.FullName, Path.GetRelativePath(sourceWorkspace.FullName, sourceFile.FullName)));
         destinationFile.Directory!.Create();
         sourceFile.CopyTo(destinationFile.FullName);
      }

      _workspaceDirectory.Refresh();
   }

   public void Dispose()
   {
      if(Directory.Exists(_workspaceDirectory.FullName))
         Directory.Delete(_workspaceDirectory.FullName, recursive: true);
   }
}
