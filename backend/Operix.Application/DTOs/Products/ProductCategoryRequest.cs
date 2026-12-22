using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Products;

public record ProductCategoryRequest([Required, StringLength(FieldLimits.ShortText)] string Name);
