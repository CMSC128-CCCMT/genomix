using System.Text.RegularExpressions;

namespace Genomix.Core.Entities;

public sealed record ToolPort(string Id, string Label, List<string> Formats)
{
	private static readonly Regex FormatPattern = new("^[a-z0-9]+(\\.[a-z0-9]+)*$", RegexOptions.Compiled);
	private static readonly Regex PortIdPattern = new("^[A-Za-z0-9][A-Za-z0-9_-]{0,99}$", RegexOptions.Compiled);

	public static bool IsValidId(string? id) =>
		!string.IsNullOrWhiteSpace(id) && PortIdPattern.IsMatch(id);

	public static string? NormalizeFormat(string? format)
	{
		if (string.IsNullOrWhiteSpace(format))
		{
			return null;
		}

		var normalized = format.Trim().TrimStart('.').ToLowerInvariant();
		return normalized.Length <= 50 && FormatPattern.IsMatch(normalized) ? normalized : null;
	}

	public bool AcceptsFormat(string format) =>
		Formats.Count == 0 || Formats.Contains(format, StringComparer.OrdinalIgnoreCase);

	public bool AcceptsFileName(string fileName) =>
		Formats.Count == 0 || Formats.Any(format =>
			fileName.EndsWith("." + format, StringComparison.OrdinalIgnoreCase));
}
