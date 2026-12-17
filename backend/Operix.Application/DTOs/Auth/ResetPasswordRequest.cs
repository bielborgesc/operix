using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Auth;

public record ResetPasswordRequest(
    [Required, StringLength(FieldLimits.Token)] string Token,
    [Required, StringLength(FieldLimits.Password)] string NewPassword);
