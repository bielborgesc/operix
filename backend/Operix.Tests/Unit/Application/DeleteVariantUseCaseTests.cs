using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class DeleteVariantUseCaseTests
{
    private Mock<IProductRepository> _repo = null!;
    private DeleteVariantUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private Product _product = null!;
    private ProductVariant _variant = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IProductRepository>();
        _sut = new DeleteVariantUseCase(_repo.Object);

        _variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            SKU = "VAR-001",
            StockQuantity = 5,
            IsActive = true
        };

        _product = new Product
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Camiseta P",
            BasePrice = 49.90m,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Variants = [_variant]
        };
        _variant.ProductId = _product.Id;

        _repo.Setup(r => r.GetByIdAsync(_product.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_product);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // RN-EST-004: block deletion if there are linked sale items
    [Test]
    public void Delete_VariantWithSaleItems_ThrowsBusinessException()
    {
        _repo.Setup(r => r.VariantHasSaleItemsAsync(_variant.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _product.Id, _variant.Id, CancellationToken.None));
    }

    [Test]
    public async Task Delete_VariantWithoutSaleItems_Succeeds()
    {
        _repo.Setup(r => r.VariantHasSaleItemsAsync(_variant.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await _sut.ExecuteAsync(_companyId, _product.Id, _variant.Id, CancellationToken.None);

        _repo.Verify(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
