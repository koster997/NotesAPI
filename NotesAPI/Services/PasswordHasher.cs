using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;

namespace NotesApi.Services
{
    public static class PasswordHasher
    {
        public static string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);

            byte[] key = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 100_000,
                numBytesRequested: 32);

            var result = new byte[48];
            Buffer.BlockCopy(salt, 0, result, 0, 16);
            Buffer.BlockCopy(key, 0, result, 16, 32);

            return Convert.ToBase64String(result);
        }

        public static bool Verify(string password, string hashed)
        {
            if (string.IsNullOrEmpty(hashed))
                return false;

            byte[] hashBytes;

            try
            {
                hashBytes = Convert.FromBase64String(hashed);
            }
            catch (FormatException)
            {
                // Jeśli w bazie jest stare hasło w czystym tekście,
                // pozwól na logowanie, jeśli hasło się zgadza 1:1.
                return password == hashed;
            }

            if (hashBytes.Length != 48)
                return false;

            var salt = new byte[16];
            Buffer.BlockCopy(hashBytes, 0, salt, 0, 16);

            var storedSubkey = new byte[32];
            Buffer.BlockCopy(hashBytes, 16, storedSubkey, 0, 32);

            byte[] key = KeyDerivation.Pbkdf2(
                password: password,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: 100_000,
                numBytesRequested: 32);

            return CryptographicOperations.FixedTimeEquals(storedSubkey, key);
        }
    }
}