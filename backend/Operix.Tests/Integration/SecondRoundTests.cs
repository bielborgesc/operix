using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Operix.Tests.Integration;

/// <summary>Technician data limits, authorization order, throttling and input limits.</summary>
[TestFixture]
public class SecondRoundTests : IntegrationTestBase
{
    private static async Task<JsonElement> CreateOrderAsync(ApiSession session, Guid clientId, Guid? assignedToId) =>
        await ApiSession.DataAsync(await session.Http.PostAsJsonAsync("/api/service-orders",
            RoleTests.ServiceOrderBody(clientId, assignedToId)), HttpStatusCode.Created);

    [Test]
    public async Task Technician_SeesOnlyNameAndPhoneOfClientsInOwnOrders()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var technician = await NewMemberAsync(owner, companyId, "Technician");
        var ownClient = await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync("/api/clients",
            new { name = "Cliente do Técnico", type = "Individual", phone = "11988887777", document = "52998224725", email = "c@example.com" }),
            HttpStatusCode.Created);
        var ownClientId = ownClient.GetProperty("id").GetGuid();
        var otherClientId = await owner.CreateClientAsync("Outro Cliente");
        await CreateOrderAsync(owner, ownClientId, technician.UserId);
        await CreateOrderAsync(owner, otherClientId, null);

        var list = await ApiSession.DataAsync(await technician.Http.GetAsync("/api/clients"));
        var item = list.GetProperty("items").EnumerateArray().Single();
        Assert.That(item.EnumerateObject().Select(p => p.Name), Is.EquivalentTo(new[] { "id", "name", "phone" }));
        Assert.That(item.GetProperty("phone").GetString(), Is.EqualTo("11988887777"));

        var single = await ApiSession.DataAsync(await technician.Http.GetAsync($"/api/clients/{ownClientId}"));
        Assert.That(single.TryGetProperty("document", out _), Is.False);
        Assert.That((await technician.Http.GetAsync($"/api/clients/{otherClientId}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        // A document number must not be searchable by a technician.
        var byDocument = await ApiSession.DataAsync(await technician.Http.GetAsync("/api/clients?search=52998224725"));
        Assert.That(byDocument.GetProperty("totalCount").GetInt32(), Is.EqualTo(0));

        // New orders only for clients the technician already serves.
        await CreateOrderAsync(technician, ownClientId, null);
        var forOther = await technician.Http.PostAsJsonAsync("/api/service-orders", RoleTests.ServiceOrderBody(otherClientId, null));
        Assert.That(forOther.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Technician_CannotListMembers()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var technician = await NewMemberAsync(owner, companyId, "Technician");

        var response = await technician.Http.GetAsync($"/api/companies/{companyId}/members");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task AuthorizationIsCheckedBeforeBodyValidation()
    {
        var owner = await NewUserAsync();
        var companyId = await owner.CreateCompanyAsync();
        var technician = await NewMemberAsync(owner, companyId, "Technician");
        var outsider = await NewUserAsync();
        outsider.UseCompany(companyId);

        var byTechnician = await technician.Http.PostAsJsonAsync("/api/financial", new { description = new string('x', 500) });
        var byOutsider = await outsider.Http.PostAsJsonAsync("/api/clients", new { name = "" });

        Assert.That(byTechnician.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That(byOutsider.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task RepeatedWrongPasswords_ForOneEmail_Return429WithRetryAfter()
    {
        var user = await NewUserAsync();
        for (var i = 0; i < OperixApiFactory.FailedLoginsPerEmail; i++)
        {
            var wrong = await user.Http.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = "errada123" });
            Assert.That(wrong.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
        }

        var blocked = await user.Http.PostAsJsonAsync("/api/auth/login", new { email = user.Email.ToUpperInvariant(), password = ApiSession.Password });

        Assert.That(blocked.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(blocked.Headers.RetryAfter?.Delta, Is.GreaterThan(TimeSpan.Zero));
        Assert.That((await ApiSession.BodyAsync(blocked)).GetProperty("success").GetBoolean(), Is.False);

        var otherUser = await NewUserAsync();
        var other = await otherUser.Http.PostAsJsonAsync("/api/auth/login", new { email = otherUser.Email, password = ApiSession.Password });
        Assert.That(other.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task ForgotPassword_OverLimit_AnswersTheSameButSendsNothing()
    {
        var user = await NewUserAsync();
        for (var i = 0; i < OperixApiFactory.PasswordResetsPerEmail; i++)
            await ApiSession.DataAsync(await user.Http.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email }));
        var lastLink = Factory.Emails.LastLinkTo(user.Email);

        var extra = await user.Http.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email });

        Assert.That(extra.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(Factory.Emails.LastLinkTo(user.Email), Is.EqualTo(lastLink));
    }

    [Test]
    public async Task UnknownHost_IsRejected()
    {
        var user = await NewUserAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        request.Headers.Host = "evil.example.com";

        var response = await user.Http.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task FinancialRules_DueDateRangeAndCentsOnPayment()
    {
        var owner = await NewUserAsync();
        await owner.CreateCompanyAsync();

        var absurdDate = await owner.Http.PostAsJsonAsync("/api/financial", new
        {
            type = "Payable",
            description = "Compra",
            amount = 10m,
            dueDate = new DateTime(1990, 1, 1),
            category = "Peças"
        });
        Assert.That(absurdDate.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        var entry = await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync("/api/financial", new
        {
            type = "Payable",
            description = "Compra",
            amount = 100m,
            dueDate = DateTime.UtcNow.Date,
            category = "Peças"
        }), HttpStatusCode.Created);
        var pay = await owner.Http.PatchAsJsonAsync($"/api/financial/{entry.GetProperty("id").GetGuid()}/pay", new { paidAmount = 10.005m });
        Assert.That(pay.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
    }

    [Test]
    public async Task InstallmentQuoteWithoutCount_Returns422()
    {
        var owner = await NewUserAsync();
        await owner.CreateCompanyAsync();
        var clientId = await owner.CreateClientAsync();

        var response = await owner.Http.PostAsJsonAsync("/api/quotes", new
        {
            clientId,
            description = "Revisão",
            discount = 0m,
            discountType = "Fixed",
            paymentType = "Installment",
            items = new[] { new { type = "Service", description = "Mão de obra", quantity = 1m, unitPrice = 100m } }
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
    }

    [Test]
    public async Task Search_IgnoresAccents_InClientsAndFinancial()
    {
        var owner = await NewUserAsync();
        await owner.CreateCompanyAsync();
        await owner.CreateClientAsync("José Antônio");
        await ApiSession.DataAsync(await owner.Http.PostAsJsonAsync("/api/financial", new
        {
            type = "Payable",
            description = "Manutenção do caminhão",
            amount = 10m,
            dueDate = DateTime.UtcNow.Date,
            category = "Peças"
        }), HttpStatusCode.Created);

        var clients = await ApiSession.DataAsync(await owner.Http.GetAsync("/api/clients?search=jose%20antonio"));
        var entries = await ApiSession.DataAsync(await owner.Http.GetAsync("/api/financial?search=manutencao%20do%20caminhao"));
        var summary = await ApiSession.DataAsync(await owner.Http.GetAsync("/api/financial/summary?search=MANUTENCAO"));

        Assert.That(clients.GetProperty("totalCount").GetInt32(), Is.EqualTo(1));
        Assert.That(entries.GetProperty("totalCount").GetInt32(), Is.EqualTo(1));
        Assert.That(summary.GetProperty("openAmount").GetDecimal(), Is.EqualTo(10m));
    }
}

[TestFixture]
public class StartupGuardTests
{
    [Test]
    public void PlaceholderJwtSecret_StopsTheApiFromStarting()
    {
        var connectionString = TestDatabase.ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
            Assert.Ignore($"Set {TestDatabase.ConnectionVariable} to run the integration tests.");

        using var factory = new OperixApiFactory(connectionString, jwtSecret: "troque_por_string_longa_e_aleatoria_aqui");

        var ex = Assert.Catch(() => factory.CreateClient());
        Assert.That(ex!.ToString(), Does.Contain("Jwt:Secret"));
    }
}
