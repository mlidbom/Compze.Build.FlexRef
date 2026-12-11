using System.Text;
using System.Xml;
using System.Xml.Linq;
using Compze.Build.FlexRef.SystemCE.IOCE;

namespace Compze.Build.FlexRef.SystemCE.XmlCE.LinqCE;

static class XDocumentCE
{
    const string IndentationOfANewFile = "  ";

    /// <summary>
    /// Saves the document without an XML declaration, unless the file already holds the same text, ignoring line
    /// endings: then it leaves the file alone and returns false. See <see cref="FileInfoCE.WriteTextUnlessSameIgnoringLineEndings"/>.
    /// </summary>
    /// <remarks>
    /// An existing file keeps its indentation, see <see cref="IndentationOf"/>: other tools write the same files, such as
    /// a script that writes a .csproj indented with three spaces, and a sync that wrote it with two made each undo the
    /// other in every line.
    /// </remarks>
    public static bool SaveWithoutDeclaration(this XDocument @this, string filePath)
    {
        var writerSettings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = IndentationOf(filePath),
            OmitXmlDeclaration = true,
        };

        var text = new StringBuilder();
        using(var writer = XmlWriter.Create(text, writerSettings))
            @this.Save(writer);

        return new FileInfo(filePath).WriteTextUnlessSameIgnoringLineEndings(text.ToString());
    }

    /// <summary>
    /// The indentation of the XML in the file: the whitespace that starts the line of the root element's first child.
    /// Two spaces for a file that doesn't exist, or whose root's first child doesn't start a line of its own.
    /// </summary>
    static string IndentationOf(string filePath)
    {
        if(!File.Exists(filePath))
            return IndentationOfANewFile;

        var root = XDocument.Load(filePath, LoadOptions.PreserveWhitespace).Root;
        if(root?.FirstNode is not XText { Value: var whitespaceBeforeTheFirstChild }
           || !string.IsNullOrWhiteSpace(whitespaceBeforeTheFirstChild)
           || !whitespaceBeforeTheFirstChild.Contains('\n'))
            return IndentationOfANewFile;

        var indentation = whitespaceBeforeTheFirstChild[(whitespaceBeforeTheFirstChild.LastIndexOf('\n') + 1)..];
        return indentation.Length > 0 ? indentation : IndentationOfANewFile;
    }
}
