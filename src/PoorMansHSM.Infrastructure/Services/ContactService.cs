using System.Text;
using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Domain;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Infrastructure.Services;

public class ContactService : IContactService
{
    private readonly HsmDbContext _context;
    private readonly INetworkGuard _networkGuard;
    private readonly ISecurityAuditLogger _auditLogger;

    public ContactService(HsmDbContext context, INetworkGuard networkGuard, ISecurityAuditLogger auditLogger)
    {
        _context = context;
        _networkGuard = networkGuard;
        _auditLogger = auditLogger;
    }

    public async Task<IReadOnlyList<Contact>> GetAllAsync() =>
        await _context.Contacts.OrderBy(c => c.Name).ToListAsync();

    public Task<Contact?> FindByPublicKeyAsync(string publicKey) =>
        _context.Contacts.FirstOrDefaultAsync(c => c.PublicKey == publicKey);

    public async Task<Contact> AddAsync(string name, string keyAlias, string publicKey)
    {
        if (!PublicKeyCipher.IsPublicKey(publicKey))
            throw new InvalidOperationException("This is not a public key.");
        if (await _context.Contacts.AnyAsync(c => c.Name == name))
            throw new InvalidOperationException($"You already have a contact named '{name}'. Choose another name.");

        var contact = new Contact
        {
            Name = name,
            KeyAlias = keyAlias,
            PublicKey = publicKey,
            CreatedAt = DateTime.UtcNow
        };
        _context.Contacts.Add(contact);
        await _context.SaveChangesAsync();
        return contact;
    }

    public async Task<string> EncryptMessageAsync(Contact contact, string message)
    {
        _networkGuard.EnsureOffline();

        var length = Encoding.UTF8.GetByteCount(message);
        var maxLength = PublicKeyCipher.GetMaxMessageBytes(contact.PublicKey);
        if (length > maxLength)
            throw new InvalidOperationException($"The message is too long ({length} of {maxLength} bytes).");

        var encrypted = PublicKeyCipher.Encrypt(contact.PublicKey, message);
        await _auditLogger.LogKeyAccessAsync(contact.KeyAlias, "Encrypt", true);
        return AliasedPayload.Format(contact.KeyAlias, encrypted);
    }

    public async Task DeleteAsync(Contact contact)
    {
        _context.Contacts.Remove(contact);
        await _context.SaveChangesAsync();
    }
}
