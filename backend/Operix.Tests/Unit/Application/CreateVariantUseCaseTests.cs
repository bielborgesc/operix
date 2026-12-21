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

        _repo.Verify(r => r.AddVariantAsync(It.IsAny<ProductVariant>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // Free-text attribute pairs are resolved (or created) and linked to the variant
    [Test]
    public async Task Create_WithAttributes_ResolvesAndLinksAttributeValues()
    {
        var corAzul = new ProductAttributeValue { Id = Guid.NewGuid(), Value = "Azul" };
        var tamanhoM = new ProductAttributeValue { Id = Guid.NewGuid(), Value = "M" };
        _repo.Setup(r => r.GetOrCreateAttributeValueAsync(_companyId, "Cor", "Azul", It.IsAny<CancellationToken>()))
            .ReturnsAsync(corAzul);
        _repo.Setup(r => r.GetOrCreateAttributeValueAsync(_companyId, "Tamanho", "M", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tamanhoM);

        ProductVariant? captured = null;
        _repo.Setup(r => r.AddVariantAsync(It.IsAny<ProductVariant>(), It.IsAny<CancellationToken>()))
            .Callback<ProductVariant, CancellationToken>((v, _) => captured = v)
            .Returns(Task.CompletedTask);

        var request = new CreateVariantRequest(null, null, 5, 0, true,
            [new VariantAttributeInput("Cor", "Azul"), new VariantAttributeInput("Tamanho", "M")]);

        await _sut.ExecuteAsync(_companyId, _product.Id, request, CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.AttributeValues.Select(av => av.ProductAttributeValueId),
            Is.EquivalentTo(new[] { corAzul.Id, tamanhoM.Id }));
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
        _repo.Verify(r => r.AddVariantAsync(It.IsAny<ProductVariant>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
