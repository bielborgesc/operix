namespace Operix.API.Common;

/// <summary>Every response body, success or error, follows the shape { success, message, data }.</summary>
public static class ApiResponse
{
    public static object Ok(string message, object? data = null) =>
        new { success = true, message, data };

    public static object Error(string message, IEnumerable<string>? errors = null, string? detail = null) =>
        new { success = false, message, data = (object?)null, errors = errors ?? [], detail };
}
