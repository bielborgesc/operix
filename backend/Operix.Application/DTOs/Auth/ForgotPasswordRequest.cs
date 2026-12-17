using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Auth;

public record ForgotPasswordRequest([Required, StringLength(FieldLimits.Email)] string Email);
