using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Members;

public record AcceptInviteRequest([Required, StringLength(200)] string Token);
