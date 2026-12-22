using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Operix.Infrastructure.Persistence;

public static class DatabaseErrors
{
    public static bool IsUniqueViolation(Exception exception) =>
        exception is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
        || exception is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
