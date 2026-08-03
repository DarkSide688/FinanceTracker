using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace FinanceTracker.Services
{
    public static class CryptoService
    {
        private static readonly byte[] FamilySalt = Encoding.UTF8.GetBytes("MiroshaVikaTimurMamaSobachkiKoty");

        public static byte[] GetFamilyKey(string password)
        {
            using var pbkdf2 = new Rfc2898DeriveBytes(password, FamilySalt, 100000, HashAlgorithmName.SHA256);
            return pbkdf2.GetBytes(32);
        }

        public static byte[] Encrypt(string plainText, byte[] key, out byte[] iv)
        {
            using Aes aes = Aes.Create();
            aes.Key = key;
            aes.GenerateIV();
            iv = aes.IV;

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

            using MemoryStream ms = new MemoryStream();
            using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
            using (StreamWriter sw = new StreamWriter(cs))
            {
                sw.Write(plainText);
            }

            return ms.ToArray();
        }

        public static string Decrypt(byte[] cipherText, byte[] key, byte[] iv)
        {
            using Aes aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

            using MemoryStream ms = new MemoryStream(cipherText);
            using CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using StreamReader sr = new StreamReader(cs);

            return sr.ReadToEnd();
        }
    }
}