using System.IO;
using System.Text;
using System.Text.Json;
using AegisSmartOptimizer.Data;
using AegisSmartOptimizer.Models;
using AegisSmartOptimizer.Utilities;

namespace AegisSmartOptimizer.Services;

public sealed class ScanReportExportService
{
    private readonly AppDataStore _store;

    public ScanReportExportService(AppDataStore store)
    {
        _store = store;
    }

    public async Task<string> ExportJsonAsync(ScanReport report)
    {
        var path = BuildReportPath(report, "json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, report, new JsonSerializerOptions { WriteIndented = true });
        report.ReportJsonPath = path;
        return path;
    }

    public async Task<string> ExportTextAsync(ScanReport report)
    {
        var path = BuildReportPath(report, "txt");
        await File.WriteAllTextAsync(path, BuildTextReport(report), Encoding.UTF8);
        report.ReportTextPath = path;
        return path;
    }

    public async Task<string> ExportPdfAsync(ScanReport report)
    {
        var path = BuildReportPath(report, "pdf");
        var lines = BuildTextReport(report)
            .Split([Environment.NewLine], StringSplitOptions.None)
            .Take(54)
            .Select(SanitizePdfText)
            .ToList();

        var stream = new StringBuilder();
        var offsets = new List<int>();
        void Obj(string body)
        {
            offsets.Add(stream.Length);
            stream.Append(body);
        }

        stream.Append("%PDF-1.4\n");
        Obj("1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n");
        Obj("2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n");
        Obj("3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >> endobj\n");
        Obj("4 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj\n");

        var content = new StringBuilder();
        content.Append("BT /F1 10 Tf 54 742 Td 14 TL\n");
        foreach (var line in lines)
        {
            content.Append('(').Append(line).Append(") Tj T*\n");
        }

        content.Append("ET\n");
        var contentText = content.ToString();
        Obj($"5 0 obj << /Length {Encoding.ASCII.GetByteCount(contentText)} >> stream\n{contentText}endstream\nendobj\n");

        var xrefOffset = stream.Length;
        stream.Append("xref\n0 6\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            stream.Append(offset.ToString("D10")).Append(" 00000 n \n");
        }

        stream.Append("trailer << /Size 6 /Root 1 0 R >>\nstartxref\n");
        stream.Append(xrefOffset).Append("\n%%EOF\n");

        await File.WriteAllTextAsync(path, stream.ToString(), Encoding.ASCII);
        report.ReportPdfPath = path;
        return path;
    }

    public string BuildTextReport(ScanReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Aegis Smart PC Optimizer Scan Report");
        builder.AppendLine($"Created: {report.CreatedAt:g}");
        builder.AppendLine($"Health score: {report.Snapshot.HealthScore}");
        builder.AppendLine($"Recoverable space: {Formatters.FormatBytes(report.Snapshot.EstimatedRecoverableBytes)}");
        builder.AppendLine($"Space recovered: {Formatters.FormatBytes(report.SpaceRecoveredBytes)}");
        builder.AppendLine($"Boot estimate: {report.Snapshot.BootTimeEstimate}");
        builder.AppendLine($"Idle RAM usage: {Formatters.FormatBytes(report.Snapshot.IdleMemoryBytes)}");
        builder.AppendLine($"Startup apps: {report.Snapshot.StartupAppCount}");
        builder.AppendLine($"System drive free: {Formatters.FormatBytes(report.Snapshot.SystemDriveFreeBytes)}");
        builder.AppendLine($"Background processes: {report.Snapshot.BackgroundProcessCount}");
        builder.AppendLine();

        builder.AppendLine("Detected Issues");
        foreach (var recommendation in report.Recommendations)
        {
            builder.AppendLine($"- [{recommendation.Severity}] {recommendation.Category}: {recommendation.Problem}");
            builder.AppendLine($"  Why: {recommendation.WhyItMatters}");
            builder.AppendLine($"  Fix: {recommendation.SuggestedFix}");
        }

        builder.AppendLine();
        builder.AppendLine("Fixed Items");
        AppendList(builder, report.FixedItems);

        builder.AppendLine();
        builder.AppendLine("Skipped Items");
        AppendList(builder, report.SkippedItems);

        builder.AppendLine();
        builder.AppendLine("Warnings");
        AppendList(builder, report.Warnings);

        return builder.ToString();
    }

    private string BuildReportPath(ScanReport report, string extension)
    {
        var name = $"aegis-scan-{report.CreatedAt:yyyyMMdd-HHmmss}.{extension}";
        return Path.Combine(_store.ReportPath, name);
    }

    private static void AppendList(StringBuilder builder, IReadOnlyCollection<string> items)
    {
        if (items.Count == 0)
        {
            builder.AppendLine("- None");
            return;
        }

        foreach (var item in items)
        {
            builder.AppendLine($"- {item}");
        }
    }

    private static string SanitizedLine(string value) => value.Replace("\r", " ").Replace("\n", " ");

    private static string SanitizePdfText(string value)
    {
        var sanitized = SanitizedLine(value);
        sanitized = sanitized.Length > 96 ? sanitized[..96] : sanitized;
        return sanitized.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }
}
