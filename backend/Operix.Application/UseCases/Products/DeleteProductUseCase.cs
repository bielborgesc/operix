using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

public class DeleteProductUseCase(IProductRepository productRepo)
{
    public async Task ExecuteAsync(Guid companyId, Guid productId, CancellationToken ct = default)
    {
        var product = await productRepo.GetByIdAsync(productId, companyId, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        // RN-EST-004: sold products stay for the sales history; they can only be deactivated.
        if (await productRepo.HasSaleItemsAsync(productId, companyId, ct))
            throw new BusinessException("Produto possui vendas vinculadas. Inative o produto em vez de excluir.");

        await productRepo.DeleteAsync(product, ct);
    }
}
