using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Options;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ServeDigital.Application.Certificates;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Certificates;

/// <summary>
/// Renders SERVE's certificates with QuestPDF, following the official templates in
/// docs/Template de Certificados: Portuguese first, then Tetum and English (and Bahasa Indonesia on
/// authorizations). Every certificate carries a QR code to the public verification page.
/// </summary>
public sealed partial class QuestPdfCertificateRenderer : ICertificateRenderer
{
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");
    private static readonly byte[] Emblem = LoadAsset("rdtl-emblem.png");
    private static readonly byte[] Logo = LoadAsset("serve-logo.png");

    private const string Ink = "#1F2937";
    private const string Muted = "#6B7280";
    private const string Rule = "#9CA3AF";

    static QuestPdfCertificateRenderer()
    {
        // QuestPDF Community licence, chosen for SERVE, I.P. on 2026-10-30; SERVE must confirm it qualifies
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private readonly CertificateOptions _options;

    public QuestPdfCertificateRenderer(IOptions<CertificateOptions> options)
    {
        _options = options.Value;
    }

    public byte[] RenderRegistration(RegistrationCertificateData d) =>
        Document.Create(doc => doc.Page(page =>
        {
            Setup(page, PageSizes.Letter, 36);
            page.Content().Column(col =>
            {
                col.Spacing(5);
                Masthead(col, 42, 135);
                col.Item().AlignCenter().Text("Certidão do Registo Comercial").FontSize(20).Bold().FontColor(Ink);
                col.Item().AlignRight().Text(t =>
                {
                    t.Span("N.º Processo: ").FontSize(8).Bold();
                    t.Span(d.ProcessNumber).FontSize(8);
                });

                var subject = d.IsSoleTrader ? "o Empresário em Nome Individual" : "a sociedade";
                Trilingual(col,
                    $"O Serviço de Registo e Verificação Empresarial, Instituto Público – SERVE, I.P., certifica que {subject}:",
                    d.IsSoleTrader
                        ? "Serbisu ba Rejistu no Verifikasaun Emprezariál, Institutu Públiku – SERVE, I.P., sertifika katak Emprezáriu Naran Individuál:"
                        : "Serbisu ba Rejistu no Verifikasaun Emprezariál, Institutu Públiku – SERVE, I.P., sertifika katak sosiedade:",
                    d.IsSoleTrader
                        ? "The Service for Registration and Verification of Entrepreneurs, Public Institution – SERVE, I.P., certifies that the Sole Trader:"
                        : "The Service for Registration and Verification of Entrepreneurs, Public Institution – SERVE, I.P., certifies that the company:",
                    bold: true);

                if (d.IsSoleTrader)
                {
                    Field(col, "Nome do Empresário(a)", "Naran Emprezáriu / Business Owner's Name", d.Owner?.FullName);
                    Field(col, "N.º de Identificação", "Númeru Identifikasaun / ID number",
                        d.Owner is null ? null : string.Join(" ", new[] { d.Owner.IdentificationType, d.Owner.IdentificationNumber }.Where(v => v is not null)));
                    Field(col, "Firma", "Naran / Business Name", d.LegalName);
                    Field(col, "Endereço", "Hela Fatin / Address", d.Address);
                }
                else
                {
                    Field(col, "Firma", "Naran Kompañia / Company's Name", d.LegalName);
                    Field(col, "Sede", "Sede / Main Office", d.Address);
                }

                RegisteredSince(col, d);
                col.Item().Text(t =>
                {
                    t.Span("Número Único da Empresa (NUE): ").Bold();
                    t.Span(d.BusinessNumber);
                });

                if (d.IsSoleTrader)
                {
                    Activities(col, "Atividade Comercial", "Aktividade Komersiál / Business Activity", d.Activities);
                }
                else
                {
                    Trilingual(col,
                        "Termos Estatutários: em conformidade com o estatuto da sociedade.",
                        "Termus Estatutu nian",
                        "In accordance with the Articles of Association (AoA)");
                    Field(col, "Capital Social (USD)", "Kapitál Sosiál / Share Capital", d.ShareCapital is { } capital ? Money(capital) : null);
                    Activities(col, "Objeto Social",
                        d.ObjectClauseArticle is { } article
                            ? $"Objetu Sosiál / Objectives — conforme o artigo {article.TrimEnd('.', 'º', '°')}.º do estatuto em anexo"
                            : "Objetu Sosiál / Objectives — conforme o estatuto em anexo",
                        d.Activities);
                    People(col, "Sócio(s)", "Sósiu sira / Shareholders", d.Shareholders, withShares: true);
                    People(col, "Administração / Conselho de Administração", "Administrasaun / Administration Board", d.Administrators);
                    People(col, "Representante Legal", "Reprezentante Legál / Legal Representative", d.LegalRepresentatives);
                    People(col, "Fiscal Único / Conselho Fiscal", "Fiskál Úniku / Single Fiscal / Fiscal Council", d.FiscalCouncil);
                    People(col, "Secretário(a)", "Sekretáriu(a) / Secretary", d.Secretaries);
                }

                // Closing statement and signature beside the QR code, kept together on one page
                col.Item().PaddingTop(6).ShowEntire().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(4);
                        c.Item().Element(e => Trilingual(e,
                            $"Certificado do Registo Comercial emitido em {_options.IssuingOffice}, a {LongDate(d.IssuedOnUtc)}, nos termos do Decreto-Lei n.º 16/2017 e da Lei n.º 10/2017.",
                            $"Sertifikadu Rejistu Komersiál hasai iha {_options.IssuingOffice}, tuir Dekretu-Lei n.º 16/2017 no Lei n.º 10/2017.",
                            $"Business Registration Certificate issued in {_options.IssuingOffice}, in accordance with Decree-Law 16/2017 and Law 10/2017.",
                            bold: true));
                        if (d.ValidUntilUtc is { } validUntil)
                            c.Item().Text(t =>
                            {
                                t.Span("Válido até ").Bold();
                                t.Span(LongDate(validUntil));
                                t.Span("  ·  Válidu to'o / Valid until").Italic().FontColor(Muted).FontSize(8);
                            });
                        c.Item().Element(e => Signature(e, "Serviço de Processamento", null));
                    });
                    row.ConstantItem(130).AlignBottom().AlignRight().Element(c => Qr(c, d.BusinessNumber, 58));
                });
            });
            Footer(page, d.BusinessNumber);
        })).GeneratePdf();

    public byte[] RenderEndorsement(EndorsementData d) =>
        Document.Create(doc => doc.Page(page =>
        {
            Setup(page, PageSizes.A5, 32);
            page.Content().Column(col =>
            {
                col.Spacing(8);
                Masthead(col, 46, 140);
                col.Item().AlignCenter().Text($"AVERBAMENTO N.º {d.Number}").FontSize(15).Bold().FontColor(Ink);
                col.Item().AlignCenter().Text(t =>
                {
                    t.Span("Ao Registo N.º ").Italic().Bold();
                    t.Span(d.BusinessNumber).Bold();
                });
                col.Item().AlignCenter().Text("Ba rejistu Nu. / For registration No.").Italic().FontSize(7).FontColor(Muted);

                Field(col, "Firma", "Naran / Business Name", d.LegalName);
                Field(col, "Data", "Loron / Date", LongDate(d.DateUtc));
                col.Item().Column(c =>
                {
                    c.Item().Text("Averbamento").Bold();
                    c.Item().Text("Averbamentu / Endorsement").Italic().FontSize(7).FontColor(Muted);
                    c.Item().PaddingTop(4).Text(d.Text).FontColor(Ink);
                });
                Trilingual(col, "Conforme os documentos em anexo.", "Tuir dokumentu sira iha aneksu.", "In accordance with the attached documents.", bold: true);
                col.Item().Text(t =>
                {
                    t.Span("N.º Processo: ").FontSize(7).Bold();
                    t.Span(d.ProcessNumber).FontSize(7);
                });
                col.Item().PaddingTop(6).Element(c => SignatureAndQr(c, "Conservador/Notário do Registo Comercial", _options.Registrar, d.BusinessNumber));
            });
            Footer(page, d.BusinessNumber);
        })).GeneratePdf();

    public byte[] RenderActivityAuthorization(ActivityAuthorizationData d) =>
        Document.Create(doc => doc.Page(page =>
        {
            Setup(page, PageSizes.A4.Landscape(), 36);
            page.Content().Border(0.75f).BorderColor(Rule).Padding(18).Column(col =>
            {
                col.Spacing(7);
                Masthead(col, 50, 150);
                col.Item().AlignCenter().Text("Autorização para Exercício de Atividade Económica").FontSize(20).Bold().FontColor(Ink);
                col.Item().AlignCenter().Text(
                        "Authorization to Conduct Activity / Autorizasaun atu Hala'o Atividade / Persetujuan untuk Melakukan Kegiatan Usaha")
                    .FontSize(9);
                col.Item().AlignCenter().Text(RiskLabel(d.RiskLevel)).FontSize(12).Bold();

                col.Item().PaddingTop(4).Row(row =>
                {
                    row.RelativeItem(3).Column(left =>
                    {
                        left.Spacing(7);
                        FourLanguageField(left, "FIRMA", "Registered name", "Naran kompañia", "Nama perusahaan", d.LegalName);
                        FourLanguageField(left, "NÚMERO ÚNICO DA EMPRESA (NIF)", "Enterprise unique number (TIN)",
                            "Númeru úniku kompañia nian (NIF)", "Satuan nomor unik perusahaan (TIN)",
                            d.TaxIdentificationNumber is null ? $"NUE {d.BusinessNumber}" : $"{d.TaxIdentificationNumber}  ·  NUE {d.BusinessNumber}");
                        FourLanguageField(left, "SEDE PRINCIPAL EM", "Main office address", "Sede principal iha", "Alamat kantor pusat", d.Address);
                        FourLanguageField(left, "ATIVIDADE COMERCIAL AUTORIZADA", "Commercial activity authorized",
                            "Atividade komersiál ne'ebé autorizada", "Kegiatan usaha yang diizinkan",
                            string.Join("\n", d.Activities.Select(a => $"{a.Code} — {a.Name}")));
                        FourLanguageField(left, "DATA DE EMISSÃO", "Date of issue", "Data emisaun", "Tanggal penerbitan", LongDate(d.IssuedOnUtc));
                    });
                });

                col.Item().PaddingTop(8).Row(row =>
                {
                    row.RelativeItem().AlignBottom().Column(c =>
                    {
                        c.Item().Text(t =>
                        {
                            t.Span("Autenticação do SERVE, I.P. ").Bold();
                            t.Span("______________________");
                        });
                        c.Item().Text("SERVE's Authentication · Autentikasaun SERVE, I.P. · Otentifikasi SERVE, I.P.").Italic().FontSize(7).FontColor(Muted);
                    });
                    row.RelativeItem().AlignBottom().AlignCenter().Column(c =>
                    {
                        c.Item().AlignCenter().Text("EMITIDA NOS TERMOS DO DECRETO-LEI N.º 34/2017").Bold().FontSize(9);
                        c.Item().AlignCenter().Text("Issued in accordance with Decree-Law 34/2017.").Italic().FontSize(7);
                        c.Item().AlignCenter().Text("Hasai tuir Dekretu-Lei n.º 34/2017.").FontSize(7);
                        c.Item().AlignCenter().Text("Dikeluarkan berdasarkan Undang-Undang Nomor 34/2017.").Italic().FontSize(7);
                    });
                    row.ConstantItem(150).AlignRight().Element(c => Qr(c, d.BusinessNumber, 70));
                });
            });
        })).GeneratePdf();

    // ── Building blocks ─────────────────────────────────────────────────────────

    private static void Setup(PageDescriptor page, PageSize size, float margin)
    {
        page.Size(size);
        page.Margin(margin);
        page.PageColor(Colors.White);
        page.DefaultTextStyle(t => t.FontSize(9.5f).FontColor(Ink).LineHeight(1.25f));
    }

    /// <summary>State emblem above the SERVE, I.P. logo, as on every template.</summary>
    private static void Masthead(ColumnDescriptor col, float emblemSize, float logoWidth)
    {
        col.Item().AlignCenter().Width(emblemSize).Image(Emblem).FitWidth();
        col.Item().AlignCenter().Width(logoWidth).Image(Logo).FitWidth();
    }

    private static void Trilingual(ColumnDescriptor col, string portuguese, string tetum, string english, bool bold = false) =>
        col.Item().Element(c => Trilingual(c, portuguese, tetum, english, bold));

    private static void Trilingual(IContainer container, string portuguese, string tetum, string english, bool bold = false) =>
        container.Column(c =>
        {
            var main = c.Item().Text(portuguese);
            if (bold) main.Bold();
            c.Item().Text(tetum).Italic().FontSize(7.5f).FontColor(Muted);
            c.Item().Text(english).FontSize(7.5f).FontColor(Muted);
        });

    /// <summary>A labelled value on a rule, like the template's "Label: ______" lines.</summary>
    private static void Field(ColumnDescriptor col, string label, string translation, string? value) =>
        col.Item().Column(c =>
        {
            c.Item().BorderBottom(0.5f).BorderColor(Rule).PaddingBottom(1).Text(t =>
            {
                t.Span($"{label}: ").Bold().FontSize(10);
                t.Span(string.IsNullOrWhiteSpace(value) ? "—" : value).FontSize(10);
            });
            c.Item().Text(translation).Italic().FontSize(7).FontColor(Muted);
        });

    private static void FourLanguageField(ColumnDescriptor col, string label, string english, string tetum, string indonesian, string? value) =>
        col.Item().Row(row =>
        {
            row.ConstantItem(210).Column(c =>
            {
                c.Item().Text($"{label}:").Bold().FontSize(9);
                c.Item().Text(english.ToUpperInvariant()).Italic().FontSize(6.5f).FontColor(Muted);
                c.Item().Text(tetum.ToUpperInvariant()).FontSize(6.5f).FontColor(Muted);
                c.Item().Text(indonesian.ToUpperInvariant()).Italic().FontSize(6.5f).FontColor(Muted);
            });
            row.RelativeItem().BorderBottom(0.5f).BorderColor(Rule).PaddingBottom(2).AlignBottom()
                .Text(string.IsNullOrWhiteSpace(value) ? "—" : value).FontSize(10.5f);
        });

    private static void RegisteredSince(ColumnDescriptor col, RegistrationCertificateData d) =>
        col.Item().Column(c =>
        {
            c.Item().Text(t =>
            {
                t.Span($"está legalmente {(d.IsSoleTrader ? "registado" : "registada")} desde ").Bold();
                t.Span(LongDate(d.RegisteredOnUtc));
                t.Span(", sob o Número de Identificação Fiscal (NIF/TIN) ").Bold();
                t.Span(d.TaxIdentificationNumber ?? "—");
            });
            c.Item().Text("rejista ona tuir lei hahú husi · ho Númeru Identifikasaun Fiskál nian").Italic().FontSize(7).FontColor(Muted);
            c.Item().Text("is legally registered since · under the Company's Unique Number").FontSize(7).FontColor(Muted);
        });

    private static void Activities(ColumnDescriptor col, string label, string translation, IReadOnlyList<CertificateActivity> activities) =>
        col.Item().Column(c =>
        {
            c.Item().Text($"{label}:").Bold().FontSize(10.5f);
            c.Item().Text(translation).Italic().FontSize(7).FontColor(Muted);
            c.Item().PaddingTop(3).Text("Classificação das Atividades Económicas de Timor-Leste (Decreto-Lei n.º 83/2022)")
                .FontSize(7).FontColor(Muted);
            if (activities.Count == 0)
                c.Item().Text("—");
            foreach (var a in activities)
                c.Item().Text(t =>
                {
                    t.Span($"{a.Code}  ").Bold();
                    t.Span(a.Name);
                });
        });

    /// <summary>A people table as on the Sociedades Comerciais template; an empty section shows a dash.</summary>
    private static void People(ColumnDescriptor col, string label, string translation, IReadOnlyList<CertificatePerson> people, bool withShares = false) =>
        col.Item().Column(c =>
        {
            c.Item().Text(t =>
            {
                t.Span($"{label}: ").Bold().FontSize(10.5f);
                if (people.Count == 0)
                    t.Span("—").FontSize(10.5f);
            });
            c.Item().Text(translation).Italic().FontSize(7).FontColor(Muted);
            if (people.Count == 0)
                return;
            c.Item().Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(4.4f);
                    cols.RelativeColumn(2.2f);
                    cols.RelativeColumn(2);
                    if (withShares)
                    {
                        cols.RelativeColumn(1.8f);
                        cols.RelativeColumn(1.8f);
                        cols.RelativeColumn(1);
                    }
                });
                table.Header(h =>
                {
                    h.Cell().Element(HeaderCell).Text("Nome / Naran / Name");
                    h.Cell().Element(HeaderCell).Text("Tipo I.D.");
                    h.Cell().Element(HeaderCell).Text("I.D. N.º");
                    if (withShares)
                    {
                        h.Cell().Element(HeaderCell).Text("TIN");
                        h.Cell().Element(HeaderCell).AlignRight().Text("Quota (USD)");
                        h.Cell().Element(HeaderCell).AlignRight().Text("%");
                    }
                });
                foreach (var p in people)
                {
                    table.Cell().Element(BodyCell).Text(p.FullName);
                    table.Cell().Element(BodyCell).Text(p.IdentificationType ?? "—");
                    table.Cell().Element(BodyCell).Text(p.IdentificationNumber);
                    if (withShares)
                    {
                        table.Cell().Element(BodyCell).Text(p.PersonalTaxIdentificationNumber ?? "—");
                        table.Cell().Element(BodyCell).AlignRight().Text(p.Contribution is { } q ? Money(q) : "—");
                        table.Cell().Element(BodyCell).AlignRight().Text(p.SharePercent is { } pct ? pct.ToString("0.##", Pt) : "—");
                    }
                }
            });
        });

    private static IContainer HeaderCell(IContainer c) =>
        c.BorderBottom(0.75f).BorderColor(Rule).PaddingVertical(2).PaddingHorizontal(3).DefaultTextStyle(t => t.FontSize(7.5f).Bold());

    private static IContainer BodyCell(IContainer c) =>
        c.BorderBottom(0.25f).BorderColor(Rule).PaddingVertical(2).PaddingHorizontal(3);

    private void SignatureAndQr(IContainer container, string office, string? signatory, string businessNumber) =>
        container.Row(row =>
        {
            row.RelativeItem().AlignBottom().Element(c => Signature(c, office, signatory));
            row.ConstantItem(150).AlignRight().Element(c => Qr(c, businessNumber, 58));
        });

    /// <summary>A line for the hand signature, with the signatory (when configured) and office beneath.</summary>
    private static void Signature(IContainer container, string office, string? signatory) =>
        container.Column(c =>
        {
            c.Item().PaddingTop(20).Width(200).BorderBottom(0.75f).BorderColor(Ink);
            if (!string.IsNullOrWhiteSpace(signatory))
                c.Item().Text(signatory).Bold();
            c.Item().Text(office).Bold().FontSize(10.5f);
        });

    /// <summary>QR code to the public verification page, with the address printed for anyone without a scanner.</summary>
    private void Qr(IContainer container, string businessNumber, float size)
    {
        var url = $"{_options.VerificationUrl}?nue={Uri.EscapeDataString(businessNumber)}";
        using var generator = new QRCodeGenerator();
        using var code = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(code).GetGraphic(8);

        container.Column(c =>
        {
            c.Item().AlignRight().Width(size).Height(size).Image(png).FitArea();
            c.Item().AlignRight().Text("Verifique este registo / Verify this registration").FontSize(6).FontColor(Muted);
            c.Item().AlignRight().Text(url).FontSize(5.5f).FontColor(Muted);
        });
    }

    private static void Footer(PageDescriptor page, string businessNumber) =>
        page.Footer().AlignCenter().Text($"SERVE, I.P. · Serviço de Registo e Verificação Empresarial · {businessNumber}")
            .FontSize(6.5f).FontColor(Muted);

    private static string RiskLabel(ActivityRiskLevel risk) => risk switch
    {
        ActivityRiskLevel.Low => "(Baixo Risco/Low Risk/Risku Ki'ik/Resiko Kecil)",
        ActivityRiskLevel.Medium => "(Médio Risco/Medium Risk/Risku Médiu/Resiko Sedang)",
        ActivityRiskLevel.High => "(Alto Risco/High Risk/Risku A'as/Resiko Besar)",
        _ => throw new ArgumentOutOfRangeException(nameof(risk), "An authorization needs a classified risk level."),
    };

    /// <summary>Dates as SERVE prints them, in Dili time (UTC+9, no daylight saving): "30 de outubro de 2026".</summary>
    private static string LongDate(DateTime utc) => utc.AddHours(9).ToString("d 'de' MMMM 'de' yyyy", Pt);

    private static string Money(decimal amount) => amount.ToString("#,##0.00", Pt);

    private static byte[] LoadAsset(string name)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(name, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
