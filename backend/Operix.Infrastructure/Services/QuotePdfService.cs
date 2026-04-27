using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.ValueObjects;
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

    private static readonly string Gray3 = Colors.Grey.Lighten3;
    private static readonly string Gray4 = Colors.Grey.Lighten4;
    private static readonly string BorderColor = Colors.Grey.Medium;
    private static readonly string BorderLight = Colors.Grey.Lighten2;

    public byte[] Generate(Quote quote)
    {
        var products = quote.Items
            .Where(i => i.Type == QuoteItemType.Part)
            .OrderBy(i => i.Description)
            .ToList();

        var services = quote.Items
            .Where(i => i.Type == QuoteItemType.Service)
            .OrderBy(i => i.Description)
            .ToList();

        var productsTotal = products.Sum(i => i.Subtotal);
        var servicesTotal = services.Sum(i => i.Subtotal);
        var subtotal = productsTotal + servicesTotal;

        var discountValue = quote.DiscountType == DiscountType.Percentage
            ? subtotal * (quote.Discount / 100m)
            : quote.Discount;
        var total = subtotal - discountValue;

        var company = quote.Company;
        var client  = quote.Client;

        byte[]? logo = null;
        if (!string.IsNullOrWhiteSpace(company?.LogoUrl) && company.LogoUrl.StartsWith("data:image"))
        {
            var idx = company.LogoUrl.IndexOf(',');
            if (idx >= 0)
            {
                try { logo = Convert.FromBase64String(company.LogoUrl[(idx + 1)..]); }
                catch { /* logo inválido — ignora */ }
            }
        }

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginHorizontal(36);
                page.MarginVertical(28);
                page.DefaultTextStyle(ts => ts.FontSize(9).FontFamily("Arial"));

                // ── CABEÇALHO ─────────────────────────────────────────────
                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        if (logo != null)
                            row.ConstantItem(58).PaddingRight(8).Image(logo).FitArea();

                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text(company?.Name ?? "Empresa").Bold().FontSize(13);
                            if (!string.IsNullOrWhiteSpace(company?.Document))
                                c.Item().Text($"CNPJ: {company.Document}").FontSize(8);
                            var st = FormatStreet(company?.Address);
                            if (st.Length > 0)
                                c.Item().Text(st).FontSize(8);
                            var cl = FormatCityLine(company?.Address);
                            if (cl.Length > 0)
                                c.Item().Text(cl).FontSize(8);
                        });

                        row.ConstantItem(170).Column(c =>
                        {
                            if (!string.IsNullOrWhiteSpace(company?.Phone))
                                c.Item().AlignRight().Text(company!.Phone).FontSize(8);
                            if (!string.IsNullOrWhiteSpace(company?.Email))
                                c.Item().AlignRight().Text(company!.Email).FontSize(8);
                            c.Item().PaddingTop(3).AlignRight()
                                .Text(t =>
                                {
                                    t.Span("Vendedor: ").FontSize(8);
                                    t.Span(quote.Responsible?.Name ?? "—").Bold().FontSize(8);
                                });
                        });
                    });

                    col.Item().PaddingTop(6).LineHorizontal(0.5f).LineColor(BorderColor);
                });

                // ── CONTEÚDO ──────────────────────────────────────────────
                page.Content().PaddingTop(10).Column(col =>
                {
                    // Barra de título
                    col.Item()
                        .Background(Gray3).Border(0.5f).BorderColor(BorderColor)
                        .Padding(7).Row(r =>
                        {
                            r.RelativeItem().Text($"ORÇAMENTO Nº {quote.Number}").Bold().FontSize(11);
                            r.ConstantItem(80).AlignRight()
                                .Text(quote.CreatedAt.ToString("dd/MM/yyyy")).Bold().FontSize(11);
                        });

                    // Descrição
                    if (!string.IsNullOrWhiteSpace(quote.Description))
                        col.Item().PaddingTop(8).Text(quote.Description.ToUpper()).FontSize(9);

                    // Validade
                    col.Item().PaddingTop(6)
                        .Background(Gray3).Border(0.5f).BorderColor(BorderColor)
                        .Padding(6).Text(t =>
                        {
                            t.Span("VÁLIDO ATÉ: ").Bold().FontSize(9);
                            t.Span(quote.ValidUntil.ToString("dd/MM/yyyy")).Bold().FontSize(9);
                        });

                    // ── DADOS DO CLIENTE ────────────────────────────────
                    SectionHeader(col, "DADOS DO CLIENTE");
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(72);
                            c.RelativeColumn();
                            c.ConstantColumn(84);
                            c.RelativeColumn();
                        });

                        CL(t, "Razão social:", client?.Name ?? "—");
                        CV(t, "Nome fantasia:", client?.Name ?? "—");
                        CL(t, "CNPJ/CPF:", client?.Document ?? "—");
                        CV(t, "Endereço:", FormatStreet(client?.Address));
                        CL(t, "CEP:", client?.Address?.ZipCode ?? "—");
                        CV(t, "Cidade/UF:", FormatCity(client?.Address));
                        CL(t, "Telefone:", client?.Phone ?? "—");
                        CV(t, "E-mail:", client?.Email ?? "—");
                    });

                    // ── PRODUTOS ────────────────────────────────────────
                    if (products.Count > 0)
                    {
                        SectionHeader(col, "PRODUTOS");
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(28);
                                c.RelativeColumn();
                                c.ConstantColumn(30);
                                c.ConstantColumn(44);
                                c.ConstantColumn(66);
                                c.ConstantColumn(66);
                            });

                            t.Header(h =>
                            {
                                TH(h.Cell(), "ITEM");
                                TH(h.Cell(), "NOME");
                                THR(h.Cell(), "UND.");
                                THR(h.Cell(), "QTD.");
                                THR(h.Cell(), "VL. UNIT.");
                                THR(h.Cell(), "TOTAL");
                            });

                            for (var i = 0; i < products.Count; i++)
                            {
                                var item = products[i];
                                TC(t.Cell(), (i + 1).ToString());
                                TD(t.Cell(), item.Description);
                                TR(t.Cell(), "UN");
                                TR(t.Cell(), $"{item.Quantity:N2}");
                                TR(t.Cell(), Fmt(item.UnitPrice));
                                TR(t.Cell(), Fmt(item.Subtotal));
                            }

                            // total row
                            t.Cell().ColumnSpan(5)
                                .Background(Gray4).Border(0.5f).BorderColor(BorderColor)
                                .Padding(4).AlignRight()
                                .Text("TOTAL PRODUTOS").Bold().FontSize(8);
                            t.Cell()
                                .Background(Gray4).Border(0.5f).BorderColor(BorderColor)
                                .Padding(4).AlignRight()
                                .Text(Fmt(productsTotal)).Bold().FontSize(8);
                        });
                    }

                    // ── SERVIÇOS ────────────────────────────────────────
                    if (services.Count > 0)
                    {
                        SectionHeader(col, "SERVIÇOS");
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(28);
                                c.RelativeColumn();
                                c.ConstantColumn(44);
                                c.ConstantColumn(66);
                                c.ConstantColumn(66);
                            });

                            t.Header(h =>
                            {
                                TH(h.Cell(), "ITEM");
                                TH(h.Cell(), "NOME");
                                THR(h.Cell(), "QTD.");
                                THR(h.Cell(), "VL. UNIT.");
                                THR(h.Cell(), "TOTAL");
                            });

                            for (var i = 0; i < services.Count; i++)
                            {
                                var item = services[i];
                                TC(t.Cell(), (i + 1).ToString());
                                TD(t.Cell(), item.Description);
                                TR(t.Cell(), $"{item.Quantity:N2}");
                                TR(t.Cell(), Fmt(item.UnitPrice));
                                TR(t.Cell(), Fmt(item.Subtotal));
                            }

                            t.Cell().ColumnSpan(4)
                                .Background(Gray4).Border(0.5f).BorderColor(BorderColor)
                                .Padding(4).AlignRight()
                                .Text("TOTAL SERVIÇOS").Bold().FontSize(8);
                            t.Cell()
                                .Background(Gray4).Border(0.5f).BorderColor(BorderColor)
                                .Padding(4).AlignRight()
                                .Text(Fmt(servicesTotal)).Bold().FontSize(8);
                        });
                    }

                    // ── RESUMO ──────────────────────────────────────────
                    col.Item().PaddingTop(10).Row(r =>
                    {
                        r.RelativeItem();
                        r.ConstantItem(245).Column(c =>
                        {
                            if (products.Count > 0) SumLine(c, "PRODUTOS:", Fmt(productsTotal));
                            if (services.Count > 0) SumLine(c, "SERVIÇOS:", Fmt(servicesTotal));
                            if (discountValue > 0)   SumLine(c, "DESCONTO:", $"-{Fmt(discountValue)}");
                            SumLine(c, "TOTAL:", $"R$ {total:N2}", isTotal: true);
                        });
                    });

                    // ── OBSERVAÇÕES ─────────────────────────────────────
                    if (!string.IsNullOrWhiteSpace(quote.ClientNotes))
                    {
                        col.Item().PaddingTop(12)
                            .Border(0.5f).BorderColor(BorderColor).Padding(8)
                            .Column(c =>
                            {
                                c.Item().Text("OBSERVAÇÕES").Bold().FontSize(9);
                                c.Item().PaddingTop(4).Text(quote.ClientNotes).FontSize(9);
                            });
                    }

                    // ── ASSINATURA ───────────────────────────────────────
                    col.Item().PaddingTop(20)
                        .Border(0.5f).BorderColor(BorderColor).Padding(16)
                        .Column(c =>
                        {
                            c.Item().Row(r =>
                            {
                                r.RelativeItem();
                                r.ConstantItem(260)
                                    .BorderBottom(0.5f).BorderColor(Colors.Grey.Darken2)
                                    .Height(28);
                                r.RelativeItem();
                            });
                            c.Item().PaddingTop(4).AlignCenter()
                                .Text("Assinatura do cliente").FontSize(9);
                        });
                });

                // ── RODAPÉ ────────────────────────────────────────────────
                page.Footer().AlignRight()
                    .Text("Emitido por Operix").FontSize(7).Italic().FontColor(Colors.Grey.Medium);
            });
        }).GeneratePdf();
    }

    // ── Seção ──────────────────────────────────────────────────────────────
    private static void SectionHeader(ColumnDescriptor col, string title) =>
        col.Item().PaddingTop(10)
            .Background(Gray3).Border(0.5f).BorderColor(BorderColor)
            .Padding(5).Text(title).Bold().FontSize(9);

    // ── Cliente: label + value (pares inline dentro do mesmo Row) ──────────
    private static void CL(TableDescriptor t, string label, string value)
    {
        t.Cell().Background(Gray4).Border(0.5f).BorderColor(BorderLight)
            .Padding(4).Text(label).Bold().FontSize(8);
        t.Cell().Border(0.5f).BorderColor(BorderLight)
            .Padding(4).Text(value).FontSize(8);
    }

    // aliás para segunda metade da linha
    private static void CV(TableDescriptor t, string label, string value) =>
        CL(t, label, value);

    // ── Cabeçalhos de tabela de itens ──────────────────────────────────────
    private static void TH(IContainer c, string text) =>
        c.Background(Gray4).Border(0.5f).BorderColor(BorderColor)
            .Padding(4).Text(text).Bold().FontSize(8);

    private static void THR(IContainer c, string text) =>
        c.Background(Gray4).Border(0.5f).BorderColor(BorderColor)
            .Padding(4).AlignRight().Text(text).Bold().FontSize(8);

    // ── Células de dados de itens ──────────────────────────────────────────
    private static void TD(IContainer c, string text) =>
        c.Border(0.5f).BorderColor(BorderLight).Padding(4).Text(text).FontSize(8);

    private static void TR(IContainer c, string text) =>
        c.Border(0.5f).BorderColor(BorderLight).Padding(4).AlignRight().Text(text).FontSize(8);

    private static void TC(IContainer c, string text) =>
        c.Border(0.5f).BorderColor(BorderLight).Padding(4).AlignCenter().Text(text).FontSize(8);

    // ── Linha de resumo financeiro ─────────────────────────────────────────
    private static void SumLine(ColumnDescriptor col, string label, string value, bool isTotal = false) =>
        col.Item()
            .Background(isTotal ? Gray4 : Gray3)
            .Border(0.5f).BorderColor(BorderColor)
            .Padding(5).Row(r =>
            {
                r.RelativeItem().AlignRight().Text(label).Bold().FontSize(isTotal ? 10 : 9);
                r.ConstantItem(100).AlignRight().Text(value).Bold().FontSize(isTotal ? 10 : 9);
            });

    // ── Formatação ────────────────────────────────────────────────────────
    private static string Fmt(decimal v) => $"R$ {v:N2}";

    private static string FormatStreet(Address? a)
    {
        if (a == null) return string.Empty;
        var parts = new[] { a.Street, a.Number, a.Complement, a.Neighborhood }
            .Where(s => !string.IsNullOrWhiteSpace(s));
        return string.Join(", ", parts);
    }

    private static string FormatCityLine(Address? a)
    {
        if (a == null) return string.Empty;
        var city = FormatCity(a);
        var cep  = string.IsNullOrWhiteSpace(a.ZipCode) ? string.Empty : $" - CEP: {a.ZipCode}";
        return city.Length == 0 ? string.Empty : city + cep;
    }

    private static string FormatCity(Address? a)
    {
        if (a == null) return string.Empty;
        var city  = a.City ?? string.Empty;
        var state = a.State ?? string.Empty;
        if (city.Length == 0 && state.Length == 0) return string.Empty;
        return state.Length == 0 ? city : $"{city}/{state}";
    }
}
