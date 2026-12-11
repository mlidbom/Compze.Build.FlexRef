using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Compze.Build.FlexRef.Domain;
using Compze.Utilities.Testing.Must;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.Indentation;

/// <summary>
/// The sync wrote the XML it generates indented with two spaces, while a repository may indent its .csproj files
/// otherwise, and have other tools that write them: Compze indents with three, and its scripts that write a .csproj do
/// too. Each undid the other in every line of the file. So a file the sync changes keeps the indentation it has. The
/// scenario single-packable-project-with-one-consumer, indented with two spaces, shows what the sync makes of the
/// consumer's .csproj: here it is indented otherwise.
/// </summary>
public class When_sync_changes_a_csproj : IDisposable
{
   const string TheScenariosIndentation = "  ";

   static string ThisFilePath([CallerFilePath] string? path = null) => path!;

   static readonly DirectoryInfo Scenario = new(Path.Combine(Path.GetDirectoryName(ThisFilePath())!,
                                                             "..", "SyncScenarios", "single-packable-project-with-one-consumer"));

   static readonly DirectoryInfo UnsyncedWorkspace = new(Path.Combine(Scenario.FullName, "start-state"));
   static readonly FileInfo TheConsumerAsTheSyncWritesIt = new(Path.Combine(Scenario.FullName, "expected-state", "src", "MyApp", "MyApp.csproj"));

   static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

   readonly DirectoryInfo _workspaceDirectory = new(Path.Combine(Path.GetTempPath(), $"flexref-changed-indentation-{Guid.NewGuid():N}"));

   FileInfo Consumer => new(Path.Combine(_workspaceDirectory.FullName, "src", "MyApp", "MyApp.csproj"));

   public static TheoryData<string> Indentations => new() { "   ", "  ", "\t" };

   [Theory]
   [MemberData(nameof(Indentations))]
   public void it_keeps_the_indentation_the_csproj_has(string indentation)
   {
      CopyTheUnsyncedWorkspace();
      RewriteWithIndentation(Consumer, indentation);

      new FlexRefWorkspace(_workspaceDirectory).Sync();

      File.ReadAllText(Consumer.FullName).Must().Be(WithIndentation(File.ReadAllText(TheConsumerAsTheSyncWritesIt.FullName), indentation));
   }

   [Theory]
   [MemberData(nameof(Indentations))]
   public void a_sync_leaves_alone_a_synced_csproj_that_another_tool_indented(string indentation)
   {
      CopyTheUnsyncedWorkspace();
      new FlexRefWorkspace(_workspaceDirectory).Sync();
      RewriteWithIndentation(Consumer, indentation);
      var textBeforeTheSync = File.ReadAllText(Consumer.FullName);
      var writeTimeBeforeTheSync = new FileInfo(Consumer.FullName).LastWriteTimeUtc;

      new FlexRefWorkspace(_workspaceDirectory).Sync();

      File.ReadAllText(Consumer.FullName).Must().Be(textBeforeTheSync);
      new FileInfo(Consumer.FullName).LastWriteTimeUtc.Must().Be(writeTimeBeforeTheSync);
   }

   void CopyTheUnsyncedWorkspace()
   {
      foreach(var sourceFile in UnsyncedWorkspace.GetFiles("*", SearchOption.AllDirectories))
      {
         var destinationFile = new FileInfo(Path.Combine(_workspaceDirectory.FullName, Path.GetRelativePath(UnsyncedWorkspace.FullName, sourceFile.FullName)));
         destinationFile.Directory!.Create();
         sourceFile.CopyTo(destinationFile.FullName);
      }

      _workspaceDirectory.Refresh();
   }

   static void RewriteWithIndentation(FileInfo file, string indentation) =>
      File.WriteAllText(file.FullName, WithIndentation(File.ReadAllText(file.FullName), indentation), Utf8WithoutByteOrderMark);

   /// <summary><paramref name="text"/>, indented with the scenario's indentation, with each level of it indented with <paramref name="indentation"/> instead.</summary>
   static string WithIndentation(string text, string indentation) =>
      Regex.Replace(text,
                    $"^(?:{TheScenariosIndentation})+",
                    leadingIndentation => string.Concat(Enumerable.Repeat(indentation, leadingIndentation.Length / TheScenariosIndentation.Length)),
                    RegexOptions.Multiline);

   public void Dispose()
   {
      if(Directory.Exists(_workspaceDirectory.FullName))
         Directory.Delete(_workspaceDirectory.FullName, recursive: true);
   }
}
