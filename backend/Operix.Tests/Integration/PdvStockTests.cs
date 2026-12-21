using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Operix.Tests.Integration;

/// <summary>Stock and point of sale over HTTP with a real PostgreSQL: isolation, roles and concurrency.</summary>
[TestFixture]
public class PdvStockTests : IntegrationTestBase
{
    private ApiSession _owner = null!;
    private Guid _companyId;

    [SetUp]
    public async Task CreateProductCompany()
    {
        _owner = await NewUserAsync();
        _companyId = await CreateCompanyAsync(_owner, "Both");
    }

    private static async Task<Guid> CreateCompanyAsync(ApiSession session, string businessType)
    {
        var data = await ApiSession.DataAsync(await session.Http.PostAsJsonAsync("/api/companies",
            new { name = "Loja Teste", segment = "Varejo", phone = "11999990000", businessType }), HttpStatusCode.Created);
        var companyId = data.GetProperty("id").GetGuid();
        session.UseCompany(companyId);
        return companyId;
    }

    /// <summary>Creates a product and puts <paramref name="stock"/> units in its implicit variant.</summary>
    private static async Task<(Guid ProductId, Guid VariantId)> CreateProductAsync(
        ApiSession session, string name = "Camiseta Azul M", decimal price = 40m, decimal stock = 0m)
    {
        var product = await ApiSession.DataAsync(await session.Http.PostAsJsonAsync("/api/products",
            new { name, basePrice = price, isActive = true }), HttpStatusCode.Created);
        var productId = product.GetProperty("id").GetGuid();
        var variantId = product.GetProperty("variants")[0].GetProperty("id").GetGuid();
        if (stock > 0)
            await ApiSession.DataAsync(await session.Http.PostAsJsonAsync(
                $"/api/products/{productId}/variants/{variantId}/stock-adjust",
                new { quantity = stock, type = "In", reason = "Estoque inicial do teste" }));
        return (productId, variantId);
    }

    private static async Task<Guid> OpenRegisterAsync(ApiSession session, decimal openingAmount = 100m) =>
        (await ApiSession.DataAsync(await session.Http.PostAsJsonAsync("/api/cash-register/open",
            new { openingAmount }), HttpStatusCode.Created)).GetProperty("id").GetGuid();

    private static Task<HttpResponseMessage> SellAsync(
        ApiSession session, Guid variantId, decimal quantity, decimal amount, Guid? requestId = null, string method = "Cash") =>
        session.Http.PostAsJsonAsync("/api/sales", new
        {
            requestId = requestId ?? Guid.NewGuid(),
            items = new[] { new { productVariantId = variantId, quantity } },
            payments = new[] { new { method, amount } }
        });

    private static async Task<decimal> StockAsync(ApiSession session, Guid productId) =>
        (await ApiSession.DataAsync(await session.Http.GetAsync($"/api/products/{productId}")))
            .GetProperty("variants")[0].GetProperty("stockQuantity").GetDecimal();

    private static async Task<int> SaleEntriesAsync(ApiSession session) =>
        (await ApiSession.DataAsync(await session.Http.GetAsync("/api/financial?search=Venda%20VD-")))
            .GetProperty("totalCount").GetInt32();

