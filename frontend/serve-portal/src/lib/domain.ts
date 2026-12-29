// Domain vocabulary for the applicant portal. Keys mirror the backend enums
// (ServeDigital.Domain); labels and explanations live in messages/en.json under the same keys.

type BadgeColor = "primary" | "success" | "error" | "warning" | "info" | "light" | "dark";

export const APPLICATION_STATUSES = [
  "Draft",
  "Submitted",
  "CompletenessCheck",
  "ReturnedForCorrection",
  "InReview",
  "AwaitingDecision",
  "Approved",
  "Rejected",
  "Closed",
] as const;
export type ApplicationStatus = (typeof APPLICATION_STATUSES)[number];

export const APPLICATION_STATUS_COLOR: Record<ApplicationStatus, BadgeColor> = {
  Draft: "light",
  Submitted: "info",
  CompletenessCheck: "info",
  ReturnedForCorrection: "warning",
  InReview: "info",
  AwaitingDecision: "info",
  Approved: "success",
  Rejected: "error",
  Closed: "dark",
};

/** What the applicant sees as the journey. SERVE's internal steps are grouped into "Being reviewed". */
export const JOURNEY = ["Prepare", "Submitted", "Review", "Decision"] as const;
export type JourneyStep = (typeof JOURNEY)[number];

export function journeyIndex(status: string): number {
  switch (status) {
    case "Draft":
    case "ReturnedForCorrection":
      return 0;
    case "Submitted":
      return 1;
    case "CompletenessCheck":
    case "InReview":
    case "AwaitingDecision":
      return 2;
    default:
      return 3;
  }
}

/** Statuses in which the applicant can change documents (mirrors ApplicantAccess.EditableStatuses). */
export const APPLICANT_EDITABLE: string[] = ["Draft", "ReturnedForCorrection"];

/** Statuses in which the applicant must act. */
export const NEEDS_APPLICANT: string[] = ["Draft", "ReturnedForCorrection"];

/** SERVE, I.P. legal forms (mirrors BusinessType.cs). */
export const BUSINESS_TYPES = [
  "SoleTrader",
  "SingleShareholderCompany",
  "LimitedLiabilityCompany",
  "JointStockCompany",
  "ForeignBranch",
  "StateOwnedEnterprise",
] as const;

export const RECORD_STATUS_COLOR: Record<string, BadgeColor> = {
  Draft: "info",
  UnderReview: "info",
  Active: "success",
  Suspended: "warning",
  Cancelled: "dark",
  Revoked: "error",
  Archived: "dark",
};

/** Amendments and renewals are accepted for these business statuses (CreateAmendment/RenewalCaseHandler). */
export const CHANGEABLE_RECORD_STATUSES = ["Active", "Suspended"];

/** Document types an applicant may upload; certificates are issued by SERVE. */
export const APPLICANT_DOCUMENT_TYPES = [
  "RegistrationForm",
  "Identification",
  "ProofOfAddress",
  "ProofOfResidence",
  "MaritalStatus",
  "TaxIdentification",
  "ArticlesOfAssociation",
  "ShareCapital",
  "BoardResolution",
  "ForeignIncorporation",
  "PowerOfAttorney",
  "SupportingDocument",
  "Other",
] as const;

export const STAFF_ROLES = ["Administrator", "RegistrationOfficer", "Supervisor"];

// ── Application form (same rules as the back office's counter intake) ──────────

/**
 * Share capital rules by legal form (mirrors RegistrationCase.MissingCapitalDetails). Legal forms not
 * listed (sole trader, foreign branch) have no share capital.
 */
export const CAPITAL_RULES: Partial<Record<string, { minOwners: number; exactlyOne?: boolean }>> = {
  SingleShareholderCompany: { minOwners: 1, exactlyOne: true },
  LimitedLiabilityCompany: { minOwners: 2 },
  JointStockCompany: { minOwners: 1 },
  StateOwnedEnterprise: { minOwners: 1 },
};

/** Parses an amount ("10,000.50"); null when blank, NaN when not a number. */
export function parseAmount(value: string): number | null {
  const v = value.trim().replace(/,/g, "");
  return v ? Number(v) : null;
}

/** Timor-Leste municipalities and the Special Administrative Region of Oe-Cusse Ambeno. */
export const MUNICIPALITIES = [
  "Aileu",
  "Ainaro",
  "Atauro",
  "Baucau",
  "Bobonaro",
  "Covalima",
  "Dili",
  "Ermera",
  "Lautém",
  "Liquiçá",
  "Manatuto",
  "Manufahi",
  "Oe-Cusse Ambeno",
  "Viqueque",
] as const;

export const ID_DOCUMENT_TYPES = ["NationalId", "ElectoralCard", "Passport", "ResidencePermit"] as const;

/** Mirror ServeDigital.Domain.Registry's SERVE_F_1-3 reference values (FormReferenceValues.cs). */
export const CIVIL_STATUSES = ["Single", "Married", "Divorced", "Widowed", "Separated"] as const;
export const COMMUNICATION_LANGUAGES = ["Portuguese", "Tetum", "English", "Indonesian"] as const;
export const BUSINESS_ORIGINS = ["National", "Foreign"] as const;

/** Mirrors ServeDigital.Domain.CaseManagement.ApplicantCapacity. */
export const APPLICANT_CAPACITIES = ["Owner", "Director", "LegalRepresentative", "AuthorisedAgent"] as const;

/** Roles of the people named in a registration (SERVE_F_1-3); fiscal council and secretary appear on company certificates. */
export const PERSON_ROLES = [
  "Owner",
  "Partner",
  "Shareholder",
  "Director",
  "Manager",
  "LegalRepresentative",
  "FiscalCouncilMember",
  "Secretary",
] as const;
