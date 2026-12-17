using System.Net.Http.Json;
namespace Operix.Tests.Integration;

public abstract class IntegrationTestBase
{
    protected OperixApiFactory Factory = null!;
    private readonly List<ApiSession> _sessions = [];

    [SetUp]
    public void RequireDatabase()
    {
        if (IntegrationSetup.Factory is null)
            Assert.Ignore($"Set {TestDatabase.ConnectionVariable} to run the integration tests.");
        Factory = IntegrationSetup.Factory;
    }

    [TearDown]
    public void DisposeSessions()
    {
        foreach (var session in _sessions)
            session.Dispose();
        _sessions.Clear();
    }

    protected async Task<ApiSession> NewUserAsync(string? email = null)
    {
        var session = await ApiSession.RegisterAsync(Factory, email);
        _sessions.Add(session);
        return session;
    }

    /// <summary>Invites a new user into the owner's company with the given role and returns their session.</summary>
    protected async Task<ApiSession> NewMemberAsync(ApiSession owner, Guid companyId, string role)
    {
        var member = await NewUserAsync();
        var invite = await owner.Http.PostAsJsonAsync($"/api/companies/{companyId}/members/invite", new { email = member.Email, role });
        await ApiSession.DataAsync(invite);

        var token = Factory.Emails.LastTokenTo(member.Email);
        var accept = await member.Http.PostAsJsonAsync("/api/companies/invites/accept", new { token });
        await ApiSession.DataAsync(accept);
        member.UseCompany(companyId);
        return member;
    }
}
