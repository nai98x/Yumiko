using System.Globalization;

namespace Yumiko.Model.Entities;

public sealed class Country
{
    public required string NameEnglish { get; init; }

    public required string NameSpanish { get; init; }

    /// <summary>Two letter ISO code; that is what the weather providers expect.</summary>
    public required string Code { get; init; }

    public string? DialCode { get; init; }

    /// <summary>Whether the text is the code or the full name, regardless of case and accents.</summary>
    public bool IsExactly(string text) =>
        Same(text, Code) || Same(text, NameEnglish) || Same(text, NameSpanish);

    private static bool Same(string a, string b) =>
        string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

    public bool Matches(string? text) =>
        string.IsNullOrWhiteSpace(text)
        || NameEnglish.Contains(text, StringComparison.OrdinalIgnoreCase)
        || NameSpanish.Contains(text, StringComparison.OrdinalIgnoreCase);
}
