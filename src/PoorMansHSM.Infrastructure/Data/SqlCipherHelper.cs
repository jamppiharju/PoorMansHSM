using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PoorMansHSM.Infrastructure.Data;

/// <summary>
/// Helper for configuring SQLCipher encrypted database
/// </summary>
public static class SqlCipherHelper
{
    /// <summary>
    /// Configures DbContext options with SQLCipher encryption
    /// </summary>
    /// <param name="dbPath">Path to the database file</param>
    /// <param name="password">Encryption password (should be securely generated/stored)</param>
    public static DbContextOptions<HsmDbContext> ConfigureEncryptedDatabase(string dbPath, string password)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Password = password
        }.ToString();

        var optionsBuilder = new DbContextOptionsBuilder<HsmDbContext>();
        optionsBuilder.UseSqlite(connectionString);

        return optionsBuilder.Options;
    }

    /// <summary>
    /// Creates an encrypted SQLite connection with SQLCipher
    /// </summary>
    public static SqliteConnection CreateEncryptedConnection(string dbPath, string password)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Password = password
        }.ToString();

        var connection = new SqliteConnection(connectionString);
        
        // Set SQLCipher pragmas for enhanced security
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            // Use PBKDF2 with 256,000 iterations (SQLCipher 4.x default)
            command.CommandText = "PRAGMA cipher_page_size = 4096;";
            command.ExecuteNonQuery();
            
            command.CommandText = "PRAGMA kdf_iter = 256000;";
            command.ExecuteNonQuery();
            
            command.CommandText = "PRAGMA cipher_hmac_algorithm = HMAC_SHA512;";
            command.ExecuteNonQuery();
            
            command.CommandText = "PRAGMA cipher_kdf_algorithm = PBKDF2_HMAC_SHA512;";
            command.ExecuteNonQuery();
        }

        return connection;
    }

    /// <summary>
    /// Generates a secure random password for database encryption
    /// Should be stored securely using Android Keystore or similar
    /// </summary>
    public static string GenerateDatabasePassword()
    {
        var bytes = new byte[32]; // 256-bit key
        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }
        return Convert.ToBase64String(bytes);
    }
}
