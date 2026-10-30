namespace ServeDigital.Domain.Registry;

/// <summary>
/// Legal forms registered by SERVE, I.P. (Company Law 10/2017, DL 16/2017; SERVE form SERVE_F_1-3).
/// Values are persisted as strings; numeric values are not stored.
/// </summary>
public enum BusinessType
{
    /// <summary>Empresário em Nome Individual — one natural person trading with unlimited liability.</summary>
    SoleTrader = 1,

    /// <summary>Sociedade Unipessoal por Quotas — limited company with a single shareholder.</summary>
    SingleShareholderCompany = 5,

    /// <summary>Sociedade por Quotas (Lda) — limited company with two or more shareholders.</summary>
    LimitedLiabilityCompany = 3,

    /// <summary>Sociedade Anónima (SA) — company with capital divided into shares.</summary>
    JointStockCompany = 6,

    /// <summary>Sucursal / Representação Permanente — branch of a company incorporated abroad.</summary>
    ForeignBranch = 4,

    /// <summary>Empresa Pública — state-owned enterprise.</summary>
    StateOwnedEnterprise = 7,
}
