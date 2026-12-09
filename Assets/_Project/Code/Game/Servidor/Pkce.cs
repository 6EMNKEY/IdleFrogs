using System;
using System.Security.Cryptography;
using System.Text;

namespace IdleFrogs.Game
{
    // PKCE (RFC 7636): el verificador es queda al mòbil i només el repte
    // (el seu SHA-256) viatja amb l'enllaç d'Apple o Google.
    public static class Pkce
    {
        public static string Verificador()
        {
            var bytes = new byte[48];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Base64Url(bytes);
        }

        public static string Repte(string verificador)
        {
            using (var sha = SHA256.Create())
                return Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verificador)));
        }

        // El nonce de Sign in with Apple: Apple rep el hash (hex) i Supabase el text.
        public static string Sha256Hex(string text)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                var sb = new StringBuilder(h.Length * 2);
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        private static string Base64Url(byte[] b) =>
            Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        // El "code" (o l'error) de l'enllaç de tornada: idlefrogs://auth?code=... (o #error=...).
        public static string Parametre(string url, string nom)
        {
            if (string.IsNullOrEmpty(url)) return null;
            int i = url.IndexOfAny(new[] { '?', '#' });
            if (i < 0) return null;
            foreach (string part in url.Substring(i + 1).Split('&', '#', '?'))
            {
                int igual = part.IndexOf('=');
                if (igual <= 0) continue;
                if (part.Substring(0, igual) == nom) return Uri.UnescapeDataString(part.Substring(igual + 1).Replace('+', ' '));
            }
            return null;
        }
    }
}
