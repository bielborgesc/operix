using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Operix.Tests.Integration;

[TestFixture]
public class BusinessFlowTests : IntegrationTestBase
{
    private ApiSession _owner = null!;
    private Guid _companyId;
    private Guid _clientId;

    [SetUp]
    public async Task CreateCompanyWithClient()
    {
        _owner = await NewUserAsync();
        _companyId = await _owner.CreateCompanyAsync();
        _clientId = await _owner.CreateClientAsync();
    }

    private async Task<JsonElement> CreateQuoteAsync(object? extra = null) =>
        await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync("/api/quotes", new
        {
            clientId = _clientId,
            description = "Revisão completa",
            discount = 10.01m,
            discountType = "Fixed",
            validUntil = DateTime.UtcNow.Date.AddDays(10),
            paymentType = "Installment",
            installmentCount = 3,
            items = new[]
            {
                new { type = "Service", description = "Mão de obra", quantity = 1m, unitPrice = 70m },
                new { type = "Part", description = "Peça", quantity = 2m, unitPrice = 20.25m }
            }
        }), HttpStatusCode.Created);

    private async Task<JsonElement> PatchStatusAsync(string url, string status, HttpStatusCode expected = HttpStatusCode.OK) =>
        await ApiSession.DataAsync(await _owner.Http.PatchAsJsonAsync(url, new { status }), expected);

    [Test]
    public async Task ServiceOrderNumbers_AreSequentialPerCompanyEvenInParallel()
    {
        var creations = Enumerable.Range(0, 8).Select(_ =>
            _owner.Http.PostAsJsonAsync("/api/service-orders", RoleTests.ServiceOrderBody(_clientId, null)));
        var responses = await Task.WhenAll(creations);

        var numbers = new List<string>();
        foreach (var response in responses)
            numbers.Add((await ApiSession.DataAsync(response, HttpStatusCode.Created)).GetProperty("number").GetString()!);

        Assert.That(numbers.Order(), Is.EqualTo(Enumerable.Range(1, 8).Select(n => $"OS-{n:D4}")));
    }

    [Test]
    public async Task ApprovingQuote_WithAutoCreate_PersistsServiceOrderLinkAndTotals()
    {
        await ApiSession.DataAsync(await _owner.Http.PutAsJsonAsync($"/api/companies/{_companyId}/settings",
            new { quoteDefaultValidityDays = 15, quoteAutoCreateOrder = true, quoteDefaultClientNotes = (string?)null }));
        var quote = await CreateQuoteAsync();
        var quoteId = quote.GetProperty("id").GetGuid();
        // 70 + 2 x 20.25 - 10.01
        Assert.That(quote.GetProperty("total").GetDecimal(), Is.EqualTo(100.49m));

        await PatchStatusAsync($"/api/quotes/{quoteId}/status", "Sent");
        await PatchStatusAsync($"/api/quotes/{quoteId}/status", "Approved");

        var reloaded = await ApiSession.DataAsync(await _owner.Http.GetAsync($"/api/quotes/{quoteId}"));
        var orderId = reloaded.GetProperty("serviceOrderId").GetGuid();
        var order = await ApiSession.DataAsync(await _owner.Http.GetAsync($"/api/service-orders/{orderId}"));
        Assert.That(order.GetProperty("totalValue").GetDecimal(), Is.EqualTo(100.49m));
        Assert.That(order.GetProperty("discountAmount").GetDecimal(), Is.EqualTo(10.01m));

        // Completing the order creates the 3 installments without losing a cent.
        await PatchStatusAsync($"/api/service-orders/{orderId}/status", "InProgress");
        await PatchStatusAsync($"/api/service-orders/{orderId}/status", "Completed");
        var entries = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/financial?type=Receivable"));
        var amounts = entries.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("amount").GetDecimal()).Order().ToList();
        Assert.That(amounts, Is.EqualTo(new[] { 33.49m, 33.49m, 33.51m }));
        Assert.That(amounts.Sum(), Is.EqualTo(100.49m));

        // A completed order is final: no second set of receivables.
        await PatchStatusAsync($"/api/service-orders/{orderId}/status", "InProgress", HttpStatusCode.UnprocessableEntity);
    }

    [Test]
    public async Task UpdatingQuote_ReplacesItemsAndKeepsResponsible()
    {
        var quote = await CreateQuoteAsync();
        var quoteId = quote.GetProperty("id").GetGuid();

        var updated = await ApiSession.DataAsync(await _owner.Http.PutAsJsonAsync($"/api/quotes/{quoteId}", new
        {
            description = "Revisão com troca",
            discount = 0m,
            discountType = "Fixed",
            validUntil = DateTime.UtcNow.Date.AddDays(10),
            paymentType = "Cash",
            items = new[]
            {
                new { type = "Service", description = "Diagnóstico", quantity = 1m, unitPrice = 50m },
                new { type = "Part", description = "Bateria", quantity = 1m, unitPrice = 120m },
                new { type = "Part", description = "Cabo", quantity = 3m, unitPrice = 10m }
            }
        }));

        Assert.That(updated.GetProperty("total").GetDecimal(), Is.EqualTo(200m));
        Assert.That(updated.GetProperty("responsibleName").GetString(), Is.Not.Empty);
        var reloaded = await ApiSession.DataAsync(await _owner.Http.GetAsync($"/api/quotes/{quoteId}"));
        Assert.That(reloaded.GetProperty("items").GetArrayLength(), Is.EqualTo(3));
        Assert.That(reloaded.GetProperty("total").GetDecimal(), Is.EqualTo(200m));
    }

    [Test]
    public async Task QuoteItemPriceWithFractionOfCent_Returns422()
    {
        var response = await _owner.Http.PostAsJsonAsync("/api/quotes", new
        {
            clientId = _clientId,
            description = "Revisão",
            discount = 0m,
            discountType = "Fixed",
            items = new[] { new { type = "Part", description = "Peça", quantity = 1m, unitPrice = 20.005m } }
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
    }

    [Test]
    public async Task DeletingClientWithHistory_Returns422AndKeepsData()
    {
        await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync("/api/service-orders",
            RoleTests.ServiceOrderBody(_clientId, null)), HttpStatusCode.Created);

        var response = await _owner.Http.DeleteAsync($"/api/clients/{_clientId}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
        Assert.That((await _owner.Http.GetAsync($"/api/clients/{_clientId}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task PartialPayment_CreatesRemainderAndSummaryCountsPaidPart()
    {
        var dueDate = DateTime.UtcNow.Date.AddDays(5);
        var entry = await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync("/api/financial", new
        {
            type = "Receivable",
            description = "Conserto",
            clientId = _clientId,
            amount = 300m,
            dueDate,
            category = "Serviços"
        }), HttpStatusCode.Created);
        var entryId = entry.GetProperty("id").GetGuid();

        var paid = await ApiSession.DataAsync(await _owner.Http.PatchAsJsonAsync($"/api/financial/{entryId}/pay", new { paidAmount = 100m }));
        Assert.That(paid.GetProperty("status").GetString(), Is.EqualTo("PartiallyPaid"));

        var second = await _owner.Http.PatchAsJsonAsync($"/api/financial/{entryId}/pay", new { paidAmount = 50m });
        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity), "a partially paid entry cannot be paid again");

        var summary = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/financial/summary"));
        Assert.That(summary.GetProperty("receivedAmount").GetDecimal(), Is.EqualTo(100m));
        Assert.That(summary.GetProperty("openAmount").GetDecimal(), Is.EqualTo(200m));
        Assert.That(summary.GetProperty("overdueAmount").GetDecimal(), Is.EqualTo(0m));

        var list = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/financial?search=saldo"));
        var remainder = list.GetProperty("items").EnumerateArray().Single();
        Assert.That(remainder.GetProperty("amount").GetDecimal(), Is.EqualTo(200m));
        Assert.That(remainder.GetProperty("parentEntryId").GetGuid(), Is.EqualTo(entryId));
    }

    [Test]
    public async Task Summary_UsesSameFiltersAsList()
    {
        foreach (var (description, amount) in new[] { ("Aluguel", 1000m), ("Peças", 250.55m) })
        {
            await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync("/api/financial", new
            {
                type = "Payable",
                description,
                amount,
                dueDate = DateTime.UtcNow.Date.AddDays(-2),
                category = "Despesas"
            }), HttpStatusCode.Created);
        }

        var all = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/financial/summary"));
        var filtered = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/financial/summary?search=pe%C3%A7as"));

        Assert.That(all.GetProperty("overdueAmount").GetDecimal(), Is.EqualTo(1250.55m));
        Assert.That(filtered.GetProperty("overdueAmount").GetDecimal(), Is.EqualTo(250.55m));
    }

    [Test]
    public async Task FinancialEntry_WithClientOfAnotherCompany_Returns404()
    {
        var other = await NewUserAsync();
        await other.CreateCompanyAsync();
        var foreignClient = await other.CreateClientAsync();

        var response = await _owner.Http.PostAsJsonAsync("/api/financial", new
        {
            type = "Receivable",
            description = "x",
            clientId = foreignClient,
            amount = 10m,
            dueDate = DateTime.UtcNow.Date,
            category = "Serviços"
        });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
