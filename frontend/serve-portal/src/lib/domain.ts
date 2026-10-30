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
