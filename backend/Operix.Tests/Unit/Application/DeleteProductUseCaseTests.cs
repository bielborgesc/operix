using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class DeleteProductUseCaseTests
{
    private Mock<IProductRepository> _repo = null!;
    private DeleteProductUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private Product _product = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IProductRepository>();
        _sut = new DeleteProductUseCase(_repo.Object);

        _product = new Product
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Produto Teste",
            BasePrice = 50m,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _repo.Setup(r => r.GetByIdAsync(_product.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_product);
        _repo.Setup(r => r.DeleteAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // RN-EST-004: block deletion if there are linked sale items
    [Test]
    public void Delete_ProductWithSaleItems_ThrowsBusinessException()
    {
        _repo.Setup(r => r.HasSaleItemsAsync(_product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _product.Id, CancellationToken.None));
    }

    [Test]
    public async Task Delete_ProductWithoutSaleItems_Succeeds()
    {
        _repo.Setup(r => r.HasSaleItemsAsync(_product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await _sut.ExecuteAsync(_companyId, _product.Id, CancellationToken.None);

        _repo.Verify(r => r.DeleteAsync(_product, It.IsAny<CancellationToken>()), Times.Once);
    }
}
