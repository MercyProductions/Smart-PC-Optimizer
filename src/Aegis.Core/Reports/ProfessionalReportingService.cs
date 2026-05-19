using System.Text;
using Aegis.Shared.Ecosystem;

namespace Aegis.Core.Reports;

public sealed class ProfessionalReportingService
{
    public async Task<AegisReportArtifact> GenerateAsync(AegisReportRequest request, AegisUnifiedHealthReport report, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(request.OutputDirectory);
        var safeName = Sanitize(request.Title);
        var path = request.Kind == AegisReportKind.Pdf
            ? Path.Combine(request.OutputDirectory, $"{safeName}.pdf")
            : Path.Combine(request.OutputDirectory, $"{safeName}.txt");

        if (request.Kind == AegisReportKind.Pdf)
        {
            await WriteBasicPdfAsync(path, request.Title, BuildLines(request, report), cancellationToken);
        }
        else
        {
            await File.WriteAllLinesAsync(path, BuildLines(request, report), cancellationToken);
        }

        return new AegisReportArtifact(request.Kind, path, DateTimeOffset.Now, $"{request.Title} generated with score {report.OverallScore}.");
    }

    private static IEnumerable<string> BuildLines(AegisReportRequest request, AegisUnifiedHealthReport report)
    {
        yield return request.Title;
        yield return $"Generated: {report.CreatedAt:g}";
        yield return $"Overall Score: {report.OverallScore}";
        yield return string.Empty;
        yield return "Signals";
        foreach (var signal in report.Signals)
        {
            yield return $"- {signal.Area}: {signal.Summary} ({signal.Evidence})";
            yield return $"  Recommendation: {signal.Recommendation}";
        }

        yield return string.Empty;
        yield return "Cross-System Recommendations";
        foreach (var recommendation in report.CrossSystemRecommendations)
        {
            yield return $"- {recommendation}";
        }

        yield return string.Empty;
        yield return "Metadata";
        foreach (var item in request.Metadata)
        {
            yield return $"- {item.Key}: {item.Value}";
        }
    }

    private static async Task WriteBasicPdfAsync(string path, string title, IEnumerable<string> lines, CancellationToken cancellationToken)
    {
        var escapedLines = lines.Take(42).Select(EscapePdfText).ToList();
        var content = new StringBuilder();
        content.AppendLine("BT");
        content.AppendLine("/F1 18 Tf");
        content.AppendLine("50 760 Td");
        content.AppendLine($"({EscapePdfText(title)}) Tj");
        content.AppendLine("0 -30 Td");
        content.AppendLine("/F1 10 Tf");
        foreach (var line in escapedLines.Skip(1))
        {
            content.AppendLine($"({line}) Tj");
            content.AppendLine("0 -14 Td");
        }
        content.AppendLine("ET");

        var stream = content.ToString();
        var objects = new List<string>
        {
            "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n",
            "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n",
            "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >> endobj\n",
            "4 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj\n",
            $"5 0 obj << /Length {Encoding.ASCII.GetByteCount(stream)} >> stream\n{stream}\nendstream endobj\n"
        };

        var output = new StringBuilder();
        output.AppendLine("%PDF-1.4");
        var offsets = new List<int> { 0 };
        foreach (var obj in objects)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(output.ToString()));
            output.Append(obj);
        }

        var xref = Encoding.ASCII.GetByteCount(output.ToString());
        output.AppendLine("xref");
        output.AppendLine($"0 {objects.Count + 1}");
        output.AppendLine("0000000000 65535 f ");
        foreach (var offset in offsets.Skip(1))
        {
            output.AppendLine($"{offset:0000000000} 00000 n ");
        }
        output.AppendLine("trailer");
        output.AppendLine($"<< /Size {objects.Count + 1} /Root 1 0 R >>");
        output.AppendLine("startxref");
        output.AppendLine(xref.ToString());
        output.AppendLine("%%EOF");

        await File.WriteAllTextAsync(path, output.ToString(), Encoding.ASCII, cancellationToken);
    }

    private static string EscapePdfText(string text)
    {
        return text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }

    private static string Sanitize(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(c, '-');
        }

        return value.Replace(' ', '-').ToLowerInvariant();
    }
}
