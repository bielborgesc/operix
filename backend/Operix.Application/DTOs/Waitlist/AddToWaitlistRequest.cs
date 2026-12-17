using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Waitlist;

public record AddToWaitlistRequest([Required, EmailAddress, StringLength(FieldLimits.Email)] string Email);
