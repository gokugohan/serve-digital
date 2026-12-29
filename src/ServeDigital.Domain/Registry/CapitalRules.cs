namespace ServeDigital.Domain.Registry;

/// <summary>
/// Share capital rules by legal form (Company Law 10/2017). Provisional: minimum and maximum amounts are
/// not enforced until SERVE confirms them.
/// </summary>
public static class CapitalRules
{
    /// <summary>Sole traders and foreign branches have no share capital of their own.</summary>
    public static bool HasCapital(BusinessType type) => type is not (BusinessType.SoleTrader or BusinessType.ForeignBranch);

    /// <summary>What is missing or wrong, worded to follow "the application needs…"; empty when in order.</summary>
    public static IEnumerable<string> Problems(BusinessType type, decimal? shareCapital, IReadOnlyCollection<decimal> contributions)
    {
        if (!HasCapital(type)) yield break;

        if (shareCapital is null)
        {
            yield return "the share capital";
            yield break;
        }

        var minOwners = type == BusinessType.LimitedLiabilityCompany ? 2 : 1;
        if (type == BusinessType.SingleShareholderCompany && contributions.Count != 1)
            yield return "exactly one shareholder with a capital contribution";
        else if (contributions.Count < minOwners)
            yield return minOwners == 1
                ? "at least one shareholder with a capital contribution"
                : $"at least {minOwners} shareholders with a capital contribution";

        if (contributions.Count > 0 && contributions.Sum() != shareCapital)
            yield return $"capital contributions that add up to the share capital of {shareCapital:N2}";
    }
}
