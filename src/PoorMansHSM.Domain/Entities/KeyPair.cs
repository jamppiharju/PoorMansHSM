namespace PoorMansHSM.Domain.Entities;

public class KeyPair
{
    /// <summary>
    /// Placeholder for <see cref="PrivateKey"/> when the actual key is in the Android Keystore
    /// </summary>
    public const string StoredInKeystore = "STORED_IN_ANDROID_KEYSTORE";

    public int Id { get; set; }
    public string Alias { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}
