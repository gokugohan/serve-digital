using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ServeDigital.Application.Certificates;

namespace ServeDigital.Infrastructure.Certificates;

/// <summary>
/// Recibo de Emolumentos — SERVE's fee receipt, trilingual (Portuguese / Tetum / English),
/// with the BNCTL treasury account, the fee schedule and the payment total. Layout follows
/// SERVE's published receipt specimens.
/// </summary>
public sealed partial class QuestPdfCertificateRenderer
{
    private const string BnctlAccount = "2100210152573";

    /// <summary>Standard fee schedule from SERVE, I.P.'s published emoluments table.</summary>
    public static readonly IReadOnlyList<(string DescriptionPt, string DescriptionTt, string DescriptionEn, decimal Amount)> FeeSchedule =
    [
        ("Renovação CRC (anual)", "Renovasaun CRC (anuál)", "CRC renewal (annual)", 10.00m),
        ("Renovação AEAE — risco médio/alto (anual)", "Renovasaun AEAE — risku médiu/aas (anuál)", "AEAE renewal — medium/high risk (annual)", 45.00m),
        ("Registo provisório + pesquisa de nome", "Rejistu provizóriu + peskiza naran", "Temporary registration + name search", 0.10m),
        ("Pesquisa de informação", "Peskiza informasaun", "Information search", 0.15m),
        ("Impressão de novos documentos (por folha)", "Impresaun dokumentu foun (kada folha)", "Printing new documents (per sheet)", 5.00m),
        ("Reimpressão de documentos perdidos (por folha)", "Reimpresaun dokumentu lakon (kada folha)", "Reprint of lost documents (per sheet)", 1.00m),
        ("Alteração / averbamento", "Alterasaun / averbamentu", "Alteration / endorsement", 5.00m),
        ("Legalização de cópias (por 5 páginas)", "Legalizasaun kópia (kada pájina 5)", "Legalization of copies (per 5 pages)", 1.00m),
    ];

