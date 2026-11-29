using System.Reflection;
using Compze.Build.FlexRef.SystemCE.IOCE;

namespace Compze.Build.FlexRef.Domain;

static class FlexRefPropsFile
{
    static FileInfo GetPropsFile(FlexRefWorkspace workspace) =>
        new(Path.Combine(workspace.RootDirectory.FullName, DomainConstants.BuildDirectoryName, DomainConstants.PropsFileName));

    public static string GetMsBuildImportProjectValue() =>
        $"$(MSBuildThisFileDirectory){DomainConstants.BuildDirectoryName}\\{DomainConstants.PropsFileName}";

    /// <summary>The text of the FlexRef.props embedded in the tool, which <see cref="Write"/> writes.</summary>
    internal static string ReadEmbeddedText()
    {
        using var resourceStream = Assembly.GetExecutingAssembly()
                                           .GetManifestResourceStream(DomainConstants.PropsFileName)
                                ?? throw new InvalidOperationException(
                                       "Embedded FlexRef.props resource not found in CLI assembly. This is a bug — please report it.");

        using var reader = new StreamReader(resourceStream);
        return reader.ReadToEnd();
    }

    public static void Write(FlexRefWorkspace workspace)
    {
        var targetFile = GetPropsFile(workspace);
        Directory.CreateDirectory(targetFile.DirectoryName!);

        Console.WriteLine(targetFile.WriteTextUnlessSameIgnoringLineEndings(ReadEmbeddedText())
                              ? $"  Wrote: {targetFile.FullName}"
                              : $"  Unchanged: {targetFile.FullName}");
    }
}
