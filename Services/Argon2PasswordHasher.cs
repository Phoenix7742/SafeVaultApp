// Services/Argon2PasswordHasher.cs
using Konscious.Security.Cryptography;
using System.Security.Cryptography;
using System.Text;

public class Argon2PasswordHasher : IPasswordHasherService
{
    // Store result as: base64(salt) + ":" + base64(hash)
    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var argon = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = 2,
            Iterations = 3,
            MemorySize = 1 << 16 // 64 MB
        };
        var hash = argon.GetBytes(32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }

    public bool Verify(string stored, string password)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);

        var argon = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = 2,
            Iterations = 3,
            MemorySize = 1 << 16
        };
        var hash = argon.GetBytes(expected.Length);
        return CryptographicOperations.FixedTimeEquals(hash, expected);
    }
}