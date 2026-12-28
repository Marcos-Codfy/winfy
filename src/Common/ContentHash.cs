using System;
using System.Security.Cryptography;
using System.Text;

namespace Winfy.Common
{
    /// <summary>Resumo curto de um conteúdo, para reconhecer imagens e textos iguais.</summary>
    static class ContentHash
    {
        public static string Of(string text)
        {
            return Of(Encoding.UTF8.GetBytes(text));
        }

        public static string Of(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").Substring(0, 12).ToLowerInvariant();
        }
    }
}