    public byte[] RenderFeeReceipt(FeeReceiptData d) =>
        Document.Create(doc => doc.Page(page =>
        {
            Setup(page, PageSizes.A4, 40);
            page.Content().Column(col =>
            {
                col.Spacing(6);

                Masthead(col, 42, 135);

                col.Item().AlignCenter().Text("Recibo de Emolumentos").FontSize(18).Bold().FontColor(Ink);
                col.Item().AlignCenter().Text("Reseitu Emolumentu · Fee Receipt").FontSize(9).FontColor(Muted);

                col.Item().PaddingTop(4).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(t =>
                        {
                            t.Span("N.º Recibo: ").Bold().FontSize(10);
                            t.Span(d.ReceiptNumber).FontSize(10);
                        });
                        c.Item().Text("Nu. Reseitu · Receipt No.").Italic().FontSize(7).FontColor(Muted);
                    });
                    row.RelativeItem().AlignRight().Column(c =>
                    {
                        c.Item().Text(t =>
                        {
                            t.Span("N.º Processo: ").Bold().FontSize(10);
                            t.Span(d.ProcessNumber).FontSize(10);
                        });
                        c.Item().Text("Nu. Prosesu · Process No.").Italic().FontSize(7).FontColor(Muted);
                    });
                });

                col.Item().PaddingTop(2).BorderBottom(0.5f).BorderColor(Rule);

                Field(col, "Firma", "Naran / Business Name", d.LegalName);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Element(c => ReceiptField(c, "NUE", "Númeru Úniku / Business Number", d.BusinessNumber));
                    row.ConstantItem(10);
                    row.RelativeItem().Element(c => ReceiptField(c, "NIF / TIN", "Númeru Identifikasaun Fiskál", d.TaxIdentificationNumber));
                });

                Field(col, "Pagador", "Pagadór / Payer", d.PayerName);

                // Fee lines table
                col.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(28);
                        cols.RelativeColumn();
                        cols.ConstantColumn(90);
                    });
                    table.Header(h =>
                    {
                        h.Cell().Element(ReceiptHeader).Text("N.º");
                        h.Cell().Element(ReceiptHeader).Text("Descrição / Deskrisaun / Description");
                        h.Cell().Element(ReceiptHeader).AlignRight().Text("Valor (USD)");
                    });
                    for (var i = 0; i < d.Lines.Count; i++)
                    {
                        var line = d.Lines[i];
                        table.Cell().Element(ReceiptCell).Text($"{i + 1}");
                        table.Cell().Element(ReceiptCell).Text(line.Description);
                        table.Cell().Element(ReceiptCell).AlignRight().Text(Money(line.Amount));
                    }
                    // Total row
                    table.Cell().Element(ReceiptTotalCell);
                    table.Cell().Element(ReceiptTotalCell).Text(t =>
                    {
                        t.Span("TOTAL  ").Bold();
                        t.Span("Totál · Total").Italic().FontSize(7).FontColor(Muted);
                    });
                    table.Cell().Element(ReceiptTotalCell).AlignRight().Text(Money(d.TotalAmount)).Bold();
                });

                // Payment method
                col.Item().PaddingTop(6).Column(c =>
                {
                    c.Item().Text(t =>
                    {
                        t.Span("Forma de Pagamento: ").Bold();
                        t.Span(d.PaymentMethod);
                    });
                    c.Item().Text("Forma Pagamentu / Payment Method").Italic().FontSize(7).FontColor(Muted);
                });

                // BNCTL account
                col.Item().PaddingTop(4).Column(c =>
                {
                    c.Item().Text(t =>
                    {
                        t.Span("Conta Única do Tesouro (BNCTL): ").Bold().FontSize(9);
                        t.Span(BnctlAccount).FontSize(9);
                    });
                    c.Item().Text("Konta Úniku Tezouru nian · Single Treasury Account").Italic().FontSize(7).FontColor(Muted);
                });

                // Closing: date, signature, stamp
                col.Item().PaddingTop(10).ShowEntire().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(4);
                        c.Item().Text(t =>
                        {
                            t.Span("Emitido em / Hasai iha / Issued on: ").Bold().FontSize(9);
                            t.Span($"{_options.IssuingOffice}, {LongDate(d.IssuedOnUtc)}").FontSize(9);
                        });
                        c.Item().Element(e => Signature(e, "Serviço de Processamento e Cobrança", null));
                    });
                    row.ConstantItem(130).AlignBottom().AlignRight().Column(c =>
                    {
                        c.Item().AlignCenter().Width(60).Height(60).Placeholder();
                        c.Item().AlignCenter().Text("Carimbo / Stamp").FontSize(6.5f).FontColor(Muted);
                    });
                });
            });
            page.Footer().AlignCenter().Text($"SERVE, I.P. · Serviço de Registo e Verificação Empresarial · {d.ReceiptNumber}")
                .FontSize(6.5f).FontColor(Muted);
        })).GeneratePdf();

    private static void ReceiptField(IContainer container, string label, string translation, string? value) =>
        container.Column(c =>
        {
            c.Item().BorderBottom(0.5f).BorderColor(Rule).PaddingBottom(1).Text(t =>
            {
                t.Span($"{label}: ").Bold().FontSize(10);
                t.Span(string.IsNullOrWhiteSpace(value) ? "—" : value).FontSize(10);
            });
            c.Item().Text(translation).Italic().FontSize(7).FontColor(Muted);
        });

    private static IContainer ReceiptHeader(IContainer c) =>
        c.BorderBottom(1f).BorderColor(Ink).PaddingVertical(3).PaddingHorizontal(4)
            .DefaultTextStyle(t => t.FontSize(8.5f).Bold());

    private static IContainer ReceiptCell(IContainer c) =>
        c.BorderBottom(0.25f).BorderColor(Rule).PaddingVertical(4).PaddingHorizontal(4)
            .DefaultTextStyle(t => t.FontSize(9.5f));

    private static IContainer ReceiptTotalCell(IContainer c) =>
        c.BorderTop(1.5f).BorderColor(Ink).PaddingVertical(4).PaddingHorizontal(4)
            .DefaultTextStyle(t => t.FontSize(10));
}
