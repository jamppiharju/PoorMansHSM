namespace PoorMansHSM.Domain.Entities;

public class KeyPair
{
    public int Id { get; set; }
    public string Alias { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}
