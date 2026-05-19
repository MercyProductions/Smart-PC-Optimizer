namespace AegisSmartOptimizer.Utilities;

public static class Formatters
{
    public static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var size = (double)Math.Max(0, bytes);
        var unit = 0;

        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return unit == 0 ? $"{size:0} {units[unit]}" : $"{size:0.##} {units[unit]}";
    }

    public static string SafeText(string? value, string fallback = "Unknown")
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
