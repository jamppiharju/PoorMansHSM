namespace PoorMansHSM.Domain.Entities;

/// <summary>
/// Someone else's public key, used to write messages that only they can read
/// </summary>
public class Contact
{
    public int Id { get; set; }

    /// <summary>
    /// What this user calls the contact
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// What the key is called on the contact's own phone. Messages must carry it, so that their phone finds the key.
    /// </summary>
    public string KeyAlias { get; set; } = string.Empty;

    public string PublicKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
