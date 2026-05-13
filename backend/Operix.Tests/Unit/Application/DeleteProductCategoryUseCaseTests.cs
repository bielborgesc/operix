using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class DeleteProductCategoryUseCaseTests
{
    private Mock<IProductCategoryRepository> _repo = null!;
    private DeleteProductCategoryUseCase _sut = null!;

    private readonly Guid _companyId = Guid.NewGuid();
    private ProductCategory _category = null!;

    [SetUp]
    public void SetUp()
    {
        _repo = new Mock<IProductCategoryRepository>();
        _sut = new DeleteProductCategoryUseCase(_repo.Object);

        _category = new ProductCategory
        {
            Id = Guid.NewGuid(),
            CompanyId = _companyId,
            Name = "Eletrônicos"
        };

        _repo.Setup(r => r.GetByIdAsync(_category.Id, _companyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_category);
        _repo.Setup(r => r.DeleteAsync(It.IsAny<ProductCategory>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    // RN-EST-009: cannot delete a category that has products linked
    [Test]
    public void Delete_CategoryWithProducts_ThrowsBusinessException()
    {
        _repo.Setup(r => r.CountProductsAsync(_category.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(_companyId, _category.Id, CancellationToken.None));
    }

    [Test]
    public async Task Delete_EmptyCategory_Succeeds()
    {
        _repo.Setup(r => r.CountProductsAsync(_category.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        await _sut.ExecuteAsync(_companyId, _category.Id, CancellationToken.None);

        _repo.Verify(r => r.DeleteAsync(_category, It.IsAny<CancellationToken>()), Times.Once);
    }
}
