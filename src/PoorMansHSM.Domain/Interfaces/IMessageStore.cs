using PoorMansHSM.Domain.Entities;

namespace PoorMansHSM.Domain.Interfaces;

public interface IMessageStore
{
    /// <summary>
    /// Deletes messages that have been kept long enough, and returns the rest with the newest first
    /// </summary>
    Task<IReadOnlyList<SavedMessage>> GetAllAsync();

    /// <summary>
    /// Keeps a message that was just read, if the settings say so. Reading it again does not extend the time.
    /// </summary>
    /// <returns>The saved message, or null if it is not kept</returns>
    Task<SavedMessage?> SaveAsync(string keyAlias, string encryptedData);

    Task DeleteAsync(SavedMessage message);

    DateTime GetDeletionTime(SavedMessage message);
}
