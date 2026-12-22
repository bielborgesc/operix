using Moq;
using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ProductUseCaseTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    private Mock<IProductRepository> _products = null!;
    private Mock<IProductCategoryRepository> _categories = null!;
    private Mock<IProductVariantRepository> _variants = null!;
    private Mock<IStockMovementRepository> _movements = null!;
    private ImmediateUnitOfWork _unitOfWork = null!;
    private Product _product = null!;

    private CompanyRequester Requester => new(_companyId, _userId, CompanyRole.Technician);
    private CompanyRequester Owner => new(_companyId, _userId, CompanyRole.Owner);
    private ProductVariant Variant => _product.Variants.Single();

    [SetUp]
    public void SetUp()
    {
        _products = new Mock<IProductRepository>();
        _categories = new Mock<IProductCategoryRepository>();
        _variants = new Mock<IProductVariantRepository>();
        _movements = new Mock<IStockMovementRepository>();
        _unitOfWork = new ImmediateUnitOfWork();

        _product = Product.Create(_companyId, null, "Camiseta", null, 40m, null, true, Now);
        Variant.StockQuantity = 10m;
        _products.Setup(r => r.GetByIdAsync(_product.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(_product);
        _variants.Setup(r => r.TryChangeStockAsync(Variant.Id, _companyId, It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Test]
    public void CreateProduct_CategoryOfAnotherCompany_ThrowsNotFound()
    {
        var sut = new CreateProductUseCase(_products.Object, _categories.Object);
        var request = new CreateProductRequest(Guid.NewGuid(), "Boné", null, 30m, null);

        Assert.ThrowsAsync<NotFoundException>(() => sut.ExecuteAsync(Owner, request));
        _products.Verify(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateProduct_Valid_SavesProductWithImplicitVariant()
    {
        var sut = new CreateProductUseCase(_products.Object, _categories.Object);
        Product? saved = null;
        _products.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((p, _) => saved = p);

        var response = await sut.ExecuteAsync(Owner, new CreateProductRequest(null, " Boné ", null, 30m, 12m));

        Assert.That(saved!.CompanyId, Is.EqualTo(_companyId));
        Assert.That(response.Name, Is.EqualTo("Boné"));
        Assert.That(response.Variants, Has.Count.EqualTo(1));
    }

    [Test]
    public void UpdateProduct_UnknownProduct_ThrowsNotFound()
    {
        var sut = new UpdateProductUseCase(_products.Object, _categories.Object);

        Assert.ThrowsAsync<NotFoundException>(() =>
            sut.ExecuteAsync(Owner, Guid.NewGuid(), new UpdateProductRequest(null, "X", null, 1m, null)));
    }

    [Test]
    public void DeleteProduct_WithSales_ThrowsAndKeepsProduct()
    {
        _products.Setup(r => r.HasSaleItemsAsync(_product.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var sut = new DeleteProductUseCase(_products.Object);

        Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(_companyId, _product.Id));
        _products.Verify(r => r.DeleteAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void DeleteCategory_WithProducts_ThrowsWithCount()
    {
        var category = new ProductCategory { Id = Guid.NewGuid(), CompanyId = _companyId, Name = "Roupas" };
        _categories.Setup(r => r.GetByIdAsync(category.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(category);
        _categories.Setup(r => r.CountProductsAsync(category.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(3);
        var sut = new DeleteProductCategoryUseCase(_categories.Object);

        var error = Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(_companyId, category.Id));
        Assert.That(error!.Message, Is.EqualTo("Não é possível excluir: 3 produtos usam esta categoria."));
    }

    [Test]
    public void CreateVariant_DuplicateSku_Throws()
    {
        _products.Setup(r => r.ExistsBySkuAsync("CAM-001", _companyId, null, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var sut = new CreateVariantUseCase(_products.Object, _movements.Object, _unitOfWork);
        var request = new CreateVariantRequest(" cam-001 ", null, 0m, 0m, true, null);

        var error = Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(Requester, _product.Id, request));
        Assert.That(error!.Message, Is.EqualTo("SKU já utilizado por outro produto."));
    }

    [Test]
    public async Task CreateVariant_WithInitialStock_RecordsInitialMovementInTheSameTransaction()
    {
        ProductVariant? added = null;
        _products.Setup(r => r.AddVariantAsync(It.IsAny<ProductVariant>(), It.IsAny<CancellationToken>()))
            .Callback<ProductVariant, CancellationToken>((v, _) => added = v);
        List<StockMovement> recorded = [];
        _movements.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<StockMovement>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<StockMovement>, CancellationToken>((m, _) => recorded.AddRange(m));
        var sut = new CreateVariantUseCase(_products.Object, _movements.Object, _unitOfWork);

        await sut.ExecuteAsync(Requester, _product.Id, new CreateVariantRequest(null, 45m, 7m, 1m, true, null));

        Assert.That(added!.StockQuantity, Is.EqualTo(7m));
        Assert.That(added.CompanyId, Is.EqualTo(_companyId));
        var movement = recorded.Single();
        Assert.That(movement.Type, Is.EqualTo(StockMovementType.In));
        Assert.That(movement.Reason, Is.EqualTo(StockMovement.InitialStockReason));
        Assert.That(_unitOfWork.Calls, Is.EqualTo(1));
    }

    [Test]
    public async Task UpdateVariant_NewStockQuantity_AppliesDifferenceAsCorrection()
    {
        var sut = new UpdateVariantUseCase(_products.Object, _variants.Object, _movements.Object, _unitOfWork);

        await sut.ExecuteAsync(Requester, _product.Id, Variant.Id, new UpdateVariantRequest(null, null, 6m, 0m, true, null));

        _variants.Verify(r => r.TryChangeStockAsync(Variant.Id, _companyId, -4m, It.IsAny<CancellationToken>()), Times.Once);
        _movements.Verify(r => r.AddRangeAsync(
            It.Is<IEnumerable<StockMovement>>(m => m.Single().Reason == StockMovement.CorrectionReason),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task UpdateVariant_WithoutStockQuantity_LeavesStockAlone()
    {
        var sut = new UpdateVariantUseCase(_products.Object, _variants.Object, _movements.Object, _unitOfWork);

        await sut.ExecuteAsync(Requester, _product.Id, Variant.Id, new UpdateVariantRequest("SKU-9", null, null, 0m, true, null));

        _variants.Verify(r => r.TryChangeStockAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.That(Variant.SKU, Is.EqualTo("SKU-9"));
    }

    [Test]
    public void DeleteVariant_LastVariant_Throws()
    {
        var sut = new DeleteVariantUseCase(_products.Object);

        Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(Owner, _product.Id, Variant.Id));
        _products.Verify(r => r.RemoveVariantAsync(It.IsAny<ProductVariant>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void AdjustStock_VariantOfAnotherProduct_ThrowsNotFound()
    {
        var sut = new AdjustStockUseCase(_products.Object, _variants.Object, _movements.Object, _unitOfWork);

        Assert.ThrowsAsync<NotFoundException>(() => sut.ExecuteAsync(Requester, _product.Id, Guid.NewGuid(),
            new StockAdjustRequest(1m, StockMovementType.In, "Recebimento")));
    }

    [Test]
    public async Task AdjustStock_In_IncrementsAtomicallyAndRecordsMovement()
    {
        var sut = new AdjustStockUseCase(_products.Object, _variants.Object, _movements.Object, _unitOfWork);

        var response = await sut.ExecuteAsync(Requester, _product.Id, Variant.Id,
            new StockAdjustRequest(5m, StockMovementType.In, "Recebimento de fornecedor"));

        _variants.Verify(r => r.TryChangeStockAsync(Variant.Id, _companyId, 5m, It.IsAny<CancellationToken>()), Times.Once);
        _movements.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<StockMovement>>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(response.Reason, Is.EqualTo("Recebimento de fornecedor"));
    }

    [Test]
    public void AdjustStock_OutWhenStockWasTakenMeanwhile_ThrowsWithStoredStockAndRecordsNothing()
    {
        _variants.Setup(r => r.TryChangeStockAsync(Variant.Id, _companyId, -8m, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _variants.Setup(r => r.GetStockAsync(Variant.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(2m);
        var sut = new AdjustStockUseCase(_products.Object, _variants.Object, _movements.Object, _unitOfWork);

        var error = Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(Requester, _product.Id, Variant.Id,
            new StockAdjustRequest(8m, StockMovementType.Out, "Perda por avaria")));

        Assert.That(error!.Message, Is.EqualTo("Estoque insuficiente para 'Camiseta' — disponível: 2."));
        _movements.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<StockMovement>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ProductResponse_ForTechnician_HidesCostPrice()
    {
        _product.CostPrice = 15m;
        var sut = new GetProductByIdUseCase(_products.Object);

        Assert.That((await sut.ExecuteAsync(Requester, _product.Id)).CostPrice, Is.Null);
        Assert.That((await sut.ExecuteAsync(Owner, _product.Id)).CostPrice, Is.EqualTo(15m));
    }

    [Test]
    public async Task UpdateProduct_ByTechnician_KeepsTheCostPriceTheyCannotSee()
    {
        _product.CostPrice = 15m;
        var sut = new UpdateProductUseCase(_products.Object, _categories.Object);

        await sut.ExecuteAsync(Requester, _product.Id, new UpdateProductRequest(null, "Camiseta", null, 45m, null));

        Assert.That(_product.CostPrice, Is.EqualTo(15m));
        Assert.That(_product.BasePrice, Is.EqualTo(45m));
    }

    [Test]
    public async Task CreateProduct_ByTechnician_IgnoresCostPrice()
    {
        Product? saved = null;
        _products.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((p, _) => saved = p);
        var sut = new CreateProductUseCase(_products.Object, _categories.Object);

        await sut.ExecuteAsync(Requester, new CreateProductRequest(null, "Boné", null, 30m, 12m));

        Assert.That(saved!.CostPrice, Is.Null);
    }

    [Test]
    public void CreateCategory_NameAlreadyUsedIgnoringCaseAndAccents_Throws()
    {
        _categories.Setup(r => r.NameExistsAsync("Acessórios", _companyId, null, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var sut = new CreateProductCategoryUseCase(_categories.Object);

        var error = Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(_companyId, new ProductCategoryRequest(" Acessórios ")));
        Assert.That(error!.Message, Is.EqualTo("Já existe uma categoria com esse nome."));
    }

    [Test]
    public void CreateVariant_SameAttributeTwice_Throws()
    {
        var sut = new CreateVariantUseCase(_products.Object, _movements.Object, _unitOfWork);
        var request = new CreateVariantRequest(null, null, 0m, 0m, true,
            [new VariantAttributeInput("Cor", "Azul"), new VariantAttributeInput(" côr ", "Verde")]);

        var error = Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(Requester, _product.Id, request));
        Assert.That(error!.Message, Is.EqualTo("Atributo repetido na variante: côr."));
    }

    [Test]
    public async Task CreateVariant_FirstRealVariant_ReplacesUnusedImplicitVariant()
    {
        Variant.StockQuantity = 0m;
        var implicitVariant = Variant;
        var sut = new CreateVariantUseCase(_products.Object, _movements.Object, _unitOfWork);

        await sut.ExecuteAsync(Requester, _product.Id, new CreateVariantRequest("AZ-M", null, 0m, 0m, true, null));

        _products.Verify(r => r.RemoveVariantAsync(implicitVariant, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateVariant_ImplicitVariantWithHistory_IsKept()
    {
        Variant.StockQuantity = 0m;
        _products.Setup(r => r.VariantHasHistoryAsync(Variant.Id, _companyId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var sut = new CreateVariantUseCase(_products.Object, _movements.Object, _unitOfWork);

        await sut.ExecuteAsync(Requester, _product.Id, new CreateVariantRequest("AZ-M", null, 0m, 0m, true, null));

        _products.Verify(r => r.RemoveVariantAsync(It.IsAny<ProductVariant>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
