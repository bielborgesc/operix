using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Operix.Application.Helpers;

/// <summary>
/// Random tokens sent to the user (refresh, password reset, invite). Only the hash is stored,
/// so whoever reads the database cannot use the tokens.
/// </summary>
public static class SecureToken
{
    private const int TokenBytes = 32;

    public static string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
