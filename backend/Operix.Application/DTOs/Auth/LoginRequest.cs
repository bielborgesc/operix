using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Auth;

public record LoginRequest(
    [Required, StringLength(FieldLimits.Email)] string Email,
    [Required, StringLength(FieldLimits.Password)] string Password);
