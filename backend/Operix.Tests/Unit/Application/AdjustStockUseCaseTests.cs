using Moq;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class AdjustStockUseCaseTests
{
    private Mock<IProductRepository> _productRepo = null!;
    private Mock<IStockMovementRepository> _movementRepo = null!;
    private AdjustStockUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private Product _product = null!;
    private ProductVariant _variant = null!;

    [SetUp]
    public void SetUp()
    {
        _productRepo = new Mock<IProductRepository>();
        _movementRepo = new Mock<IStockMovementRepository>();
        _sut = new AdjustStockUseCase(_productRepo.Object, _movementRepo.Object);

        _variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            StockQuantity = 10m,
            IsActive = true
        };

        _product = new Product
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Produto Teste",
            BasePrice = 20m,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Variants = [_variant]
        };
        _variant.ProductId = _product.Id;

        _productRepo.Setup(r => r.GetByIdAsync(_product.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_product);
        _productRepo.Setup(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task Adjust_In_IncreasesStockQuantity()
    {
        var request = new StockAdjustRequest(5m, StockMovementType.In, "Compra de reposição");

        await _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None);

        Assert.That(_variant.StockQuantity, Is.EqualTo(15m));
    }

    [Test]
    public async Task Adjust_Out_DecreasesStockQuantity()
    {
        var request = new StockAdjustRequest(3m, StockMovementType.Out, "Venda balcão");

        await _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None);

        Assert.That(_variant.StockQuantity, Is.EqualTo(7m));
    }

    // RN-EST-002: stock cannot go below zero
    [Test]
    public void Adjust_Out_WouldGoNegative_ThrowsBusinessException()
    {
        var request = new StockAdjustRequest(15m, StockMovementType.Out, "Retirada grande");

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None));
    }

    // Tirar exatamente o que tem (resultado = 0) deve ser permitido
    [Test]
    public async Task Adjust_Out_ExactZero_Succeeds()
    {
        var request = new StockAdjustRequest(10m, StockMovementType.Out, "Saída completa");

        await _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None);

        Assert.That(_variant.StockQuantity, Is.EqualTo(0m));
    }

    // RN-EST-003: Reason is mandatory
    [Test]
    public void Adjust_EmptyReason_ThrowsBusinessException()
    {
        var request = new StockAdjustRequest(2m, StockMovementType.In, "   ");

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None));
    }

    // RN-EST-003: Reason minimum 5 chars
    [Test]
    public void Adjust_ShortReason_ThrowsBusinessException()
    {
        var request = new StockAdjustRequest(2m, StockMovementType.In, "Ok");

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None));
    }

    // Valid adjustment must persist a StockMovement record
    [Test]
    public async Task Adjust_ValidReason_CreatesStockMovement()
    {
        var request = new StockAdjustRequest(2m, StockMovementType.In, "Entrada NF-12345");

        await _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None);

        _movementRepo.Verify(r => r.AddAsync(
            It.Is<StockMovement>(m =>
                m.ProductVariantId == _variant.Id &&
                m.Type == StockMovementType.In &&
                m.Quantity == 2m &&
                m.CompanyId == _companyId &&
                m.CreatedByUserId == _userId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // Decimal quantities (e.g. 0.5 kg) must be accepted
    [Test]
    public async Task Adjust_Decimal_Quantity_Succeeds()
    {
        var request = new StockAdjustRequest(0.5m, StockMovementType.In, "Venda fracionada");

        await _sut.ExecuteAsync(_companyId, _userId, _product.Id, _variant.Id, request, CancellationToken.None);

        Assert.That(_variant.StockQuantity, Is.EqualTo(10.5m));
    }
}
