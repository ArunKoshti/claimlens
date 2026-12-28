using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ClaimLens.Ingestion.Functions;

public sealed class PdfTextExtractor
{
    public string Extract(Stream pdf)
    {
        // Blob streams are not always seekable, and PdfPig needs random access.
        if (!pdf.CanSeek)
        {
            var buffer = new MemoryStream();
            pdf.CopyTo(buffer);
            buffer.Position = 0;
            pdf = buffer;
        }

        using var document = PdfDocument.Open(pdf);
        var text = new StringBuilder();
        foreach (var page in document.GetPages())
            text.AppendLine(ContentOrderTextExtractor.GetText(page));

        return text.ToString().Normalize(NormalizationForm.FormC);
    }
}
