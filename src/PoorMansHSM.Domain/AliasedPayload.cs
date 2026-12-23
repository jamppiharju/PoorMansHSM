using System.Diagnostics.CodeAnalysis;

namespace PoorMansHSM.Domain;

/// <summary>
/// The "alias:base64" text format used in QR codes and messages, for both public keys and cipher text
/// </summary>
public static class AliasedPayload
{
    private const char Separator = ':';

    public static string Format(string alias, string data) => $"{alias}{Separator}{data}";

    /// <summary>
    /// Splits the text at the last separator. Base64 never contains a colon, but an alias can.
    /// </summary>
    public static bool TryParse(
        string? text,
        [NotNullWhen(true)] out string? alias,
        [NotNullWhen(true)] out string? data)
    {
        alias = null;
        data = null;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        var separatorIndex = text.LastIndexOf(Separator);
        if (separatorIndex < 0)
            return false;

        var aliasPart = text[..separatorIndex].Trim();
        var dataPart = text[(separatorIndex + 1)..].Trim();
        if (aliasPart.Length == 0 || dataPart.Length == 0)
            return false;

        alias = aliasPart;
        data = dataPart;
        return true;
    }
}
