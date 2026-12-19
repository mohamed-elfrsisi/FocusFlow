using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace FocusFlow.BLL.Services.Implementations.Platform;

public sealed class FileTextExtractor : IFileTextExtractor
{
    public async Task<string?> ExtractAsync(string absolutePath, string fileType, int maxChars, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(absolutePath))
        {
            return null;
        }

        try
        {
            var text = fileType.ToLowerInvariant() switch
            {
                "txt" => await File.ReadAllTextAsync(absolutePath, cancellationToken),
                "docx" => ReadZipXml(absolutePath, e => e.FullName == "word/document.xml", "t", paragraphTag: "p"),
                "pptx" => ReadZipXml(absolutePath, e => e.FullName.StartsWith("ppt/slides/slide", StringComparison.Ordinal) && e.FullName.EndsWith(".xml", StringComparison.Ordinal), "t", paragraphTag: "p"),
                "xlsx" => ReadZipXml(absolutePath, e => e.FullName == "xl/sharedStrings.xml", "t", paragraphTag: "si"),
                "pdf" => ReadPdf(absolutePath),
                _ => null // png / jpg: no OCR here
            };

            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            text = text.Trim();
            return text.Length <= maxChars ? text : text[..maxChars];
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return null;
        }
    }

    private static string ReadZipXml(string path, Func<ZipArchiveEntry, bool> pick, string textTag, string paragraphTag)
    {
        var sb = new StringBuilder();
        using var zip = ZipFile.OpenRead(path);
        foreach (var entry in zip.Entries.Where(pick).OrderBy(e => e.FullName, StringComparer.Ordinal))
        {
            using var stream = entry.Open();
            var doc = XDocument.Load(stream);
            foreach (var paragraph in doc.Descendants().Where(x => x.Name.LocalName == paragraphTag))
            {
                var line = string.Concat(paragraph.Descendants().Where(x => x.Name.LocalName == textTag).Select(x => x.Value));
                if (line.Length > 0)
                {
                    sb.AppendLine(line);
                }
            }
        }

        return sb.ToString();
    }

    private static string ReadPdf(string path)
    {
        var sb = new StringBuilder();
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(path);
        foreach (var page in pdf.GetPages())
        {
            sb.AppendLine(page.Text);
        }

        return sb.ToString();
    }
}
