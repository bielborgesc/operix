using Moq;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateVariantUseCaseTests
{
    private Mock<IProductRepository> _repo = null!;
    private CreateVariantUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private Product _product = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IProductRepository>();
        _sut = new CreateVariantUseCase(_repo.Object);

        _product = new Product
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Camiseta",
            BasePrice = 49.90m,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Variants = []
        };

        _repo.Setup(r => r.GetByIdAsync(_product.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_product);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        // After update, reload returns the same product instance
        _repo.Setup(r => r.GetByIdAsync(_product.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_product);
    }

    // RN-EST-005: SKU must be unique per company
    [Test]
    public void Create_DuplicateSKU_ThrowsBusinessException()
    {
        _repo.Setup(r => r.ExistsBySKUAsync("SKU-DUPLICADO", _companyId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateVariantRequest("SKU-DUPLICADO", null, 0, 0, true, []);

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _product.Id, request, CancellationToken.None));
    }

    [Test]
    public async Task Create_UniqueSKU_Succeeds()
    {
        _repo.Setup(r => r.ExistsBySKUAsync("SKU-UNICO", _companyId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var request = new CreateVariantRequest("SKU-UNICO", null, 10, 2, true, []);

        await _sut.ExecuteAsync(_companyId, _product.Id, request, CancellationToken.None);

        _repo.Verify(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // SKU is optional — null should skip the uniqueness check
    [Test]
    public async Task Create_NullSKU_Succeeds()
    {
        var request = new CreateVariantRequest(null, null, 0, 0, true, []);

        await _sut.ExecuteAsync(_companyId, _product.Id, request, CancellationToken.None);

        // ExistsBySKUAsync must NOT be called when SKU is null
        _repo.Verify(r => r.ExistsBySKUAsync(
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
