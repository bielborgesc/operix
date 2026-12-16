namespace Operix.Domain.Exceptions;

/// <summary>Raised when the caller's credentials are missing, invalid or revoked.</summary>
public class UnauthorizedException(string message) : Exception(message);