    [Test]
    public async Task ServiceOnlyCompany_CannotUseStockOrPdv()
    {
        var serviceOwner = await NewUserAsync();
        await CreateCompanyAsync(serviceOwner, "ServiceOnly");

        Assert.That((await serviceOwner.Http.GetAsync("/api/products")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await serviceOwner.Http.GetAsync("/api/cash-register/current")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Checkout_MixedPayment_UpdatesStockAndCreatesPaidReceivable()
    {
        var (productId, variantId) = await CreateProductAsync(_owner, stock: 3m);
        await OpenRegisterAsync(_owner);

        var response = await _owner.Http.PostAsJsonAsync("/api/sales", new
        {
            requestId = Guid.NewGuid(),
            items = new[] { new { productVariantId = variantId, quantity = 2m } },
            payments = new[] { new { method = "Pix", amount = 50m }, new { method = "Cash", amount = 30m } }
        });
        var sale = await ApiSession.DataAsync(response, HttpStatusCode.Created);

        Assert.That(sale.GetProperty("number").GetString(), Is.EqualTo("VD-0001"));
        Assert.That(sale.GetProperty("totalAmount").GetDecimal(), Is.EqualTo(80m));
        Assert.That(await StockAsync(_owner, productId), Is.EqualTo(1m));
        var entries = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/financial?search=Venda%20VD-0001"));
        var entry = entries.GetProperty("items")[0];
        Assert.That(entry.GetProperty("status").GetString(), Is.EqualTo("Paid"));
        Assert.That(entry.GetProperty("description").GetString(), Is.EqualTo("Venda VD-0001 — Consumidor Final"));
    }

    [Test]
    public async Task Checkout_SameStockSoldInParallel_NeverGoesNegative()
    {
        var (productId, variantId) = await CreateProductAsync(_owner, stock: 3m);
        await OpenRegisterAsync(_owner);

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SellAsync(_owner, variantId, 1m, 40m)));

        var statuses = responses.Select(r => r.StatusCode).ToList();
        Assert.That(statuses.Count(s => s == HttpStatusCode.Created), Is.EqualTo(3));
        Assert.That(statuses.Count(s => s == HttpStatusCode.UnprocessableEntity), Is.EqualTo(5));
        Assert.That(await StockAsync(_owner, productId), Is.Zero);
        Assert.That(await SaleEntriesAsync(_owner), Is.EqualTo(3));

        var numbers = new List<string>();
        foreach (var response in responses.Where(r => r.StatusCode == HttpStatusCode.Created))
            numbers.Add((await ApiSession.DataAsync(response, HttpStatusCode.Created)).GetProperty("number").GetString()!);
        Assert.That(numbers.Order(), Is.EqualTo(new[] { "VD-0001", "VD-0002", "VD-0003" }));
    }

    [Test]
    public async Task Checkout_DoubleClickWithSameRequestId_SellsOnce()
    {
        var (productId, variantId) = await CreateProductAsync(_owner, stock: 10m);
        await OpenRegisterAsync(_owner);
        var requestId = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SellAsync(_owner, variantId, 1m, 40m, requestId)));

        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.Created), Is.EqualTo(1));
        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.OK), Is.EqualTo(4));
        var ids = new HashSet<Guid>();
        foreach (var response in responses)
            ids.Add((await ApiSession.DataAsync(response, response.StatusCode)).GetProperty("id").GetGuid());
        Assert.That(ids, Has.Count.EqualTo(1));
        Assert.That(await StockAsync(_owner, productId), Is.EqualTo(9m));
        Assert.That(await SaleEntriesAsync(_owner), Is.EqualTo(1));
    }

    [Test]
    public async Task Checkout_InvalidRequests_AreRefused()
    {
        var (_, variantId) = await CreateProductAsync(_owner, stock: 5m);

        var noRegister = await SellAsync(_owner, variantId, 1m, 40m);
        Assert.That(noRegister.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        await OpenRegisterAsync(_owner);
        var withoutRequestId = await _owner.Http.PostAsJsonAsync("/api/sales", new
        {
            items = new[] { new { productVariantId = variantId, quantity = 1m } },
            payments = new[] { new { method = "Cash", amount = 40m } }
        });
        Assert.That(withoutRequestId.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        var fractionOfCent = await _owner.Http.PostAsJsonAsync("/api/sales", new
        {
            requestId = Guid.NewGuid(),
            items = new[] { new { productVariantId = variantId, quantity = 1m } },
            discountAmount = 0.005m,
            payments = new[] { new { method = "Cash", amount = 39.995m } }
        });
        Assert.That(fractionOfCent.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        var short_ = await SellAsync(_owner, variantId, 2m, 70m);
        var body = await ApiSession.BodyAsync(short_);
        Assert.That(short_.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
        Assert.That(body.GetProperty("message").GetString(), Is.EqualTo("Faltam R$ 10,00 para fechar o total."));
    }

    [Test]
    public async Task CashRegister_OpenTwiceInParallel_OnlyOneOpens()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            _owner.Http.PostAsJsonAsync("/api/cash-register/open", new { openingAmount = 50m })));

        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.Created), Is.EqualTo(1));
        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.Conflict), Is.EqualTo(3));
    }

    [Test]
    public async Task CashRegister_ParallelWithdrawals_CannotTakeMoreThanTheBalance()
    {
        var sessionId = await OpenRegisterAsync(_owner, 100m);

        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            _owner.Http.PostAsJsonAsync($"/api/cash-register/{sessionId}/movement", new { type = "Withdrawal", amount = 60m })));

        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(1));
    }

    [Test]
    public async Task CashRegister_CloseReportsDifferenceAndBlocksSalesAndCancellations()
    {
        var (_, variantId) = await CreateProductAsync(_owner, stock: 5m);
        var sessionId = await OpenRegisterAsync(_owner, 100m);
        var sale = await ApiSession.DataAsync(await SellAsync(_owner, variantId, 1m, 40m), HttpStatusCode.Created);
        await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync($"/api/cash-register/{sessionId}/movement",
            new { type = "Deposit", amount = 10m, notes = "Troco" }));

        await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync("/api/cash-register/close", new { closingAmount = 145m }));

        var report = await ApiSession.DataAsync(await _owner.Http.GetAsync($"/api/cash-register/{sessionId}/report"));
        Assert.That(report.GetProperty("expectedCashBalance").GetDecimal(), Is.EqualTo(150m));
        Assert.That(report.GetProperty("difference").GetDecimal(), Is.EqualTo(-5m));
        Assert.That(report.GetProperty("saleCount").GetInt32(), Is.EqualTo(1));

        Assert.That((await _owner.Http.PostAsJsonAsync("/api/cash-register/close", new { closingAmount = 1m })).StatusCode,
            Is.EqualTo(HttpStatusCode.UnprocessableEntity));
        Assert.That((await SellAsync(_owner, variantId, 1m, 40m)).StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
        var saleId = sale.GetProperty("id").GetGuid();
        Assert.That((await _owner.Http.PatchAsync($"/api/sales/{saleId}/cancel", null)).StatusCode,
            Is.EqualTo(HttpStatusCode.UnprocessableEntity));
    }

    [Test]
    public async Task CancelSale_RemovesReceivableKeepsStockAndOnlyOnceInParallel()
    {
        var (productId, variantId) = await CreateProductAsync(_owner, stock: 5m);
        await OpenRegisterAsync(_owner);
        var saleId = (await ApiSession.DataAsync(await SellAsync(_owner, variantId, 2m, 80m), HttpStatusCode.Created))
            .GetProperty("id").GetGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => _owner.Http.PatchAsync($"/api/sales/{saleId}/cancel", null)));

        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.OK), Is.EqualTo(1));
        Assert.That(responses.Count(r => r.StatusCode == HttpStatusCode.UnprocessableEntity), Is.EqualTo(2));
        Assert.That(await SaleEntriesAsync(_owner), Is.Zero);
        Assert.That(await StockAsync(_owner, productId), Is.EqualTo(3m));
    }

    [Test]
    public async Task OtherCompany_GetsNotFoundForEveryRecord()
    {
        var (productId, variantId) = await CreateProductAsync(_owner, stock: 5m);
        var category = await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync("/api/product-categories", new { name = "Roupas" }), HttpStatusCode.Created);
        var categoryId = category.GetProperty("id").GetGuid();
        var sessionId = await OpenRegisterAsync(_owner);
        var saleId = (await ApiSession.DataAsync(await SellAsync(_owner, variantId, 1m, 40m), HttpStatusCode.Created))
            .GetProperty("id").GetGuid();

        var intruder = await NewUserAsync();
        await CreateCompanyAsync(intruder, "Both");
        await OpenRegisterAsync(intruder);
        var http = intruder.Http;

        var responses = new Dictionary<string, HttpResponseMessage>
        {
            ["product"] = await http.GetAsync($"/api/products/{productId}"),
            ["update product"] = await http.PutAsJsonAsync($"/api/products/{productId}", new { name = "X", basePrice = 1m, isActive = true }),
            ["update variant"] = await http.PutAsJsonAsync($"/api/products/{productId}/variants/{variantId}", new { minStockAlert = 0m, isActive = true }),
            ["stock adjust"] = await http.PostAsJsonAsync($"/api/products/{productId}/variants/{variantId}/stock-adjust", new { quantity = 1m, type = "In", reason = "Tentativa" }),
            ["movements"] = await http.GetAsync($"/api/products/{productId}/stock-movements?variantId={variantId}"),
            ["category"] = await http.PutAsJsonAsync($"/api/product-categories/{categoryId}", new { name = "X" }),
            ["product with foreign category"] = await http.PostAsJsonAsync("/api/products", new { name = "X", basePrice = 1m, categoryId }),
            ["sell foreign variant"] = await SellAsync(intruder, variantId, 1m, 40m),
            ["report"] = await http.GetAsync($"/api/cash-register/{sessionId}/report"),
            ["movement"] = await http.PostAsJsonAsync($"/api/cash-register/{sessionId}/movement", new { type = "Deposit", amount = 1m }),
            ["sale"] = await http.GetAsync($"/api/sales/{saleId}"),
            ["cancel"] = await http.PatchAsync($"/api/sales/{saleId}/cancel", null),
            ["pdf"] = await http.GetAsync($"/api/sales/{saleId}/pdf")
        };

        foreach (var (name, response) in responses)
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), name);
        Assert.That(await StockAsync(_owner, productId), Is.EqualTo(4m));
    }

    [Test]
    public async Task Technician_SellsAndManagesStockButOnlySeesOwnSalesAndCannotCancelOrDelete()
    {
        var technician = await NewMemberAsync(_owner, _companyId, "Technician");
        var (productId, variantId) = await CreateProductAsync(technician, stock: 5m);
        await OpenRegisterAsync(technician);

        var ownSale = await ApiSession.DataAsync(await SellAsync(technician, variantId, 1m, 40m), HttpStatusCode.Created);
        var ownerSale = await ApiSession.DataAsync(await SellAsync(_owner, variantId, 1m, 40m), HttpStatusCode.Created);
        var ownerSaleId = ownerSale.GetProperty("id").GetGuid();

        var list = await ApiSession.DataAsync(await technician.Http.GetAsync("/api/sales"));
        Assert.That(list.GetProperty("totalCount").GetInt32(), Is.EqualTo(1));
        Assert.That(list.GetProperty("items")[0].GetProperty("id").GetGuid(), Is.EqualTo(ownSale.GetProperty("id").GetGuid()));
        Assert.That((await technician.Http.GetAsync($"/api/sales/{ownerSaleId}")).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        Assert.That((await technician.Http.PatchAsync($"/api/sales/{ownerSaleId}/cancel", null)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await technician.Http.DeleteAsync($"/api/products/{productId}")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        var ownerList = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/sales"));
        Assert.That(ownerList.GetProperty("totalCount").GetInt32(), Is.EqualTo(2));
    }

    [Test]
    public async Task ProductSearch_IgnoresAccentsAndCase()
    {
        await CreateProductAsync(_owner, name: "Pão de Queijo");
        await CreateProductAsync(_owner, name: "Café");

        var result = await ApiSession.DataAsync(await _owner.Http.GetAsync("/api/products?search=PAO"));

        Assert.That(result.GetProperty("totalCount").GetInt32(), Is.EqualTo(1));
        Assert.That(result.GetProperty("items")[0].GetProperty("name").GetString(), Is.EqualTo("Pão de Queijo"));
    }

    [Test]
    public async Task Variants_DuplicateSkuAndDeletingSoldProductAreRefused()
    {
        var (productId, variantId) = await CreateProductAsync(_owner, stock: 2m);
        await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync($"/api/products/{productId}/variants",
            new { sku = "CAM-001", stockQuantity = 0m, minStockAlert = 0m, isActive = true }), HttpStatusCode.Created);

        var duplicate = await _owner.Http.PostAsJsonAsync($"/api/products/{productId}/variants",
            new { sku = "CAM-001", stockQuantity = 0m, minStockAlert = 0m, isActive = true });
        Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        await OpenRegisterAsync(_owner);
        await ApiSession.DataAsync(await SellAsync(_owner, variantId, 1m, 40m), HttpStatusCode.Created);
        Assert.That((await _owner.Http.DeleteAsync($"/api/products/{productId}")).StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));
    }

    [Test]
    public async Task StockMovements_ExplainTheStock()
    {
        var (productId, variantId) = await CreateProductAsync(_owner, stock: 10m);
        await ApiSession.DataAsync(await _owner.Http.PostAsJsonAsync(
            $"/api/products/{productId}/variants/{variantId}/stock-adjust",
            new { quantity = 4m, type = "Out", reason = "Perda por avaria" }));
        await OpenRegisterAsync(_owner);
        await ApiSession.DataAsync(await SellAsync(_owner, variantId, 1.5m, 60m), HttpStatusCode.Created);

        var tooMuch = await _owner.Http.PostAsJsonAsync($"/api/products/{productId}/variants/{variantId}/stock-adjust",
            new { quantity = 5m, type = "Out", reason = "Perda por avaria" });
        Assert.That(tooMuch.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        var movements = await ApiSession.DataAsync(await _owner.Http.GetAsync($"/api/products/{productId}/stock-movements?variantId={variantId}"));
        var signedTotal = movements.EnumerateArray().Sum(m =>
            m.GetProperty("type").GetString() == "In" ? m.GetProperty("quantity").GetDecimal() : -m.GetProperty("quantity").GetDecimal());
        Assert.That(signedTotal, Is.EqualTo(await StockAsync(_owner, productId)));
        Assert.That(signedTotal, Is.EqualTo(4.5m));
    }
}
