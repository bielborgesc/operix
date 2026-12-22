namespace Operix.Application.DTOs.Members;

/// <summary>
/// The invite link, returned only to the owner who created it, so it can be shared by hand.
/// Only the token hash is stored; this response is the one place the raw link exists.
/// </summary>
public record InviteLinkResponse(string InviteLink);
