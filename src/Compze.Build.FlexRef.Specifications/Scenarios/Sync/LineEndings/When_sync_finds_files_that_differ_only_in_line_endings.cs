using System.Runtime.CompilerServices;
using System.Text;
using Compze.Build.FlexRef.Domain;
using Compze.Utilities.Testing.Must;
using Xunit;

namespace Compze.Build.FlexRef.Specifications.Scenarios.Sync.LineEndings;

/// <summary>
/// A checkout's line endings need not be those the tool writes: git checks files out with CRLF where core.autocrlf is
/// on, while the FlexRef.props embedded in the published tool, and the XML the tool writes on Linux, have LF. A sync that
/// rewrites a file only to change its line endings makes git status report it modified while git diff shows nothing.
/// Each specification runs with every file converted to CRLF and to LF, so that one of the two differs from what the
/// tool writes, wherever it was built and runs.
/// </summary>
public class When_sync_finds_files_that_differ_only_in_line_endings : IDisposable
{
   static string ThisFilePath([CallerFilePath] string? path = null) => path!;

   static readonly DirectoryInfo UnsyncedWorkspace = new(Path.Combine(Path.GetDirectoryName(ThisFilePath())!,
                                                                      "..", "SyncScenarios", "single-packable-project-with-one-consumer", "start-state"));

   static readonly DateTime LongAgo = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
   static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

   readonly DirectoryInfo _workspaceDirectory = new(Path.Combine(Path.GetTempPath(), $"flexref-line-endings-{Guid.NewGuid():N}"));

   public static TheoryData<string> LineEndings => new() { "\r\n", "\n" };

   [Theory]
   [MemberData(nameof(LineEndings))]
   public void a_sync_of_a_synced_workspace_leaves_every_file_alone(string lineEnding)
   {
      SyncACopyOfTheUnsyncedWorkspace();
      var files = _workspaceDirectory.GetFiles("*", SearchOption.AllDirectories);
      files.Select(file => file.Name).Must().Contain(DomainConstants.PropsFileName);

      foreach(var file in files)
         RewriteWithLineEndings(file, lineEnding);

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

   [Theory]
   [MemberData(nameof(LineEndings))]
   public void a_sync_still_rewrites_a_build_FlexRef_props_whose_text_really_differs(string lineEnding)
   {
      SyncACopyOfTheUnsyncedWorkspace();
      var propsFile = new FileInfo(Path.Combine(_workspaceDirectory.FullName, DomainConstants.BuildDirectoryName, DomainConstants.PropsFileName));
      File.WriteAllText(propsFile.FullName, FlexRefPropsFile.ReadEmbeddedText() + "<!-- edited -->\n");
      RewriteWithLineEndings(propsFile, lineEnding);

      new FlexRefWorkspace(_workspaceDirectory).Sync();

      File.ReadAllText(propsFile.FullName).Must().Be(FlexRefPropsFile.ReadEmbeddedText().Replace("\r\n", "\n").Replace("\n", lineEnding));
   }

   void SyncACopyOfTheUnsyncedWorkspace()
   {
      foreach(var sourceFile in UnsyncedWorkspace.GetFiles("*", SearchOption.AllDirectories))
      {
         var destinationFile = new FileInfo(Path.Combine(_workspaceDirectory.FullName, Path.GetRelativePath(UnsyncedWorkspace.FullName, sourceFile.FullName)));
         destinationFile.Directory!.Create();
         sourceFile.CopyTo(destinationFile.FullName);
      }

      _workspaceDirectory.Refresh();
      new FlexRefWorkspace(_workspaceDirectory).Sync();
   }

   static void RewriteWithLineEndings(FileInfo file, string lineEnding)
   {
      var textWithLfLineEndings = File.ReadAllText(file.FullName).Replace("\r\n", "\n");
      File.WriteAllText(file.FullName, textWithLfLineEndings.Replace("\n", lineEnding), Utf8WithoutByteOrderMark);
      File.SetLastWriteTimeUtc(file.FullName, LongAgo);
   }

   public void Dispose()
   {
      if(Directory.Exists(_workspaceDirectory.FullName))
         Directory.Delete(_workspaceDirectory.FullName, recursive: true);
   }
}
