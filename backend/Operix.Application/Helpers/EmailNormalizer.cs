using System.Net.Mail;
using Operix.Domain.Exceptions;

namespace Operix.Application.Helpers;

public static class EmailNormalizer
{
    public const int MaxLength = 254;

    /// <summary>Validates and returns the e-mail trimmed and in lower case, the form stored in the database.</summary>
    public static string Normalize(string? email)
    {
        var trimmed = email?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > MaxLength || !MailAddress.TryCreate(trimmed, out var parsed) || parsed.Address != trimmed)
            throw new BusinessException("E-mail inválido.");
        return trimmed.ToLowerInvariant();
    }
}
