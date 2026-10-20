namespace ServeDigital.Domain.Registry;

/// <summary>
/// Broad classification of the legal form of a registered business.
/// These categories are provisional pending confirmation of the authoritative
/// Timor-Leste legal forms. They must not be presented to end users as legally
/// authoritative classifications without validation.
/// </summary>
public enum BusinessType
{
    /// <summary>Single natural-person owner bearing unlimited personal liability.</summary>
    SoleTrader = 1,

    /// <summary>Two or more persons operating under a partnership agreement.</summary>
    Partnership = 2,

    /// <summary>Company with liability limited to share capital.</summary>
    LimitedLiabilityCompany = 3,

    /// <summary>Entity incorporated in another jurisdiction operating in Timor-Leste.</summary>
    ForeignCompany = 4,
}
