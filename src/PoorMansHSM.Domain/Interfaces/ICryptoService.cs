namespace PoorMansHSM.Domain.Interfaces;

public interface ICryptoService
{
    /// <summary>
    /// Generates a new RSA key pair
    /// </summary>
    /// <param name="alias">Alias for the key pair</param>
    /// <returns>The generated key pair</returns>
    Task<Entities.KeyPair> GenerateKeyPairAsync(string alias);

    /// <summary>
    /// Retrieves a key pair by its alias
    /// </summary>
    Task<Entities.KeyPair?> GetKeyPairByAliasAsync(string alias);

    /// <summary>
    /// Retrieves all key pairs
    /// </summary>
    Task<IEnumerable<Entities.KeyPair>> GetAllKeyPairsAsync();

    /// <summary>
    /// Decrypts data using the private key from the specified key pair
    /// </summary>
    Task<string> DecryptAsync(string alias, string encryptedData);

    /// <summary>
    /// Encrypts data using the public key from the specified key pair
    /// </summary>
    Task<string> EncryptAsync(string alias, string data);

    /// <summary>
    /// Permanently deletes a key pair
    /// </summary>
    Task DeleteKeyPairAsync(string alias);
}

