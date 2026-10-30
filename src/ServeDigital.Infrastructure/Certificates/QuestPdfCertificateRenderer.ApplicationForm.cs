using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ServeDigital.Application.Cases.Queries.GetApplicationForm;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Infrastructure.Certificates;

/// <summary>
/// SERVE_F_1-3 in Tetum, as SERVE hands it out (docs/SERVE_F_1-3.pdf): the request, the registration data and
/// the honour declaration for the activities. Captured values are filled in; the rest stays a blank line.
/// </summary>
public sealed partial class QuestPdfCertificateRenderer : IApplicationFormRenderer
{
    private const string FormCode = "SERVE_F_1-3_Tt";

    public byte[] RenderApplicationForm(ApplicationFormData d) =>
        Document.Create(doc =>
        {
            FormPage(doc, d.ProcessNumber, col => RequestPage(col, d));
            FormPage(doc, d.ProcessNumber, col => RegistrationDataPage(col, d));
            FormPage(doc, d.ProcessNumber, col => DeclarationPage(col, d));
        }).GeneratePdf();

    private static void FormPage(IDocumentContainer doc, string processNumber, Action<ColumnDescriptor> content) =>
        doc.Page(page =>
        {
            Setup(page, PageSizes.A4, 42);
            page.DefaultTextStyle(t => t.FontSize(10).FontColor(Ink).LineHeight(1.2f));
            page.Header().Column(h =>
            {
                h.Item().AlignCenter().Width(150).Image(Logo).FitWidth();
                h.Item().AlignRight().Text(t =>
                {
                    t.Span("Nu. Prosesu: ").Bold().FontSize(9);
                    t.Span(processNumber).FontSize(9);
                });
            });
            page.Content().PaddingTop(6).Column(col =>
            {
                col.Spacing(7);
                content(col);
                col.Item().PaddingTop(10).AlignCenter().Text("Díli, _______/___________________/______").Bold();
                col.Item().PaddingTop(34).AlignCenter().Width(230).BorderTop(0.75f).BorderColor(Ink)
                    .AlignCenter().Text("Asinatura Rekerente nian").Bold().FontSize(9);
            });
            page.Footer().Row(r =>
            {
                r.RelativeItem().Text(t =>
                {
                    t.CurrentPageNumber().FontSize(8).FontColor(Muted);
                });
                r.RelativeItem().AlignRight().Text(FormCode).Bold().FontSize(8);
            });
        });

    // ── Page 1: Pedidu Rejistu no Lisensiamentu Komersiál ─────────────────────────

    private static void RequestPage(ColumnDescriptor col, ApplicationFormData d)
    {
        var a = d.Applicant;
        FormTitle(col, "Pedidu Rejistu no Lisensiamentu Komersiál");
        col.Item().Text("Dadus Rekerente nian:").Bold().Italic().FontSize(12);

        col.Item().Row(r =>
        {
            r.RelativeItem(3).Element(c => Line(c, "Naran", a?.FullName));
            r.ConstantItem(10);
            r.RelativeItem(2).Element(c => Line(c, "Nasionalidade", a?.Nationality));
        });
        col.Item().Row(r =>
        {
            r.RelativeItem().Element(c => Line(c, "Tipu ID.", IdDocumentTetum(a?.IdentificationType), "ID. (Kartaun Identidade ka Identifikasaun)"));
            r.ConstantItem(10);
            r.RelativeItem().Element(c => Line(c, "Nu. ID.", a?.IdentificationNumber));
            r.ConstantItem(10);
            r.RelativeItem().Element(c => Line(c, "Loron Moris", a?.DateOfBirth?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), "Loron / Fulan / Tinan"));
        });
        col.Item().Element(c => Line(c, "Hela Fatin", a?.ResidentialAddress));
        Contacts(col, null, a?.PhoneNumber, a?.Email);
        col.Item().Element(c => Line(c, "Nu’udár", Capacity(a?.Capacity),
            "Relasaun / Pozisaun iha Negósiu laran, Kompañia ka Sosiedade Komersiál"));

        col.Item().PaddingTop(4)
            .Text("Mai atu rekere ka aplika, tuir Dekretu-Lei (DL) N.º 16/2017 no Dekretu-Lei (DL) N.º 7/2017, atu / hodi:")
            .Bold().FontSize(9.5f);
        Check(col, false, "Sertifika Admisibilidade ba Firma (Naran Komersiál) nian ba Negósiu (Emprezáriu Hodi Naran Rasik ka " +
            "Empresário Em Nome Individual) no/ka Kompañia ka Sosiedade");
        Check(col, true, "Rejistu ba Negósiu (Emprezáriu Hodi Naran Rasik ka Empresário Em Nome Individual) no/ka Kompañia ka Sosiedade");
        Check(col, false, "Hetan Autorizasaun no/ka Lisensa Komersiál atu hala’o Atividade Ekonómika ka Atividade Komersiál " +
            "sira ne’ebé rekere ka aplika daudauk");

