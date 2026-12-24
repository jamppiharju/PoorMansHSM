using PoorMansHSM.Domain.Entities;

namespace PoorMansHSM.Domain.Interfaces;

public interface IContactService
{
    Task<IReadOnlyList<Contact>> GetAllAsync();

    Task<Contact?> FindByPublicKeyAsync(string publicKey);

    /// <exception cref="InvalidOperationException">The name is taken, or the text is not a public key</exception>
    Task<Contact> AddAsync(string name, string keyAlias, string publicKey);

    /// <summary>
    /// Encrypts a message that only the contact can read
    /// </summary>
    /// <returns>The text to put in a QR code</returns>
    Task<string> EncryptMessageAsync(Contact contact, string message);

    Task DeleteAsync(Contact contact);
}
