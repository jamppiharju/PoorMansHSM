using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Infrastructure.Services;

public class MessageStore : IMessageStore
{
    private readonly HsmDbContext _context;
    private readonly IAppSettings _settings;
    private readonly INetworkGuard _networkGuard;
    private readonly TimeProvider _time;

    public MessageStore(HsmDbContext context, IAppSettings settings, INetworkGuard networkGuard, TimeProvider time)
    {
        _context = context;
        _settings = settings;
        _networkGuard = networkGuard;
        _time = time;
    }

    private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<SavedMessage>> GetAllAsync()
    {
        // A read time in the future means that the clock was turned back, which would otherwise extend the time
        var now = UtcNow;
        var oldest = now - _settings.MessageRetention.ToTimeSpan();
        await _context.SavedMessages.Where(m => m.ReadAt <= oldest || m.ReadAt > now).ExecuteDeleteAsync();

        return await _context.SavedMessages.AsNoTracking().OrderByDescending(m => m.ReadAt).ToListAsync();
    }

    public async Task<SavedMessage?> SaveAsync(string keyAlias, string encryptedData)
    {
        if (_settings.MessageRetention == MessageRetention.DeleteAfterReading)
            return null;

        var saved = await _context.SavedMessages.AsNoTracking()
            .FirstOrDefaultAsync(m => m.KeyAlias == keyAlias && m.EncryptedData == encryptedData);
        if (saved != null)
            return saved;

        _networkGuard.EnsureOffline();
        var message = new SavedMessage { KeyAlias = keyAlias, EncryptedData = encryptedData, ReadAt = UtcNow };
        _context.SavedMessages.Add(message);
        await _context.SaveChangesAsync();
        _context.Entry(message).State = EntityState.Detached;
        return message;
    }

    public Task DeleteAsync(SavedMessage message) =>
        _context.SavedMessages.Where(m => m.Id == message.Id).ExecuteDeleteAsync();

    public DateTime GetDeletionTime(SavedMessage message) =>
        DateTime.SpecifyKind(message.ReadAt, DateTimeKind.Utc) + _settings.MessageRetention.ToTimeSpan();
}
