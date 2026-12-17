using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Auth;

public record RegisterRequest(
    [Required, StringLength(FieldLimits.Name)] string Name,
    [Required, EmailAddress, StringLength(FieldLimits.Email)] string Email,
    [Required, StringLength(FieldLimits.Password)] string Password);
