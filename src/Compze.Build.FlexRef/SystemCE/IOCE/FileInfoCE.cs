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
    /// An existing file keeps its final newline, or its lack of one, whether <paramref name="text"/> ends in one or not:
    /// other tools write the same files, and adding or stripping it at each sync made them undo each other.
    /// </summary>
    public static bool WriteTextUnlessSameIgnoringLineEndings(this FileInfo @this, string text)
    {
        if(File.Exists(@this.FullName))
        {
            var existingText = File.ReadAllText(@this.FullName);
            text = WithFinalNewlineAsIn(existingText, text);
            if(WithLfLineEndings(existingText) == WithLfLineEndings(text))
                return false;
        }

        File.WriteAllText(@this.FullName, text, Utf8WithoutByteOrderMark);
        return true;
    }

    /// <summary>
    /// <paramref name="text"/>, ending in a newline exactly when <paramref name="existingText"/> does: a newline of the
    /// kind <paramref name="text"/> has between its lines.
    /// </summary>
    static string WithFinalNewlineAsIn(string existingText, string text)
    {
        var textWithoutFinalNewline = text.EndsWith('\n') ? text[..^1].TrimEnd('\r') : text;
        if(!existingText.EndsWith('\n'))
            return textWithoutFinalNewline;

        var newline = text.Contains("\r\n") ? "\r\n" : text.Contains('\n') ? "\n" : Environment.NewLine;
        return textWithoutFinalNewline + newline;
    }

    static string WithLfLineEndings(string text) => text.Replace("\r\n", "\n");
}
