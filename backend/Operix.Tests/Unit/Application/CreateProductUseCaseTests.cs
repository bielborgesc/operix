using Moq;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Entities;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class CreateProductUseCaseTests
{
    private Mock<IProductRepository> _repo = null!;
    private CreateProductUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IProductRepository>();
        _sut = new CreateProductUseCase(_repo.Object);

        _repo.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // Decisão P2: ao criar produto, backend cria 1 variante implícita automaticamente
    [Test]
    public async Task Create_ValidProduct_CreatesImplicitVariant()
    {
        var request = new CreateProductRequest(null, "Cabo USB", null, 10m, null, true);

        Product? captured = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((p, _) => captured = p)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, request, CancellationToken.None);

        Assert.That(captured, Is.Not.Null);
        Assert.That(captured!.Variants, Has.Count.EqualTo(1));
        Assert.That(captured.Variants.First().SKU, Is.Null);
        Assert.That(captured.Variants.First().PriceOverride, Is.Null);
    }

    [Test]
    public async Task Create_ValidProduct_SetsIsActiveTrue()
    {
        var request = new CreateProductRequest(null, "Produto Ativo", null, 25m, null, true);

        Product? captured = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((p, _) => captured = p)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, request, CancellationToken.None);

        Assert.That(captured!.IsActive, Is.True);
    }

    [Test]
    public async Task Create_ValidProductWithCategoryId_AssignsCategoryId()
    {
        var categoryId = Guid.NewGuid();
        var request = new CreateProductRequest(categoryId, "Produto com Categoria", null, 15m, null, true);

        Product? captured = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((p, _) => captured = p)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(_companyId, request, CancellationToken.None);

        Assert.That(captured!.CategoryId, Is.EqualTo(categoryId));
    }
}
