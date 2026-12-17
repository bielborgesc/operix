using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Quotes;

public record ChangeQuoteStatusRequest([EnumDataType(typeof(QuoteStatus))] QuoteStatus Status);
