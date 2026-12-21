using Operix.Application.DTOs.Sales;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Operix.Infrastructure.Documents;

public static class SaleReceiptDocument
{
    static SaleReceiptDocument()
    {
        // QuestPDF throws at generation time if no license is configured; do not rely
        // on QuotePdfService having been constructed first in this process
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static readonly string Gray3 = Colors.Grey.Lighten3;
    private static readonly string Gray4 = Colors.Grey.Lighten4;
    private static readonly string BorderColor = Colors.Grey.Medium;
    private static readonly string BorderLight = Colors.Grey.Lighten2;

    public static byte[] Generate(SalePdfData data)
    {
        var sale = data.Sale;
        var clientName = string.IsNullOrWhiteSpace(sale.ClientName)
            ? "Consumidor Final"
            : sale.ClientName;

        var dateTime = (sale.ClosedAt ?? sale.CreatedAt).ToString("dd/MM/yyyy HH:mm");

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                // Use a narrow receipt-style page (80mm wide)
                page.Size(PageSizes.A5);
                page.MarginHorizontal(28);
                page.MarginVertical(24);
                page.DefaultTextStyle(ts => ts.FontSize(9).FontFamily("Arial"));

                // ── CABEÇALHO ─────────────────────────────────────────────
                page.Header().Column(col =>
                {
                    // Company name (large)
                    col.Item().AlignCenter()
                        .Text(data.CompanyName).Bold().FontSize(14);

                    // Address (small)
                    if (!string.IsNullOrWhiteSpace(data.CompanyAddress))
                        col.Item().AlignCenter()
                            .Text(data.CompanyAddress).FontSize(8).FontColor(Colors.Grey.Darken1);

                    // Phone (small)
                    if (!string.IsNullOrWhiteSpace(data.CompanyPhone))
                        col.Item().AlignCenter()
                            .Text(data.CompanyPhone).FontSize(8).FontColor(Colors.Grey.Darken1);

                    // Divider
                    col.Item().PaddingTop(6).LineHorizontal(0.5f).LineColor(BorderColor);
                });

                // ── CONTEÚDO ──────────────────────────────────────────────
                page.Content().PaddingTop(8).Column(col =>
                {
                    // ── Dados da venda ─────────────────────────────────────
                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Text(t =>
                        {
                            t.Span("Nº ").FontSize(9);
                            t.Span(sale.Number).Bold().FontSize(9);
                        });
                        r.RelativeItem().AlignRight().Text(dateTime).FontSize(8).FontColor(Colors.Grey.Darken1);
                    });

                    col.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Atendente: ").FontSize(8);
                        t.Span(data.SoldByUserName).Bold().FontSize(8);
                    });

                    // ── Cliente ───────────────────────────────────────────
                    col.Item().PaddingTop(2).Text(t =>
                    {
                        t.Span("Cliente: ").FontSize(8);
                        t.Span(clientName).Bold().FontSize(8);
                    });

                    // Divider
                    col.Item().PaddingTop(6).LineHorizontal(0.5f).LineColor(BorderColor);

