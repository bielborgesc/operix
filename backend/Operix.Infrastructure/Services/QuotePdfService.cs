using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Operix.Infrastructure.Services;

public class QuotePdfService : IQuotePdfService
{
    static QuotePdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(Quote quote)
    {
        var subtotal = quote.Items.Sum(i => i.Subtotal);
        var discountValue = quote.DiscountType == DiscountType.Percentage
            ? subtotal * (quote.Discount / 100)
            : quote.Discount;
        var total = subtotal - discountValue;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(t => t.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(quote.Company?.Name ?? "Empresa").Bold().FontSize(16);
                            if (!string.IsNullOrEmpty(quote.Company?.Phone))
                                c.Item().Text(quote.Company.Phone);
                            if (!string.IsNullOrEmpty(quote.Company?.Email))
                                c.Item().Text(quote.Company.Email);
                        });
                        row.ConstantItem(150).AlignRight().Column(c =>
                        {
                            c.Item().Text($"ORÇAMENTO {quote.Number}").Bold().FontSize(14);
                            c.Item().Text($"Emitido: {quote.CreatedAt:dd/MM/yyyy}");
                            c.Item().Text($"Válido até: {quote.ValidUntil:dd/MM/yyyy}");
                        });
                    });
                    col.Item().PaddingTop(8).BorderBottom(1).BorderColor(Colors.Grey.Medium);
                });

                page.Content().PaddingTop(16).Column(col =>
                {
                    col.Item().Text("CLIENTE").Bold().FontSize(11);
                    col.Item().Text(quote.Client?.Name ?? "—");
                    if (!string.IsNullOrEmpty(quote.Client?.Phone))
                        col.Item().Text(quote.Client.Phone);

                    col.Item().PaddingTop(12).Text("DESCRIÇÃO").Bold().FontSize(11);
                    col.Item().Text(quote.Description);

                    if (quote.Items.Any(i => i.Type == QuoteItemType.Service))
                    {
                        col.Item().PaddingTop(12).Text("SERVIÇOS").Bold().FontSize(11);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c => { c.RelativeColumn(4); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                            table.Header(h =>
                            {
                                h.Cell().Text("Descrição").Bold();
                                h.Cell().AlignRight().Text("Qtd").Bold();
                                h.Cell().AlignRight().Text("Unit.").Bold();
                                h.Cell().AlignRight().Text("Total").Bold();
                            });
                            foreach (var item in quote.Items.Where(i => i.Type == QuoteItemType.Service))
                            {
                                table.Cell().Text(item.Description);
                                table.Cell().AlignRight().Text(item.Quantity.ToString("G29"));
                                table.Cell().AlignRight().Text($"R$ {item.UnitPrice:N2}");
                                table.Cell().AlignRight().Text($"R$ {item.Subtotal:N2}");
                            }
                        });
                    }

                    if (quote.Items.Any(i => i.Type == QuoteItemType.Part))
                    {
                        col.Item().PaddingTop(12).Text("PEÇAS E MATERIAIS").Bold().FontSize(11);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c => { c.RelativeColumn(4); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                            table.Header(h =>
                            {
                                h.Cell().Text("Descrição").Bold();
                                h.Cell().AlignRight().Text("Qtd").Bold();
                                h.Cell().AlignRight().Text("Unit.").Bold();
                                h.Cell().AlignRight().Text("Total").Bold();
                            });
                            foreach (var item in quote.Items.Where(i => i.Type == QuoteItemType.Part))
                            {
                                table.Cell().Text(item.Description);
                                table.Cell().AlignRight().Text(item.Quantity.ToString("G29"));
                                table.Cell().AlignRight().Text($"R$ {item.UnitPrice:N2}");
                                table.Cell().AlignRight().Text($"R$ {item.Subtotal:N2}");
                            }
                        });
                    }

                    col.Item().PaddingTop(12).AlignRight().Column(c =>
                    {
                        c.Item().Text($"Subtotal: R$ {subtotal:N2}");
                        if (quote.Discount > 0)
                            c.Item().Text($"Desconto: -R$ {discountValue:N2}");
                        c.Item().Text($"TOTAL: R$ {total:N2}").Bold().FontSize(12);
                    });

                    if (!string.IsNullOrEmpty(quote.ClientNotes))
                    {
                        col.Item().PaddingTop(16).Text("OBSERVAÇÕES").Bold().FontSize(11);
                        col.Item().Text(quote.ClientNotes);
                    }

                    col.Item().PaddingTop(24).Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Darken2).Height(30);
                            c.Item().Text("Assinatura do cliente");
                        });
                        row.ConstantItem(40);
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Darken2).Height(30);
                            c.Item().Text("Data");
                        });
                    });
                });

                page.Footer().AlignCenter()
                    .Text("Emitido por Operix").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        }).GeneratePdf();
    }
}
