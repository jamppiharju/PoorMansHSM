namespace PoorMansHSM.Domain.Entities;

/// <summary>
/// A message that has been read and is kept for a while. Only the encrypted text is saved,
/// so reading it again needs the key and a new unlock.
/// </summary>
public class SavedMessage
{
    public int Id { get; set; }
    public string KeyAlias { get; set; } = string.Empty;
    public string EncryptedData { get; set; } = string.Empty;
    public DateTime ReadAt { get; set; }
}
