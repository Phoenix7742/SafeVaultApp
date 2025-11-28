// Services/BcryptPasswordHasher.cs
using BCrypt.Net;
public class BcryptPasswordHasher : IPasswordHasherService
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    public bool Verify(string hash, string password) => BCrypt.Net.BCrypt.Verify(password, hash);
}