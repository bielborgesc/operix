using Microsoft.Extensions.Options;
using Operix.Application.Interfaces;

namespace Operix.Infrastructure.Services;

public class AppOptions
{
    public const string SectionName = "App";

    /// <summary>Public address of the frontend, used in links sent by e-mail.</summary>
    public string FrontendUrl { get; set; } = string.Empty;
}

public class LinkBuilder(IOptions<AppOptions> options) : ILinkBuilder
{
    private readonly string _frontendUrl = options.Value.FrontendUrl.TrimEnd('/');

    public string PasswordResetLink(string token) => $"{_frontendUrl}/reset-password?token={Uri.EscapeDataString(token)}";

    public string InviteLink(string token) => $"{_frontendUrl}/invite?token={Uri.EscapeDataString(token)}";
}
