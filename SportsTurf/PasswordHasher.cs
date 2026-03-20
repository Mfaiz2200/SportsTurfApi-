using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace SportsTurf
{
    public static class PasswordHasher
    {
        public static string HashPassword(string password)      //encrypts the password
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        public static bool VerifyPassword(string enteredPassword, string storedHash)  //to checks the password is corrent with hash.
        {
            string hashOfInput = HashPassword(enteredPassword);
            return hashOfInput.Equals(storedHash);
        }
    }
}
