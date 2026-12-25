using System.Security.Cryptography;
using System.Text;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Passwords for unattended installations: random generation and the SHA-512 crypt format ($6$) that Linux expects.
/// </summary>
public static class UnattendedPassword
{
    public const int GeneratedLength = 20;

    // No look-alike characters (0/O, 1/l/I), and nothing that needs escaping in XML, YAML, preseed or Kickstart.
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
    private const string CryptAlphabet = "./0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const int CryptRounds = 5000;

    // SHA-256 of the password that earlier versions used by default. It is public, so it is never accepted.
    private const string FormerDefaultSha256 = "CF75470F521ABEE5DA7A598DB5298E8FFF11C6236E9858E62B02F43991425DD6";

    public static string Generate()
    {
        while (true)
        {
            var candidate = RandomNumberGenerator.GetString(Alphabet, GeneratedLength);

            // Windows can require upper case, lower case and digits.
            if (candidate.Any(char.IsAsciiLetterUpper) && candidate.Any(char.IsAsciiLetterLower) && candidate.Any(char.IsAsciiDigit))
            {
                return candidate;
            }
        }
    }

    public static bool IsPubliclyKnown(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password.Trim())));
        return string.Equals(hash, FormerDefaultSha256, StringComparison.Ordinal);
    }

    public static string HashForLinux(string password) =>
        HashForLinux(password, RandomNumberGenerator.GetString(CryptAlphabet, 16));

    /// <summary>SHA-512 crypt with the standard 5000 rounds.</summary>
    public static string HashForLinux(string password, string salt)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentException.ThrowIfNullOrEmpty(salt);

        var key = Encoding.UTF8.GetBytes(password);
        var saltBytes = Encoding.UTF8.GetBytes(salt);

        var alternate = SHA512.HashData([.. key, .. saltBytes, .. key]);
        var buffer = new List<byte>([.. key, .. saltBytes, .. Repeat(alternate, key.Length)]);
        for (var bits = key.Length; bits > 0; bits >>= 1)
        {
            buffer.AddRange((bits & 1) != 0 ? alternate : key);
        }
        var digest = SHA512.HashData(buffer.ToArray());

        var keySequence = Repeat(SHA512.HashData(RepeatWhole(key, key.Length)), key.Length);
        var saltSequence = Repeat(SHA512.HashData(RepeatWhole(saltBytes, 16 + digest[0])), saltBytes.Length);

        for (var round = 0; round < CryptRounds; round++)
        {
            buffer.Clear();
            buffer.AddRange((round & 1) != 0 ? keySequence : digest);
            if (round % 3 != 0) buffer.AddRange(saltSequence);
            if (round % 7 != 0) buffer.AddRange(keySequence);
            buffer.AddRange((round & 1) != 0 ? digest : keySequence);
            digest = SHA512.HashData(buffer.ToArray());
        }

        return $"$6${salt}${EncodeDigest(digest)}";
    }

    private static byte[] Repeat(byte[] source, int length)
    {
        var result = new byte[length];
        for (var i = 0; i < length; i++) result[i] = source[i % source.Length];
        return result;
    }

    private static byte[] RepeatWhole(byte[] source, int times) => Repeat(source, source.Length * times);

    private static string EncodeDigest(byte[] digest)
    {
        var text = new StringBuilder(86);
        int a = 0, b = 21, c = 42;
        for (var i = 0; i < 21; i++)
        {
            Append((digest[a] << 16) | (digest[b] << 8) | digest[c], 4);
            (a, b, c) = (b + 1, c + 1, a + 1);
        }
        Append(digest[63], 2);
        return text.ToString();

        void Append(int value, int count)
        {
            for (var i = 0; i < count; i++, value >>= 6) text.Append(CryptAlphabet[value & 0x3F]);
        }
    }
}