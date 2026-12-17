using Operix.Domain.Exceptions;

namespace Operix.Application.Helpers;

public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public static void EnsureValid(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength)
            throw new BusinessException($"Senha deve ter no mínimo {MinLength} caracteres.");
        if (password.Length > MaxLength)
            throw new BusinessException($"Senha deve ter no máximo {MaxLength} caracteres.");
        if (!password.Any(char.IsDigit))
            throw new BusinessException("Senha deve conter ao menos 1 número.");
    }
}
