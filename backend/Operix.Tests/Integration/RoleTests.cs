using System.Net;
using System.Net.Http.Json;

namespace Operix.Tests.Integration;

[TestFixture]
public class RoleTests : IntegrationTestBase
{
    [Test]
    public async Task Technician_CannotUseFinancialQuotesOrWriteClients()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var technician = await NewMemberAsync(owner, companyId, "Technician");

        Assert.That((await technician.Http.GetAsync("/api/financial")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await technician.Http.GetAsync("/api/quotes")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await technician.Http.PostAsJsonAsync("/api/clients", new { name = "x", type = "Individual" })).StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await technician.Http.GetAsync("/api/clients")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Technician_SeesOnlyOwnServiceOrders()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var technician = await NewMemberAsync(owner, companyId, "Technician");
        var clientId = await owner.CreateClientAsync();

        var othersOrder = await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync("/api/service-orders",
            ServiceOrderBody(clientId, assignedToId: null)), HttpStatusCode.Created);
        await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync("/api/service-orders",
            ServiceOrderBody(clientId, technician.UserId)), HttpStatusCode.Created);

        var list = await ApiSession.DataAsync(await technician.Http.GetAsync("/api/service-orders"));
        Assert.That(list.GetProperty("totalCount").GetInt32(), Is.EqualTo(1));
        var otherId = othersOrder.GetProperty("id").GetGuid();
        Assert.That((await technician.Http.GetAsync($"/api/service-orders/{otherId}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Manager_CannotChangeCompanySettings()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var manager = await NewMemberAsync(owner, companyId, "Manager");

        var response = await manager.Http.PutAsJsonAsync($"/api/companies/{companyId}/settings",
            new { quoteDefaultValidityDays = 10, quoteAutoCreateOrder = true, quoteDefaultClientNotes = (string?)null });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task InvalidBody_Returns400WithApiShape()
    {
        var owner = await NewUserAsync();
        await owner.CreateCompanyAsync();

        var response = await owner.Http.PostAsJsonAsync("/api/clients", new { name = new string('x', 500), type = "Individual" });
        var body = await ApiSession.BodyAsync(response);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(body.GetProperty("success").GetBoolean(), Is.False);
        Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Dados inválidos."));
        Assert.That(body.TryGetProperty("data", out _), Is.True);
        Assert.That(body.GetProperty("errors").GetArrayLength(), Is.GreaterThan(0));
    }

    internal static object ServiceOrderBody(Guid clientId, Guid? assignedToId, decimal price = 150m) => new
    {
        clientId,
        assignedToId,
        description = "Troca de tela",
        services = new[] { new { name = "Mão de obra", price } },
        parts = Array.Empty<object>()
    };
}