                    // ── Tabela de itens ────────────────────────────────────
                    col.Item().PaddingTop(6).Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);    // Descrição
                            c.ConstantColumn(28);   // Qtd
                            c.ConstantColumn(52);   // Vlr Unit.
                            c.ConstantColumn(52);   // Subtotal
                        });

                        // Header
                        t.Header(h =>
                        {
                            TH(h.Cell(), "Descrição");
                            THR(h.Cell(), "Qtd");
                            THR(h.Cell(), "Vlr Unit.");
                            THR(h.Cell(), "Subtotal");
                        });

                        // Rows
                        foreach (var item in sale.Items)
                        {
                            var desc = string.IsNullOrWhiteSpace(item.VariantDescription)
                                ? item.ProductName
                                : $"{item.ProductName} — {item.VariantDescription}";

                            TD(t.Cell(), desc);
                            TR(t.Cell(), FormatQty(item.Quantity));
                            TR(t.Cell(), Fmt(item.UnitPrice));
                            TR(t.Cell(), Fmt(item.Subtotal));
                        }
                    });

                    // Divider
                    col.Item().PaddingTop(6).LineHorizontal(0.5f).LineColor(BorderColor);

                    // ── Totais ─────────────────────────────────────────────
                    col.Item().PaddingTop(6).Column(totals =>
                    {
                        SumLine(totals, "Subtotal:", Fmt(sale.GrossAmount));

                        if (sale.DiscountAmount > 0)
                            SumLine(totals, "Desconto:", $"-{Fmt(sale.DiscountAmount)}");

                        SumLine(totals, "TOTAL:", Fmt(sale.TotalAmount), isTotal: true);
                    });

                    // ── Formas de pagamento ────────────────────────────────
                    if (sale.Payments.Count > 0)
                    {
                        col.Item().PaddingTop(8).Text("Pagamento:").Bold().FontSize(8);

                        foreach (var payment in sale.Payments)
                        {
                            col.Item().PaddingTop(2).Row(r =>
                            {
                                r.RelativeItem().Text(FormatMethod(payment.Method)).FontSize(8);
                                r.ConstantItem(70).AlignRight().Text(Fmt(payment.Amount)).FontSize(8);
                            });
                        }
                    }
                });

                // ── RODAPÉ ────────────────────────────────────────────────
                page.Footer().Column(col =>
                {
                    col.Item().LineHorizontal(0.5f).LineColor(BorderLight);
                    col.Item().PaddingTop(4).AlignCenter()
                        .Text("Obrigado pela preferência!").Bold().FontSize(9);
                    col.Item().PaddingTop(2).AlignCenter()
                        .Text("Emitido por Operix").FontSize(7).Italic().FontColor(Colors.Grey.Medium);
                });
            });
        }).GeneratePdf();
    }

    // ── Cabeçalhos de tabela ──────────────────────────────────────────────
    private static void TH(IContainer c, string text) =>
        c.Background(Gray4).Border(0.5f).BorderColor(BorderColor)
            .Padding(3).Text(text).Bold().FontSize(8);

    private static void THR(IContainer c, string text) =>
        c.Background(Gray4).Border(0.5f).BorderColor(BorderColor)
            .Padding(3).AlignRight().Text(text).Bold().FontSize(8);

    // ── Células de dados ──────────────────────────────────────────────────
    private static void TD(IContainer c, string text) =>
        c.Border(0.5f).BorderColor(BorderLight).Padding(3).Text(text).FontSize(8);

    private static void TR(IContainer c, string text) =>
        c.Border(0.5f).BorderColor(BorderLight).Padding(3).AlignRight().Text(text).FontSize(8);

    // ── Linha de resumo financeiro ─────────────────────────────────────────
    private static void SumLine(ColumnDescriptor col, string label, string value, bool isTotal = false) =>
        col.Item()
            .Background(isTotal ? Gray4 : Gray3)
            .Border(0.5f).BorderColor(BorderColor)
            .Padding(4).Row(r =>
            {
                r.RelativeItem().AlignRight().Text(label).Bold().FontSize(isTotal ? 10 : 9);
                r.ConstantItem(80).AlignRight().Text(value).Bold().FontSize(isTotal ? 10 : 9);
            });

    // ── Formatação ────────────────────────────────────────────────────────
    private static string Fmt(decimal v) => $"R$ {v:N2}";

    private static string FormatQty(decimal qty) =>
        qty == Math.Floor(qty) ? $"{qty:N0}" : $"{qty:N3}".TrimEnd('0').TrimEnd(',');

    private static string FormatMethod(string method) => method switch
    {
        "Cash"       => "Dinheiro",
        "CreditCard" => "Cartão de Crédito",
        "DebitCard"  => "Cartão de Débito",
        "Pix"        => "Pix",
        _            => method
    };
}
