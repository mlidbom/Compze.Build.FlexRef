using System.Text;

namespace Compze.Build.FlexRef.SystemCE.IOCE;

static class FileInfoCE
{
    static readonly UTF8Encoding Utf8WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    public static string ComputeRelativePathWithBackslashes(this FileInfo @this, FileInfo target)
    {
        var fromDirectory = @this.DirectoryName!;
        var relativePath = Path.GetRelativePath(fromDirectory, target.FullName);
        return relativePath.Replace('/', '\\');
    }

    /// <summary>
    /// Writes <paramref name="text"/> to the file as UTF-8 without a byte order mark, unless the file already holds the
    /// same text, ignoring line endings: then it leaves the file alone, its timestamp included, and returns false.
    /// A rewrite that changes nothing but the line endings changes the file's size, which git status reports as a
    /// modification without comparing the content, while git diff, which compares it, shows nothing.
    /// </summary>
    public static bool WriteTextUnlessSameIgnoringLineEndings(this FileInfo @this, string text)
    {
        if(File.Exists(@this.FullName) && WithLfLineEndings(File.ReadAllText(@this.FullName)) == WithLfLineEndings(text))
            return false;

        File.WriteAllText(@this.FullName, text, Utf8WithoutByteOrderMark);
        return true;
    }

    static string WithLfLineEndings(string text) => text.Replace("\r\n", "\n");
}
