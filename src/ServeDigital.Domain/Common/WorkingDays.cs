namespace ServeDigital.Domain.Common;

/// <summary>
/// Working-day arithmetic for statutory deadlines. Skips weekends only; Timor-Leste public
/// holidays are not yet taken into account.
/// </summary>
public static class WorkingDays
{
    /// <summary>Registration is processed within 1 to 5 working days (DL 16/2017, art. 25).</summary>
    public const int RegistrationProcessingLimit = 5;

    public static DateTime Add(DateTime start, int workingDays)
    {
        var date = start;
        for (var added = 0; added < workingDays;)
        {
            date = date.AddDays(1);
            if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                added++;
        }
        return date;
    }
}
