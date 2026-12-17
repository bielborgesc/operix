using System.Net;
using System.Net.Http.Json;

namespace Operix.Tests.Integration;

[TestFixture]
public class TenantIsolationTests : IntegrationTestBase
{
    [Test]
    public async Task CompanyHeaderOfCompanyUserDoesNotBelongTo_Returns403()
    {
        var victim = await NewUserAsync();
        var victimCompany = await victim.CreateCompanyAsync();
        var attacker = await NewUserAsync();
        await attacker.CreateCompanyAsync();

        attacker.UseCompany(victimCompany);

        Assert.That((await attacker.Http.GetAsync("/api/clients")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await attacker.Http.GetAsync("/api/financial/summary")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await attacker.Http.PostAsJsonAsync("/api/clients", new { name = "x", type = "Individual" })).StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task MissingCompanyHeader_Returns400()
    {
        var user = await NewUserAsync();
        await user.CreateCompanyAsync();
        user.ClearCompany();

        var response = await user.Http.GetAsync("/api/service-orders");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await ApiSession.BodyAsync(response)).GetProperty("success").GetBoolean(), Is.False);
    }

    [Test]
    public async Task InvalidCompanyHeader_Returns400()
    {
        var user = await NewUserAsync();
        user.UseRawCompanyHeader("not-a-guid");

        Assert.That((await user.Http.GetAsync("/api/dashboard")).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task WithoutToken_Returns401()
    {
        var user = await NewUserAsync();
        user.Http.DefaultRequestHeaders.Authorization = null;

        Assert.That((await user.Http.GetAsync("/api/clients")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task RemovedMember_LosesAccess()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var manager = await NewMemberAsync(owner, companyId, "Manager");
        Assert.That((await manager.Http.GetAsync("/api/clients")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var members = await ApiSession.DataAsync(await owner.Http.GetAsync($"/api/companies/{companyId}/members"));
        var memberId = members.EnumerateArray().Single(m => m.GetProperty("userEmail").GetString() == manager.Email).GetProperty("id").GetGuid();
        await ApiSession.DataAsync(await owner.Http.DeleteAsync($"/api/companies/{companyId}/members/{memberId}"));

        Assert.That((await manager.Http.GetAsync("/api/clients")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task SettingsOfAnotherCompany_Returns403()
    {
        var victim = await NewUserAsync();
        var victimCompany = await victim.CreateCompanyAsync();
        var attacker = await NewUserAsync();

        var response = await attacker.Http.GetAsync($"/api/companies/{victimCompany}/settings");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task ResourceIdFromAnotherCompany_Returns404()
    {
        var victim = await NewUserAsync();
        await victim.CreateCompanyAsync();
        var victimClient = await victim.CreateClientAsync();
        var attacker = await NewUserAsync();
        await attacker.CreateCompanyAsync();

        Assert.That((await attacker.Http.GetAsync($"/api/clients/{victimClient}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await attacker.Http.DeleteAsync($"/api/clients/{victimClient}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
