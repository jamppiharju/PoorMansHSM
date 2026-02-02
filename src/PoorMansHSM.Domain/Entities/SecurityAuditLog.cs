namespace PoorMansHSM.Domain.Entities;

/// <summary>
/// Audit log entity for tracking security events
/// </summary>
public class SecurityAuditLog
{
    public int Id { get; set; }
    public string Alias { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime Timestamp { get; set; }
    public string? DeviceInfo { get; set; }
}
