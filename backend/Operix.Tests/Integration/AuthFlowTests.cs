using System.Net;
using System.Net.Http.Json;

namespace Operix.Tests.Integration;

[TestFixture]
public class AuthFlowTests : IntegrationTestBase
{
    [Test]
    public async Task Refresh_RotatesAndReuseOfOldTokenReturns401AndKillsFamily()
    {
        var user = await NewUserAsync();
        var first = user.RefreshToken!;

        var rotated = await user.RefreshAsync(first);
        await user.AcceptAuthResponseAsync(rotated);
        var second = user.RefreshToken!;
        Assert.That(second, Is.Not.EqualTo(first));

        Assert.That((await user.RefreshAsync(first)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        // Reuse looks like theft, so the newer token of the same family stops working too.
        Assert.That((await user.RefreshAsync(second)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Refresh_InvalidOrMissingToken_Returns401()
    {
        var user = await NewUserAsync();

        Assert.That((await user.RefreshAsync("forged")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var noCookie = await user.Http.PostAsync("/api/auth/refresh", null);
        Assert.That(noCookie.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Logout_RevokesRefreshToken()
    {
        var user = await NewUserAsync();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Add("Cookie", $"refreshToken={user.RefreshToken}");
        await user.Http.SendAsync(request);

        Assert.That((await user.RefreshAsync()).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Login_WrongPassword_Returns422WithGenericMessage()
    {
        var user = await NewUserAsync();

        var wrongPassword = await user.Http.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "errada123" });
        var unknownEmail = await user.Http.PostAsJsonAsync("/api/auth/login", new { email = ApiSession.NewEmail(), password = "errada123" });

        Assert.That(wrongPassword.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
        Assert.That((await ApiSession.BodyAsync(wrongPassword)).GetProperty("message").GetString(),
            Is.EqualTo((await ApiSession.BodyAsync(unknownEmail)).GetProperty("message").GetString()));
    }

    [Test]
    public async Task Register_EmailInOtherCase_IsDuplicate()
    {
        var user = await NewUserAsync();

        var response = await user.Http.PostAsJsonAsync("/api/auth/register",
            new { name = "Outra", email = user.Email.ToUpperInvariant(), password = ApiSession.Password });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
    }

    [Test]
    public async Task ResetPassword_LinkPointsToFrontendAndTokenWorksOnce()
    {
        var user = await NewUserAsync();
        await user.Http.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email });

        var link = Factory.Emails.LastLinkTo(user.Email);
        Assert.That(link, Does.StartWith($"{OperixApiFactory.FrontendUrl}/reset-password?token="));
        var token = Factory.Emails.LastTokenTo(user.Email);

        var reset = await user.Http.PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = "novaSenha456" });
        await ApiSession.DataAsync(reset);
        var again = await user.Http.PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = "outraSenha789" });

        Assert.That(again.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
        Assert.That((await user.RefreshAsync()).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "reset must end old sessions");
        var login = await user.Http.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "novaSenha456" });
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task AcceptInvite_WithAnotherUsersAccount_Returns403()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var invitedEmail = ApiSession.NewEmail("invited");
        await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync($"/api/companies/{companyId}/members/invite",
            new { email = invitedEmail, role = "Manager" }));
        var link = Factory.Emails.LastLinkTo(invitedEmail);
        Assert.That(link, Does.StartWith($"{OperixApiFactory.FrontendUrl}/invite?token="));
        var token = Factory.Emails.LastTokenTo(invitedEmail);

        var intruder = await NewUserAsync();
        var response = await intruder.Http.PostAsJsonAsync("/api/companies/invites/accept", new { token });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await ApiSession.BodyAsync(response)).GetProperty("message").GetString(), Does.Contain("e-mail"));

        // The invited person can still accept after signing up with the invited address.
        var invited = await NewUserAsync(invitedEmail);
        await ApiSession.DataAsync(await invited.Http.PostAsJsonAsync("/api/companies/invites/accept", new { token }));
        invited.UseCompany(companyId);
        Assert.That((await invited.Http.GetAsync("/api/quotes")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task InviteLink_IsReturnedToOwnerAndRegeneratingInvalidatesThePreviousOne()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var invitedEmail = ApiSession.NewEmail("invited");

        var created = await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync($"/api/companies/{companyId}/members/invite",
            new { email = invitedEmail, role = "Technician" }));
        var firstLink = created.GetProperty("inviteLink").GetString()!;
        Assert.That(firstLink, Does.StartWith($"{OperixApiFactory.FrontendUrl}/invite?token="));

        var members = await ApiSession.DataAsync(await owner.Http.GetAsync($"/api/companies/{companyId}/members"));
        var inviteId = members.EnumerateArray().Single(m => m.GetProperty("userEmail").GetString() == invitedEmail).GetProperty("id").GetGuid();
        var regenerated = await ApiSession.DataAsync(await owner.Http.PostAsync($"/api/companies/{companyId}/members/{inviteId}/invite-link", null));
        var secondLink = regenerated.GetProperty("inviteLink").GetString()!;
        Assert.That(secondLink, Is.Not.EqualTo(firstLink));

        var invited = await NewUserAsync(invitedEmail);
        var oldAttempt = await invited.Http.PostAsJsonAsync("/api/companies/invites/accept", new { token = TokenOf(firstLink) });
        Assert.That(oldAttempt.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        await ApiSession.DataAsync(await invited.Http.PostAsJsonAsync("/api/companies/invites/accept", new { token = TokenOf(secondLink) }));
    }

    [Test]
    public async Task ParallelInvitesToTheSameEmail_CreateOnePendingMember()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var invitedEmail = ApiSession.NewEmail("parallel");

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(i => owner.Http.PostAsJsonAsync(
            $"/api/companies/{companyId}/members/invite",
            new { email = i % 2 == 0 ? invitedEmail : invitedEmail.ToUpperInvariant(), role = "Technician" })));

        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.OK), Is.GreaterThanOrEqualTo(1));
        Assert.That(responses.All(r => r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict), Is.True);
        foreach (var conflict in responses.Where(r => r.StatusCode == HttpStatusCode.Conflict))
            Assert.That((await ApiSession.BodyAsync(conflict)).GetProperty("message").GetString(),
                Is.EqualTo("Já existe um convite em andamento para este e-mail. Atualize a lista de membros."));

        var members = await ApiSession.DataAsync(await owner.Http.GetAsync($"/api/companies/{companyId}/members"));
        Assert.That(members.EnumerateArray().Count(m => m.GetProperty("userEmail").GetString() == invitedEmail), Is.EqualTo(1));
    }

    [Test]
    public async Task RegenerateInviteLink_ByManagerOrOtherCompany_Returns403()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var manager = await NewMemberAsync(owner, companyId, "Manager");
        var invitedEmail = ApiSession.NewEmail("invited");
        await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync($"/api/companies/{companyId}/members/invite",
            new { email = invitedEmail, role = "Technician" }));
        var members = await ApiSession.DataAsync(await owner.Http.GetAsync($"/api/companies/{companyId}/members"));
        var inviteId = members.EnumerateArray().Single(m => m.GetProperty("userEmail").GetString() == invitedEmail).GetProperty("id").GetGuid();
        var outsider = await NewUserAsync();

        var byManager = await manager.Http.PostAsync($"/api/companies/{companyId}/members/{inviteId}/invite-link", null);
        var byOutsider = await outsider.Http.PostAsync($"/api/companies/{companyId}/members/{inviteId}/invite-link", null);

        Assert.That(byManager.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(byOutsider.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await ApiSession.BodyAsync(byManager)).GetProperty("data").ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
    }

    private static string TokenOf(string link) => new Uri(link).Query.Split("token=")[1];

    [Test]
    public async Task AcceptInvite_Anonymous_Returns401()
    {
        var user = await NewUserAsync();
        user.Http.DefaultRequestHeaders.Authorization = null;

        var response = await user.Http.PostAsJsonAsync("/api/companies/invites/accept", new { token = "x" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }
}
