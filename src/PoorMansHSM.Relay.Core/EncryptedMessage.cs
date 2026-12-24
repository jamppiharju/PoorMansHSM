using System.Diagnostics.CodeAnalysis;
using PoorMansHSM.Domain;

namespace PoorMansHSM.Relay;

public enum TextKind
{
    Encrypted,
    PublicKey,
    Other
}

/// <summary>
/// The only kind of text that this app sends or shows: a message that an offline phone has encrypted
/// </summary>
public sealed record EncryptedMessage
{
    // Encrypted data is exactly as long as the RSA key: 2048, 3072 or 4096 bits.
    // Ordinary text doesn't match by accident, so it can't be sent by mistake.
    private static readonly int[] DataLengths = [256, 384, 512];

    private const int MaxKeyNameLength = 100;

    private EncryptedMessage(string keyName, string text)
    {
        KeyName = keyName;
        Text = text;
    }

    /// <summary>
    /// Name of the key that can open the message
    /// </summary>
    public string KeyName { get; }

    public string Text { get; }

    public static bool TryParse(string? text, [NotNullWhen(true)] out EncryptedMessage? message) =>
        Read(text, out message) == TextKind.Encrypted;

    public static TextKind Read(string? text, out EncryptedMessage? message)
    {
        message = null;

        if (!AliasedPayload.TryParse(text, out var keyName, out var data)
            || keyName.Length > MaxKeyNameLength
            || keyName.Any(char.IsControl))
            return TextKind.Other;

        if (PublicKeyCipher.IsPublicKey(data))
            return TextKind.PublicKey;

        var buffer = new byte[data.Length];
        if (!Convert.TryFromBase64String(data, buffer, out var length) || !DataLengths.Contains(length))
            return TextKind.Other;

        message = new EncryptedMessage(keyName, AliasedPayload.Format(keyName, data));
        return TextKind.Encrypted;
    }
}
