using System.Runtime.CompilerServices;
using System.Text;
using Compze.Build.FlexRef.Domain;
using Compze.Utilities.Testing.Must;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.FinalNewline;

/// <summary>
/// Whether a file ends in a newline is up to the repository, and other tools write the files sync manages: Compze's
/// release preparation writes a .csproj ending in one, while sync writes the XML it generates without one. A sync that
/// changes nothing else must not add or strip the final newline, which made the two undo each other at every release, and
/// a file sync does change keeps its final newline, or its lack of one. Each specification runs with CRLF and with LF
/// line endings.
/// </summary>
public class When_sync_finds_files_with_and_without_a_final_newline : IDisposable
{
   static string ThisFilePath([CallerFilePath] string? path = null) => path!;

   static readonly DirectoryInfo UnsyncedWorkspace = new(Path.Combine(Path.GetDirectoryName(ThisFilePath())!,
                                                                      "..", "SyncScenarios", "single-packable-project-with-one-consumer", "start-state"));

   static readonly DateTime LongAgo = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
   static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

   readonly DirectoryInfo _workspaceDirectory = new(Path.Combine(Path.GetTempPath(), $"flexref-final-newline-{Guid.NewGuid():N}"));

   public static TheoryData<string> LineEndings => new() { "\r\n", "\n" };

   [Theory]
   [MemberData(nameof(LineEndings))]
   public void a_sync_of_a_synced_workspace_whose_files_end_in_a_newline_leaves_every_file_alone(string lineEnding)
   {
      CopyTheUnsyncedWorkspace();
      new FlexRefWorkspace(_workspaceDirectory).Sync();

      AssertTheSyncTouchesNoFileAfterRewritingEach(lineEnding, withFinalNewline: true);
   }

   [Theory]
   [MemberData(nameof(LineEndings))]
   public void a_sync_of_a_synced_workspace_whose_files_end_in_no_newline_leaves_every_file_alone(string lineEnding)
   {
      CopyTheUnsyncedWorkspace();
      new FlexRefWorkspace(_workspaceDirectory).Sync();

      AssertTheSyncTouchesNoFileAfterRewritingEach(lineEnding, withFinalNewline: false);
   }

   [Theory]
   [MemberData(nameof(LineEndings))]
   public void a_csproj_the_sync_changes_keeps_its_final_newline(string lineEnding)
   {
      CopyTheUnsyncedWorkspace();
      var consumer = new FileInfo(Path.Combine(_workspaceDirectory.FullName, "src", "MyApp", "MyApp.csproj"));
      RewriteWith(consumer, lineEnding, withFinalNewline: true);
      var textBeforeTheSync = File.ReadAllText(consumer.FullName);

      new FlexRefWorkspace(_workspaceDirectory).Sync();

      var textAfterTheSync = File.ReadAllText(consumer.FullName);
      textAfterTheSync.Must().NotBe(textBeforeTheSync);
      var expectedEnd = "</Project>" + Environment.NewLine;
      textAfterTheSync[^expectedEnd.Length..].Must().Be(expectedEnd);
   }

   void AssertTheSyncTouchesNoFileAfterRewritingEach(string lineEnding, bool withFinalNewline)
   {
      var files = _workspaceDirectory.GetFiles("*", SearchOption.AllDirectories);
      files.Select(file => file.Name).Must().Contain(DomainConstants.PropsFileName);

      foreach(var file in files)
         RewriteWith(file, lineEnding, withFinalNewline);

      var bytesBeforeTheSync = files.ToDictionary(file => file.FullName, file => File.ReadAllBytes(file.FullName));

      new FlexRefWorkspace(_workspaceDirectory).Sync();

      var touchedFiles = files.Where(file =>
                                {
                                   file.Refresh();
                                   return file.LastWriteTimeUtc != LongAgo
                                       || !File.ReadAllBytes(file.FullName).SequenceEqual(bytesBeforeTheSync[file.FullName]);
                                })
                              .Select(file => Path.GetRelativePath(_workspaceDirectory.FullName, file.FullName).Replace('\\', '/'))
                              .ToList();

      if(touchedFiles.Count > 0)
         throw new AssertionFailedException($"The sync touched: {string.Join(", ", touchedFiles)}");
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

   static void RewriteWith(FileInfo file, string lineEnding, bool withFinalNewline)
   {
      var textWithoutFinalNewline = File.ReadAllText(file.FullName).Replace("\r\n", "\n").TrimEnd('\n');
      var text = textWithoutFinalNewline.Replace("\n", lineEnding) + (withFinalNewline ? lineEnding : "");
      File.WriteAllText(file.FullName, text, Utf8WithoutByteOrderMark);
      File.SetLastWriteTimeUtc(file.FullName, LongAgo);
   }

   public void Dispose()
   {
      if(Directory.Exists(_workspaceDirectory.FullName))
         Directory.Delete(_workspaceDirectory.FullName, recursive: true);
   }
}
