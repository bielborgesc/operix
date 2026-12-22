namespace Operix.Domain.Exceptions;

/// <summary>Raised when the record changed between being read and being written.</summary>
public class ConflictException(string message) : Exception(message);
