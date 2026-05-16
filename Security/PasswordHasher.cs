using System.Security.Cryptography;

namespace FilmTicketBackend.Api.Security;

public class PasswordHasher
{
    public void CreatePasswordHash(string password, out string saltBase64, out string hashBase64)
    {
        using var rng = RandomNumberGenerator.Create();
        byte[] salt = new byte[16];
        rng.GetBytes(salt);

        using var derive = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256);
        byte[] hash = derive.GetBytes(32);

        saltBase64 = Convert.ToBase64String(salt);
        hashBase64 = Convert.ToBase64String(hash);
    }

    public bool Verify(string password, string saltBase64, string hashBase64)
    {
        byte[] salt = Convert.FromBase64String(saltBase64);
        byte[] expectedHash = Convert.FromBase64String(hashBase64);

        using var derive = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256);
        byte[] actualHash = derive.GetBytes(32);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}

