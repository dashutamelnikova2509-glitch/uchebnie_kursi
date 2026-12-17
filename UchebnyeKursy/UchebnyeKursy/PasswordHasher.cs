
using System;
using System.Security.Cryptography;

namespace UchebnyeKursy
{
    public static class PasswordHasher
    {
        private const int Iterations = 120000;

        public static string Hash(string password)
        {
            byte[] salt = new byte[16];

            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(salt);
            }

            byte[] hash;

            using (var pbkdf2 = new Rfc2898DeriveBytes(
                password, salt, Iterations))
            {
                hash = pbkdf2.GetBytes(32);
            }

            return "PBKDF2$" + Iterations + "$" +
                   Convert.ToBase64String(salt) + "$" +
                   Convert.ToBase64String(hash);
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(stored))
                return false;

            if (!stored.StartsWith("PBKDF2$"))
                return password == stored;

            try
            {
                string[] parts = stored.Split('$');

                if (parts.Length != 4)
                    return false;

                int iterations = int.Parse(parts[1]);

                if (iterations < 1 || iterations > 1000000)
                    return false;

                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);

                using (var pbkdf2 = new Rfc2898DeriveBytes(
                    password, salt, iterations))
                {
                    byte[] actual = pbkdf2.GetBytes(expected.Length);

                    return FixedTimeEquals(actual, expected);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;

            int difference = 0;

            for (int i = 0; i < a.Length; i++)
                difference |= a[i] ^ b[i];

            return difference == 0;
        }
    }
}
