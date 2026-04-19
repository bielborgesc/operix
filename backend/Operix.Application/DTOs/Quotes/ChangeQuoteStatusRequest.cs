using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Quotes;

public record ChangeQuoteStatusRequest(QuoteStatus Status);
