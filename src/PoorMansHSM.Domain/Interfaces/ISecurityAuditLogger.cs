namespace PoorMansHSM.Domain.Interfaces;

/// <summary>
/// Security audit logging interface
/// </summary>
public interface ISecurityAuditLogger
{
    /// <summary>
    /// Logs key generation events
    /// </summary>
    Task LogKeyGenerationAsync(string alias, bool success, string? errorMessage = null);

    /// <summary>
    /// Logs decryption operations
    /// </summary>
    Task LogDecryptionAsync(string alias, bool success, string? errorMessage = null);

    /// <summary>
    /// Logs key deletion events
    /// </summary>
    Task LogKeyDeletionAsync(string alias, bool success, string? errorMessage = null);

    /// <summary>
    /// Logs key access attempts
    /// </summary>
    Task LogKeyAccessAsync(string alias, string operation, bool success, string? errorMessage = null);

    /// <summary>
    /// Retrieves audit logs for a specific alias
    /// </summary>
    Task<IEnumerable<AuditLog>> GetAuditLogsAsync(string? alias = null, DateTime? fromDate = null, DateTime? toDate = null);
}

/// <summary>
/// Audit log entry
/// </summary>
public class AuditLog
{
    public int Id { get; set; }
    public string Alias { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime Timestamp { get; set; }
    public string? IpAddress { get; set; }
    public string? DeviceInfo { get; set; }
}
