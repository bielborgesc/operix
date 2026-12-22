namespace Operix.Application.Interfaces;

/// <summary>Builds the frontend links sent by e-mail. The base URL comes from configuration, never from the request.</summary>
public interface ILinkBuilder
{
    string PasswordResetLink(string token);
    string InviteLink(string token);
}
