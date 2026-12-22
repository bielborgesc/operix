using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Financial;

public class MarkAsPaidRequest
{
    [Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)]
    public decimal? PaidAmount { get; set; }
}
