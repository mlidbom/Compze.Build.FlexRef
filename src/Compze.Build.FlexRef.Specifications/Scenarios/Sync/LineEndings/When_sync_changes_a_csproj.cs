using System.Runtime.CompilerServices;
using System.Text;
using Compze.Build.FlexRef.Domain;
using Compze.Utilities.Testing.Must;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.LineEndings;

/// <summary>
/// The XML the sync generates has the newline of the platform it runs on, while a repository may check its files out with
/// either: Compze checks out LF on Windows too. A .csproj the sync changed came out with CRLF there, and the next tool to
/// write part of it with LF left it mixed. So a file the sync changes keeps the line endings it has. Each specification
/// runs with CRLF and with LF, so that one of the two differs from the platform's newline, wherever it runs.
/// </summary>
public class When_sync_changes_a_csproj : IDisposable
{
   static string ThisFilePath([CallerFilePath] string? path = null) => path!;

   static readonly DirectoryInfo UnsyncedWorkspace = new(Path.Combine(Path.GetDirectoryName(ThisFilePath())!,
                                                                      "..", "SyncScenarios", "single-packable-project-with-one-consumer", "start-state"));

   static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

   readonly DirectoryInfo _workspaceDirectory = new(Path.Combine(Path.GetTempPath(), $"flexref-changed-line-endings-{Guid.NewGuid():N}"));

   public static TheoryData<string> LineEndings => new() { "\r\n", "\n" };

   [Theory]
   [MemberData(nameof(LineEndings))]
   public void it_keeps_the_line_endings_the_csproj_has(string lineEnding)
   {
      CopyTheUnsyncedWorkspace();
      var consumer = new FileInfo(Path.Combine(_workspaceDirectory.FullName, "src", "MyApp", "MyApp.csproj"));
      RewriteWithLineEndings(consumer, lineEnding);
      var textBeforeTheSync = File.ReadAllText(consumer.FullName);

      new FlexRefWorkspace(_workspaceDirectory).Sync();

      var textAfterTheSync = File.ReadAllText(consumer.FullName);
      textAfterTheSync.Must().NotBe(textBeforeTheSync);
      textAfterTheSync.Must().Be(WithLineEndings(textAfterTheSync, lineEnding));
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

   static void RewriteWithLineEndings(FileInfo file, string lineEnding) =>
      File.WriteAllText(file.FullName, WithLineEndings(File.ReadAllText(file.FullName), lineEnding), Utf8WithoutByteOrderMark);

   static string WithLineEndings(string text, string lineEnding) => text.Replace("\r\n", "\n").Replace("\n", lineEnding);

   public void Dispose()
   {
      if(Directory.Exists(_workspaceDirectory.FullName))
         Directory.Delete(_workspaceDirectory.FullName, recursive: true);
   }
}
