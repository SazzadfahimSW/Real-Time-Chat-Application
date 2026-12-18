using System.Security.Cryptography;
using System.Text;

namespace UserRegistration.Helpers
{
    public static class PasswordHash
    {
        private const string Prefix = "pbkdf2-sha512";
        private const int Iterations = 210_000;
        private const int SaltBytes = 16;
        private const int KeyBytes = 32;

        public static string Create(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltBytes);
            var key = Derive(password, salt, Iterations);

            return string.Join('$', Prefix, Iterations,
                Convert.ToBase64String(salt), Convert.ToBase64String(key));
        }

        public static bool Verify(string password, string? stored, out bool needsUpgrade)
        {
            needsUpgrade = false;

            if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(password))
                return false;

            if (!stored.StartsWith(Prefix + "$", StringComparison.Ordinal))
            {
                if (!LegacyMatches(password, stored)) return false;

                needsUpgrade = true;
                return true;
            }

            var parts = stored.Split('$');

            if (parts.Length != 4) return false;
            if (!int.TryParse(parts[1], out var iterations)) return false;

            byte[] salt, expected;

            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            if (!CryptographicOperations.FixedTimeEquals(Derive(password, salt, iterations), expected))
                return false;

            needsUpgrade = iterations < Iterations;
            return true;
        }

        private static bool LegacyMatches(string password, string stored)
        {
            var legacy = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)))
                .ToLowerInvariant();

            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(legacy),
                Encoding.ASCII.GetBytes(stored.ToLowerInvariant()));
        }

        private static byte[] Derive(string password, byte[] salt, int iterations) =>
            Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password), salt, iterations,
                HashAlgorithmName.SHA512, KeyBytes);
    }
}