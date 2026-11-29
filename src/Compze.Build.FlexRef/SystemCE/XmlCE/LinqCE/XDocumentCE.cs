using System.Text;
using System.Xml;
using System.Xml.Linq;
using Compze.Build.FlexRef.SystemCE.IOCE;

namespace Compze.Build.FlexRef.SystemCE.XmlCE.LinqCE;

static class XDocumentCE
{
    /// <summary>
    /// Saves the document without an XML declaration, unless the file already holds the same text, ignoring line
    /// endings: then it leaves the file alone and returns false. See <see cref="FileInfoCE.WriteTextUnlessSameIgnoringLineEndings"/>.
    /// </summary>
    public static bool SaveWithoutDeclaration(this XDocument @this, string filePath)
    {
        var writerSettings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "  ",
            OmitXmlDeclaration = true,
        };

        var text = new StringBuilder();
        using(var writer = XmlWriter.Create(text, writerSettings))
            @this.Save(writer);

        return new FileInfo(filePath).WriteTextUnlessSameIgnoringLineEndings(text.ToString());
    }
}
