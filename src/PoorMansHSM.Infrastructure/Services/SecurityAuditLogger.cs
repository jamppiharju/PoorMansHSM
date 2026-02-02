using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Infrastructure.Services;

public class SecurityAuditLogger : ISecurityAuditLogger
{
    private readonly HsmDbContext _context;
    private readonly ILogger<SecurityAuditLogger> _logger;

    public SecurityAuditLogger(HsmDbContext context, ILogger<SecurityAuditLogger> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogKeyGenerationAsync(string alias, bool success, string? errorMessage = null)
    {
        await LogAsync(alias, "KeyGeneration", success, errorMessage);
    }

    public async Task LogDecryptionAsync(string alias, bool success, string? errorMessage = null)
    {
        await LogAsync(alias, "Decryption", success, errorMessage);
    }

    public async Task LogKeyDeletionAsync(string alias, bool success, string? errorMessage = null)
    {
        await LogAsync(alias, "KeyDeletion", success, errorMessage);
    }

    public async Task LogKeyAccessAsync(string alias, string operation, bool success, string? errorMessage = null)
    {
        await LogAsync(alias, operation, success, errorMessage);
    }

    public async Task<IEnumerable<AuditLog>> GetAuditLogsAsync(string? alias = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.SecurityAuditLogs.AsQueryable();

        if (!string.IsNullOrEmpty(alias))
        {
            query = query.Where(log => log.Alias == alias);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(log => log.Timestamp >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(log => log.Timestamp <= toDate.Value);
        }

        var logs = await query.OrderByDescending(log => log.Timestamp).ToListAsync();

        return logs.Select(log => new AuditLog
        {
            Id = log.Id,
            Alias = log.Alias,
            Operation = log.Operation,
            Success = log.Success,
            ErrorMessage = log.ErrorMessage,
            Timestamp = log.Timestamp,
            DeviceInfo = log.DeviceInfo
        });
    }

    private async Task LogAsync(string alias, string operation, bool success, string? errorMessage)
    {
        try
        {
            var auditLog = new SecurityAuditLog
            {
                Alias = alias,
                Operation = operation,
                Success = success,
                ErrorMessage = errorMessage,
                Timestamp = DateTime.UtcNow,
                DeviceInfo = GetDeviceInfo()
            };

            _context.SecurityAuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            // Also log to system logger (without sensitive info)
            if (success)
            {
                _logger.LogInformation("Security audit: {Operation} for alias {Alias} succeeded", operation, alias);
            }
            else
            {
                _logger.LogWarning("Security audit: {Operation} for alias {Alias} failed: {Error}", 
                    operation, alias, errorMessage ?? "Unknown error");
            }
        }
        catch (Exception ex)
        {
            // Never let audit logging break the main operation
            _logger.LogError(ex, "Failed to write security audit log for {Operation} on {Alias}", operation, alias);
        }
    }

    private string GetDeviceInfo()
    {
        // Device info should be provided by the calling layer (MAUI app)
        // Infrastructure layer should not reference MAUI essentials
        return "Device Info Not Available";
    }
}
