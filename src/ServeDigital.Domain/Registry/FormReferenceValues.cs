namespace ServeDigital.Domain.Registry;

// Reference values from SERVE's application form SERVE_F_1-3 ("Pedidu Rejistu no Lisensiamentu Komersiál").
// Provisional: SERVE has not published code lists, so the values follow the form's wording.

/// <summary>Civil status of a shareholder (SERVE_F_1-3 "Estadu Sivíl").</summary>
public enum CivilStatus
{
    Single = 1,
    Married = 2,
    Divorced = 3,
    Widowed = 4,
    Separated = 5,
}

/// <summary>Language the applicant wants SERVE to use with them (SERVE_F_1-3 "Lian ba Komunikasaun").</summary>
public enum CommunicationLanguage
{
    Portuguese = 1,
    Tetum = 2,
    English = 3,
    Indonesian = 4,
}

/// <summary>Whether the business is national or foreign (SERVE_F_1-3 "Nasionál / Estranjeiru").</summary>
public enum BusinessOrigin
{
    National = 1,
    Foreign = 2,
}

/// <summary>The optional particulars SERVE_F_1-3 records for each person named in a registration.</summary>
public sealed record RepresentativeParticulars(
    string? IdentificationType = null,
    string? Nationality = null,
    CivilStatus? CivilStatus = null,
    string? PersonalTaxIdentificationNumber = null,
    string? PhoneNumber = null);

/// <summary>Shared checks for the personal particulars SERVE_F_1-3 asks for.</summary>
public static class Particulars
{
    public static DateOnly? BirthDate(DateOnly? value, string name)
    {
        if (value is not { } date) return null;
        if (date > DateOnly.FromDateTime(DateTime.UtcNow) || date.Year < 1900)
            throw new ArgumentException("Date of birth is not valid.", name);
        return date;
    }

    public static CivilStatus? Civil(CivilStatus? value, string name) =>
        value is { } status && !Enum.IsDefined(status)
            ? throw new ArgumentException("Civil status is not valid.", name)
            : value;
}
