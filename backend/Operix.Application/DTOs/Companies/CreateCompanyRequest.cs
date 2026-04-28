using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Companies;

public record CreateCompanyRequest(string Name, string Segment, string Phone, BusinessType BusinessType = BusinessType.ServiceOnly);