        col.Item().Text("Tuir pedidu ida ne’e no dokumentu sira ne’ebé anexa daudauk ka iha anexu.");
        col.Item().PaddingHorizontal(16).AlignCenter().Text(
            "“Hau deklara mós, katak, dokumentu sira hotu-hotu ne’ebé mak hau hatama iha pedidu ka aplikasaun ida ne’e, " +
            "loós no legál duni (ka halo tuir duni saída mak Lei haruka) no mós, hau agora daudauk ne’e fó ona autorizasaun " +
            "ofisiál ba SERVE atu bele fahe, informasaun sira ne’e hotu ne’ebé iha ka kontein iha dokumentu sira ne’e hotu " +
            "ne’ebé mak hau hatama daudauk hodi fahe ba Departamentu sira seluk nune’e mós, ba Serbisu/Instituisaun sira " +
            "Guvernu nian, tuir Lei”");

        col.Item().Text(t =>
        {
            t.Span("Lian ka Dalen ba Komunikasaun ");
            t.Span("(koalia nian)").FontSize(8);
            t.Span(": ");
            foreach (var (language, label) in new[]
            {
                (CommunicationLanguage.Portuguese, "Purtugés"),
                (CommunicationLanguage.Tetum, "Tétum"),
                (CommunicationLanguage.English, "Ingés"),
                (CommunicationLanguage.Indonesian, "Indonézia"),
            })
            {
                t.Span($"{label} [{(a?.PreferredLanguage == language ? "X" : " ")}]  ").Bold();
            }
        });
    }

    // ── Page 2: Dadus ba Rejistu ──────────────────────────────────────────────────

    private static void RegistrationDataPage(ColumnDescriptor col, ApplicationFormData d)
    {
        var b = d.Business;
        FormTitle(col, "Dadus ba Rejistu");
        col.Item().Row(r =>
        {
            r.RelativeItem(3).Element(c => Line(c, "Naran Negósiu", d.LegalName));
            r.ConstantItem(10);
            r.RelativeItem(2).Element(c => Line(c, "Tipu Neg. / Sos.", d.LegalForm));
        });
        col.Item().Row(r =>
        {
            r.RelativeItem(3).Element(c => Line(c, "Sede", d.Seat));
            r.ConstantItem(10);
            r.RelativeItem(2).AlignBottom().Text(t =>
            {
                t.Span($"Nasionál [{(b?.Origin == BusinessOrigin.National ? "X" : " ")}] / ");
                t.Span($"Estranjeiru [{(b?.Origin == BusinessOrigin.Foreign ? "X" : " ")}]");
            });
        });
        Contacts(col, null, b?.PhoneNumber, b?.Email);
        col.Item().Text(t =>
        {
            t.Span("Objetivu: Konforme ka Tuir Artigu ").Bold().FontSize(9.5f);
            t.Span(b?.ObjectClauseArticle is { } article ? $" {article} " : "_______").FontSize(9.5f).Underline(b?.ObjectClauseArticle is not null);
            t.Span(".º iha Estatutu laran ne’ebé koalia kona-bá Objetu Sosiál (Objetivu Sosiál) ka Atividade Ekonómika / Komersiál sira")
                .Bold().FontSize(9.5f);
        });
        col.Item().Element(c => Line(c, "Atividade Prinsipál",
            d.Activities.Count == 0 ? null : string.Join("; ", d.Activities.Select(x => $"{x.Code} {x.Name}"))));
        col.Item().Row(r =>
        {
            r.RelativeItem().Element(c => Line(c, "Kapitál Sosiál: USD", d.ShareCapital is { } capital ? Money(capital) : null,
                "Dólares Amerikanus"));
            r.ConstantItem(10);
            r.RelativeItem().Element(c => Line(c, "NIF / TIN", b?.ExistingTaxIdentificationNumber,
                "Karik hala’o tiha ona Atividade Ekonómika ruma"));
        });

        PeopleRows(col, "Sósiu(a) sira:", d.Shareholders, minRows: 4,
            ("Estadu Sivíl", 1.4f, p => CivilTetum(p.CivilStatus)),
            ("TIN Individuál", 1.5f, p => p.PersonalTaxIdentificationNumber),
            ("Nu. ID.", 1.5f, p => p.IdentificationNumber),
            ("Tipu ID.", 1.4f, p => IdDocumentTetum(p.IdentificationType)),
            ("$-% / Kuota / Asaun", 1.6f, p => p.Contribution is { } q ? $"{Money(q)} ({p.SharePercent:0.##}%)" : null));
        PeopleRows(col, "Administradór(a) / Diretór(a) / Konsellu Administrasaun", d.Administrators, minRows: 2,
            ("Nu. ID.", 1.5f, p => p.IdentificationNumber),
            ("Tipu ID.", 1.4f, p => IdDocumentTetum(p.IdentificationType)),
            ("Nu. Kontaktu / Telefone", 1.6f, p => p.PhoneNumber));
        PeopleRows(col, "Fiskál Úniku(a) / Konsellu Fiskál:", d.FiscalCouncil, minRows: 1,
            ("Nu. ID.", 1.5f, p => p.IdentificationNumber),
            ("Tipu ID.", 1.4f, p => IdDocumentTetum(p.IdentificationType)));
        PeopleRows(col, "Sekretáriu(a):", d.Secretaries, minRows: 1,
            ("Nu. ID.", 1.5f, p => p.IdentificationNumber),
            ("Tipu ID.", 1.4f, p => IdDocumentTetum(p.IdentificationType)),
            ("Nu. Kontaktu / Telefone", 1.6f, p => p.PhoneNumber));
    }

    // ── Page 3: Deklarasaun ho Kompromisu ba Onra ─────────────────────────────────

    private static void DeclarationPage(ColumnDescriptor col, ApplicationFormData d)
    {
        var b = d.Business;
        FormTitle(col, "Deklarasaun ho Kompromisu ba Onra");
        col.Item().AlignCenter().Text("Dekretu-Lei (DL) N.º 34/2017").Italic();
        col.Item().PaddingTop(6).Text("Nu’udár Diretór(a) / Reprezentante Legál ba Negósiu / Kompañia ka Sosiedade ida ne’ebé tuir mai:");
        col.Item().Row(r =>
        {
            r.RelativeItem(3).Element(c => Line(c, "Naran Negósiu / Kompañia", d.LegalName));
            r.ConstantItem(10);
            r.RelativeItem(2).Element(c => Line(c, "NIF / TIN.", b?.ExistingTaxIdentificationNumber));
        });
        col.Item().Element(c => Line(c, "Sede", d.Seat));
        Contacts(col, null, b?.PhoneNumber, b?.Email);
        col.Item().Element(c => Line(c, "Autorizasaun / Lisensa Komersiál uluk nian mate tiha ona iha loron", null, "Loron / Fulan / Tinan"));
        col.Item().PaddingHorizontal(16).PaddingTop(4).AlignCenter().Text(
            "“Hau deklara, ho kompromisu ba hau nia onra rasik, katak, hau hakarak atu hetan Autorizasaun no / ka Lisensa " +
            "Komersiál foun no/ka halo Renovasaun (hafoun fali) hau nia Autorizasaun no / ka Lisensa Komersiál sira ne’ebé " +
            "mak sei temi iha kraik ne’e, no sei halo ka hala’o iha sede / hela fatin Negósiu / Kompañia ka Sosiedade nian " +
            "ne’ebé mak temi tiha ona mós iha leten, katak pedidu sira ne’e hotu tuir duni Kritériu Seguransa nian no Saúde " +
            "nian, no, hau deklara mós katak, hau sei simu ho responsabilidade hotu ka responsabilidade tomak hodi hadia " +
            "saída deit mak sei presiza tan no sei hetan justifikasaun ruma, tuir prosesu inspesaun ka vistória nian ne’ebé " +
            "hala’o tuir Lei.”");
        col.Item().PaddingTop(4).Text(
            "Rekere ka Aplika ba Autorizasaun no/ka Lisensa Komersiál atu hala’o Atividade Komersiál ka Atividade Ekonómika " +
            "sira mak hanesan tuir mai ne’e:");
        var rows = Math.Max(5, d.Activities.Count);
        for (var i = 0; i < rows; i++)
        {
            var activity = i < d.Activities.Count ? $"{d.Activities[i].Code} — {d.Activities[i].Name}" : null;
            col.Item().PaddingLeft(24).Row(r =>
            {
                r.ConstantItem(22).AlignBottom().Text($"{i + 1})");
                r.RelativeItem().BorderBottom(0.5f).BorderColor(Rule).AlignBottom().Text(activity ?? " ");
            });
        }
    }

    // ── Form building blocks ──────────────────────────────────────────────────────

    private static void FormTitle(ColumnDescriptor col, string title) =>
        col.Item().PaddingBottom(4).AlignCenter().Text(title).Bold().Underline().FontSize(17);

    /// <summary>"Label: value" on a rule, with the form's small caption under it when it has one.</summary>
    private static void Line(IContainer container, string label, string? value, string? caption = null) =>
        container.Column(c =>
        {
            c.Item().BorderBottom(0.5f).BorderColor(Rule).Text(t =>
            {
                t.Span($"{label}: ");
                t.Span(string.IsNullOrWhiteSpace(value) ? " " : value).SemiBold();
            });
            if (caption is not null)
                c.Item().Text(caption).FontSize(6.5f).Bold().FontColor(Muted);
        });

    private static void Contacts(ColumnDescriptor col, string? landline, string? mobile, string? email) =>
        col.Item().Row(r =>
        {
            r.ConstantItem(185).AlignBottom().Text("Nu. Kontaktu – Telefone / Fax/ E-mail:").FontSize(9);
            r.RelativeItem(2).Element(c => Value(c, landline, "Telefone Fixu"));
            r.ConstantItem(6);
            r.RelativeItem(2).Element(c => Value(c, mobile, "Telemóvel"));
            r.ConstantItem(6);
            r.RelativeItem(3).Element(c => Value(c, email, "E-mail / Enderesu Eletróniku"));
        });

    private static void Value(IContainer container, string? value, string caption) =>
        container.Column(c =>
        {
            c.Item().BorderBottom(0.5f).BorderColor(Rule).Text(string.IsNullOrWhiteSpace(value) ? " " : value).SemiBold().FontSize(9);
            c.Item().AlignCenter().Text(caption).FontSize(6.5f).Bold().FontColor(Muted);
        });

    private static void Check(ColumnDescriptor col, bool ticked, string text) =>
        col.Item().Row(r =>
        {
            r.ConstantItem(26).Text(ticked ? "[X]" : "[  ]").Bold();
            r.RelativeItem().Text(text).Bold().FontSize(9);
        });

    /// <summary>A people table as on page 2, padded with blank rows to complete by hand.</summary>
    private static void PeopleRows(
        ColumnDescriptor col,
        string title,
        IReadOnlyList<ApplicationFormPerson> people,
        int minRows,
        params (string Header, float Width, Func<ApplicationFormPerson, string?> Value)[] columns) =>
        col.Item().Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(4);
                foreach (var c in columns) cols.RelativeColumn(c.Width);
            });
            table.Header(h =>
            {
                h.Cell().PaddingBottom(2).Text(title).Bold().FontSize(9);
                foreach (var c in columns)
                    h.Cell().PaddingBottom(2).AlignCenter().Text(c.Header).Bold().FontSize(8);
            });
            for (var i = 0; i < Math.Max(minRows, people.Count); i++)
            {
                var p = i < people.Count ? people[i] : null;
                table.Cell().Element(FormCell).Text(p?.FullName ?? " ");
                foreach (var c in columns)
                    table.Cell().Element(FormCell).AlignCenter().Text(p is null ? " " : c.Value(p) ?? " ");
            }
        });

    private static IContainer FormCell(IContainer c) =>
        c.BorderBottom(0.5f).BorderColor(Rule).PaddingTop(3).PaddingHorizontal(2).DefaultTextStyle(t => t.FontSize(8.5f));

    private static string? IdDocumentTetum(string? type) => type switch
    {
        null => null,
        "NationalId" => "Bilhete Identidade",
        "ElectoralCard" => "Kartaun Eleitorál",
        "Passport" => "Pasaporte",
        "ResidencePermit" => "Autorizasaun Residénsia",
        _ => type,
    };

    private static string? CivilTetum(string? status) => status switch
    {
        null => null,
        nameof(CivilStatus.Single) => "Klosan",
        nameof(CivilStatus.Married) => "Kaben-na’in",
        nameof(CivilStatus.Divorced) => "Divorsiadu",
        nameof(CivilStatus.Widowed) => "Faluk",
        nameof(CivilStatus.Separated) => "Separadu",
        _ => status,
    };

    private static string? Capacity(ApplicantCapacity? capacity) => capacity switch
    {
        null => null,
        ApplicantCapacity.Owner => "Na’in (Emprezáriu / Sósiu)",
        ApplicantCapacity.Director => "Diretór(a)",
        ApplicantCapacity.LegalRepresentative => "Reprezentante Legál",
        ApplicantCapacity.AuthorisedAgent => "Ajente Autorizadu",
        _ => capacity.ToString(),
    };
}
