namespace PoorMansHSM.Relay;

/// <summary>
/// Protects the values with the Android Keystore or the Windows user account
/// </summary>
public class MauiSecretStore : ISecretStore
{
	public async Task<string?> GetAsync(string name)
	{
		try
		{
			return await SecureStorage.Default.GetAsync(name);
		}
		catch (Exception)
		{
			// The value can no longer be decrypted. The user has to sign in again.
			SecureStorage.Default.Remove(name);
			return null;
		}
	}

	public Task SetAsync(string name, string value) => SecureStorage.Default.SetAsync(name, value);

	public void Remove(string name) => SecureStorage.Default.Remove(name);
}
