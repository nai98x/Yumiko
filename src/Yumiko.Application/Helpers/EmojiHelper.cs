using System.Globalization;
using System.Text.RegularExpressions;

namespace Yumiko.Application.Helpers;

/// <summary>Custom Discord emote exactly as it is written in a message.</summary>
public sealed record CustomEmoji(string Name, ulong Id, bool Animated)
{
    public string Url => $"https://cdn.discordapp.com/emojis/{Id}.{(Animated ? "gif" : "png")}";

    /// <summary>Date embedded in the snowflake (Discord epoch: 2015-01-01).</summary>
    public DateTimeOffset CreationTimestamp =>
        DateTimeOffset.FromUnixTimeMilliseconds((long)(Id >> 22) + 1420070400000L);
}

public static partial class EmojiHelper
{
    /// <summary>
    /// Recognizes the <c>&lt;:name:id&gt;</c>, <c>&lt;a:name:id&gt;</c> and <c>name:id</c> forms.
    /// </summary>
    public static CustomEmoji? ParseCustom(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        text = text.Trim();
        Match match = CustomEmojiRegex().Match(text);

        if (!match.Success || !ulong.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong id))
        {
            return null;
        }

        return new CustomEmoji(match.Groups[1].Value, id, text.StartsWith("<a:", StringComparison.Ordinal));
    }

    /// <summary>Flag of an ISO 3166-1 alpha-2 code, built from its two regional indicator symbols.</summary>
    /// <returns><c>null</c> if the code is not two ASCII letters.</returns>
    public static string? CountryFlag(string? countryCode)
    {
        if (countryCode is not { Length: 2 } || !char.IsAsciiLetter(countryCode[0]) || !char.IsAsciiLetter(countryCode[1]))
        {
            return null;
        }

        const int regionalIndicatorA = 0x1F1E6;
        return string.Concat(countryCode.ToUpperInvariant().Select(c => char.ConvertFromUtf32(regionalIndicatorA + (c - 'A'))));
    }

    [GeneratedRegex(@"^<?a?:?([a-zA-Z0-9_]+):([0-9]+)>?$")]
    private static partial Regex CustomEmojiRegex();
}
