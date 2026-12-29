"use client";

import { EmptyState, RecordStatusBadge } from "@/components/common/Page";
import { ActivityPicker } from "@/components/form/ActivityPicker";
import { ChoiceGroup, SelectField, TextField } from "@/components/form/Field";
import Button from "@/components/ui/button/Button";
import { Link } from "@/i18n/navigation";
import type { Schemas } from "@/lib/api/client";
import {
  APPLICANT_CAPACITIES,
  BUSINESS_ORIGINS,
  BUSINESS_TYPES,
  CAPITAL_RULES,
  CIVIL_STATUSES,
  COMMUNICATION_LANGUAGES,
  ID_DOCUMENT_TYPES,
  MUNICIPALITIES,
  parseAmount,
  PERSON_ROLES,
} from "@/lib/domain";
import { IssueNameDialog } from "@/components/names/NameParts";
import { formatAmount, formatDate } from "@/lib/format";
import { useActivities, useDuplicateNames, useNameReservations, type ApplicationInput } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useId, useState } from "react";

// ── Form state ───────────────────────────────────────────────────────────────

/** `activityCode`/`description` are copied from the selected catalog entry, for display only. */
export type Activity = { economicActivityId: string; activityCode: string; description: string; isPrimary: boolean };
export type Person = {
  fullName: string;
  identificationType: string;
  identificationNumber: string;
  role: string;
  nationality: string;
  capitalContribution: string;
  civilStatus: string;
  personalTaxIdentificationNumber: string;
  phoneNumber: string;
};

export type ApplicationFormState = {
  legalName: string;
  businessType: string;
  applicant: {
    fullName: string;
    identificationType: string;
    identificationNumber: string;
    phoneNumber: string;
    email: string;
    capacity: string;
    nationality: string;
    dateOfBirth: string;
    residentialAddress: string;
    preferredLanguage: string;
  };
  /** SERVE_F_1-3 page 2: the business's origin, contacts, statute article and any TIN it already holds. */
  business: {
    origin: string;
    phoneNumber: string;
    email: string;
    objectClauseArticle: string;
    existingTaxIdentificationNumber: string;
  };
  address: { municipality: string; administrativePost: string; suco: string; streetAddress: string };
  shareCapital: string;
  activities: Activity[];
  people: Person[];
};

export const emptyActivity = (isPrimary = false): Activity => ({
  economicActivityId: "",
  activityCode: "",
  description: "",
  isPrimary,
});
export const emptyPerson = (): Person => ({
  fullName: "",
  identificationType: "NationalId",
  identificationNumber: "",
  role: "Owner",
  nationality: "",
  capitalContribution: "",
  civilStatus: "",
  personalTaxIdentificationNumber: "",
  phoneNumber: "",
});

const emptyBusiness = (): ApplicationFormState["business"] => ({
  origin: "National",
  phoneNumber: "",
  email: "",
  objectClauseArticle: "",
  existingTaxIdentificationNumber: "",
});

export const emptyForm = (): ApplicationFormState => ({
  legalName: "",
  businessType: "",
  applicant: {
    fullName: "",
    identificationType: "NationalId",
    identificationNumber: "",
    phoneNumber: "",
    email: "",
    capacity: "Owner",
    nationality: "",
    dateOfBirth: "",
    residentialAddress: "",
    preferredLanguage: "",
  },
  business: emptyBusiness(),
  address: { municipality: "", administrativePost: "", suco: "", streetAddress: "" },
  shareCapital: "",
  activities: [emptyActivity(true)],
  people: [],
});

/** Loads an existing application into the form. */
export function fromApplication(app: Schemas["CaseDetailDto"]): ApplicationFormState {
  const d = app.application;
  const base = emptyForm();
  return {
    legalName: app.legalName,
    businessType: app.businessType,
    applicant: d.applicant
      ? {
          fullName: d.applicant.fullName,
          identificationType: d.applicant.identificationType,
          identificationNumber: d.applicant.identificationNumber,
          phoneNumber: d.applicant.phoneNumber ?? "",
          email: d.applicant.email ?? "",
          capacity: d.applicant.capacity,
          nationality: d.applicant.nationality ?? "",
          dateOfBirth: d.applicant.dateOfBirth ?? "",
          residentialAddress: d.applicant.residentialAddress ?? "",
          preferredLanguage: d.applicant.preferredLanguage ?? "",
        }
      : base.applicant,
    business: d.business
      ? {
          origin: d.business.origin,
          phoneNumber: d.business.phoneNumber ?? "",
          email: d.business.email ?? "",
          objectClauseArticle: d.business.objectClauseArticle ?? "",
          existingTaxIdentificationNumber: d.business.existingTaxIdentificationNumber ?? "",
        }
      : base.business,
    address: d.address
      ? {
          municipality: d.address.municipality,
          administrativePost: d.address.administrativePost ?? "",
          suco: d.address.suco ?? "",
          streetAddress: d.address.streetAddress,
        }
      : base.address,
    shareCapital: d.shareCapital == null ? "" : String(d.shareCapital),
    activities: d.activities.length
      ? d.activities.map((a) => ({
          economicActivityId: a.economicActivityId,
          activityCode: a.activityCode,
          description: a.description,
          isPrimary: a.isPrimary,
        }))
      : base.activities,
    people: d.people.map((p) => ({
      fullName: p.fullName,
      identificationType: p.identificationType ?? "",
      identificationNumber: p.identificationNumber,
      role: p.role,
      nationality: p.nationality ?? "",
      capitalContribution: p.capitalContribution == null ? "" : String(p.capitalContribution),
      civilStatus: p.civilStatus ?? "",
      personalTaxIdentificationNumber: p.personalTaxIdentificationNumber ?? "",
      phoneNumber: p.phoneNumber ?? "",
    })),
  };
}

const blankToNull = (v: string) => (v.trim() ? v.trim() : null);

/** Converts form state to the API request. Blank rows are dropped. */
export function toRequest(s: ApplicationFormState): ApplicationInput {
  return {
    legalName: s.legalName.trim(),
    businessType: s.businessType,
    applicant: {
      fullName: s.applicant.fullName.trim(),
      identificationType: s.applicant.identificationType,
      identificationNumber: s.applicant.identificationNumber.trim(),
      phoneNumber: blankToNull(s.applicant.phoneNumber),
      email: blankToNull(s.applicant.email),
      capacity: s.applicant.capacity,
      nationality: blankToNull(s.applicant.nationality),
      dateOfBirth: blankToNull(s.applicant.dateOfBirth),
      residentialAddress: blankToNull(s.applicant.residentialAddress),
      preferredLanguage: blankToNull(s.applicant.preferredLanguage),
    },
    business: {
      origin: s.business.origin,
      phoneNumber: blankToNull(s.business.phoneNumber),
      email: blankToNull(s.business.email),
      // The statute article only applies to companies, which have articles of association
      objectClauseArticle: CAPITAL_RULES[s.businessType] ? blankToNull(s.business.objectClauseArticle) : null,
      existingTaxIdentificationNumber: blankToNull(s.business.existingTaxIdentificationNumber),
    },
    address: {
      municipality: s.address.municipality,
      administrativePost: blankToNull(s.address.administrativePost),
      suco: blankToNull(s.address.suco),
      streetAddress: s.address.streetAddress.trim(),
    },
    shareCapital: CAPITAL_RULES[s.businessType] ? parseAmount(s.shareCapital) : null,
    activities: s.activities
      .filter((a) => a.economicActivityId)
      .map((a) => ({ economicActivityId: a.economicActivityId, isPrimary: a.isPrimary })),
    people: s.people
      .filter((p) => p.fullName.trim() || p.identificationNumber.trim())
      .map((p) => ({
        fullName: p.fullName.trim(),
        identificationType: blankToNull(p.identificationType),
        identificationNumber: p.identificationNumber.trim(),
        role: p.role,
        nationality: blankToNull(p.nationality),
        capitalContribution: CAPITAL_RULES[s.businessType] ? parseAmount(p.capitalContribution) : null,
        civilStatus: blankToNull(p.civilStatus),
        personalTaxIdentificationNumber: blankToNull(p.personalTaxIdentificationNumber),
        phoneNumber: blankToNull(p.phoneNumber),
      })),
  };
}

// ── Validation ───────────────────────────────────────────────────────────────

export type Section = "applicant" | "business" | "activities" | "people";
export type Errors = Record<string, string>;

const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Mirrors the domain rules (ApplicantDetails, BusinessAddress, MissingApplicationDetails). */
export function validate(
  section: Section,
  s: ApplicationFormState,
  msg: (key: string, values?: Record<string, string | number>) => string,
): Errors {
  const e: Errors = {};
  const req = (key: string, value: string) => {
    if (!value.trim()) e[key] = msg("required");
  };
  if (section === "applicant") {
    req("applicant.fullName", s.applicant.fullName);
    req("applicant.identificationNumber", s.applicant.identificationNumber);
    if (!s.applicant.phoneNumber.trim() && !s.applicant.email.trim()) e["applicant.contact"] = msg("contact");
    if (s.applicant.email.trim() && !EMAIL.test(s.applicant.email.trim())) e["applicant.email"] = msg("email");
    const born = s.applicant.dateOfBirth;
    if (born && (born > new Date().toISOString().slice(0, 10) || born < "1900-01-01")) e["applicant.dateOfBirth"] = msg("date");
  }
  if (section === "business") {
    req("legalName", s.legalName);
    req("businessType", s.businessType);
    req("address.municipality", s.address.municipality);
    req("address.streetAddress", s.address.streetAddress);
    if (s.business.email.trim() && !EMAIL.test(s.business.email.trim())) e["business.email"] = msg("email");
    if (CAPITAL_RULES[s.businessType]) {
      const capital = parseAmount(s.shareCapital);
      if (capital === null) e["shareCapital"] = msg("required");
      else if (!(capital > 0)) e["shareCapital"] = msg("amount");
    }
  }
  if (section === "activities") {
    const rows = s.activities.filter((a) => a.economicActivityId);
    if (rows.length === 0) e["activities"] = msg("activities");
    s.activities.forEach((a, i) => {
      if (!a.economicActivityId) e[`activities.${i}.economicActivityId`] = msg("required");
    });
    if (rows.length > 0 && !rows.some((a) => a.isPrimary)) e["activities"] = msg("primary");
  }
  if (section === "people") {
    const rows = s.people.filter((p) => p.fullName.trim() || p.identificationNumber.trim());
    if (rows.length === 0) e["people"] = msg("people");
    s.people.forEach((p, i) => {
      if (p.fullName.trim() || p.identificationNumber.trim()) {
        req(`people.${i}.fullName`, p.fullName);
        req(`people.${i}.identificationNumber`, p.identificationNumber);
      }
    });
    const rule = CAPITAL_RULES[s.businessType];
    if (rule && rows.length > 0) {
      const amounts = rows.map((p) => parseAmount(p.capitalContribution));
      s.people.forEach((p, i) => {
        const a = parseAmount(p.capitalContribution);
        if (a !== null && !(a > 0)) e[`people.${i}.capitalContribution`] = msg("amount");
      });
      const owners = amounts.filter((a): a is number => a !== null && a > 0);
      const capital = parseAmount(s.shareCapital) ?? 0;
      const total = owners.reduce((sum, a) => sum + a, 0);
      if (rule.exactlyOne ? owners.length !== 1 : owners.length < rule.minOwners)
        e["people"] = msg(rule.exactlyOne ? "oneOwner" : "owners", { count: rule.minOwners });
      else if (Math.round(total * 100) !== Math.round(capital * 100))
        e["people"] = msg("capitalSum", { total: total.toLocaleString(), capital: capital.toLocaleString() });
    }
  }
  return e;
}

type SectionProps = {
  value: ApplicationFormState;
  onChange: (next: ApplicationFormState) => void;
  errors: Errors;
};

// ── Sections ─────────────────────────────────────────────────────────────────

export function ApplicantSection({ value, onChange, errors }: SectionProps) {
  const t = useTranslations("intake.applicant");
  const tId = useTranslations("idDocumentType");
  const tCap = useTranslations("applicantCapacity");
  const tLang = useTranslations("communicationLanguage");
  const a = value.applicant;
  const set = (patch: Partial<ApplicationFormState["applicant"]>) =>
    onChange({ ...value, applicant: { ...a, ...patch } });

  return (
    <div className="grid gap-5 sm:grid-cols-2">
      <TextField
        className="sm:col-span-2"
        label={t("fullName")}
        maxLength={200}
        autoComplete="off"
        value={a.fullName}
        onChange={(v) => set({ fullName: v })}
        error={errors["applicant.fullName"]}
      />
      <SelectField
        label={t("idType")}
        value={a.identificationType}
        onChange={(v) => set({ identificationType: v })}
        options={ID_DOCUMENT_TYPES.map((d) => ({ value: d, label: tId(d) }))}
      />
      <TextField
        label={t("idNumber")}
        maxLength={50}
        autoComplete="off"
        value={a.identificationNumber}
        onChange={(v) => set({ identificationNumber: v })}
        error={errors["applicant.identificationNumber"]}
      />
      <TextField
        label={t("phone")}
        maxLength={50}
        autoComplete="off"
        value={a.phoneNumber}
        onChange={(v) => set({ phoneNumber: v })}
        error={errors["applicant.contact"]}
      />
      <TextField
        label={t("email")}
        type="email"
        maxLength={256}
        autoComplete="off"
        value={a.email}
        onChange={(v) => set({ email: v })}
        error={errors["applicant.email"]}
        hint={t("contactHint")}
      />
      <SelectField
        className="sm:col-span-2"
        label={t("capacity")}
        value={a.capacity}
        onChange={(v) => set({ capacity: v })}
        options={APPLICANT_CAPACITIES.map((c) => ({ value: c, label: tCap(c) }))}
      />
      <TextField
        label={t("nationality")}
        optional
        maxLength={100}
        autoComplete="off"
        value={a.nationality}
        onChange={(v) => set({ nationality: v })}
      />
      <TextField
        label={t("dateOfBirth")}
        optional
        type="date"
        value={a.dateOfBirth}
        onChange={(v) => set({ dateOfBirth: v })}
        error={errors["applicant.dateOfBirth"]}
      />
      <TextField
        className="sm:col-span-2"
        label={t("residentialAddress")}
        optional
        maxLength={300}
        autoComplete="off"
        value={a.residentialAddress}
        onChange={(v) => set({ residentialAddress: v })}
      />
      <SelectField
        label={t("language")}
        value={a.preferredLanguage}
        onChange={(v) => set({ preferredLanguage: v })}
        placeholder={t("languageNone")}
        options={COMMUNICATION_LANGUAGES.map((l) => ({ value: l, label: tLang(l) }))}
      />
    </div>
  );
}

export function BusinessSection({ value, onChange, errors }: SectionProps) {
  const t = useTranslations("intake.business");
  const tBiz = useTranslations("businessType");
  const tOrigin = useTranslations("businessOrigin");
  const ad = value.address;
  const setAddress = (patch: Partial<ApplicationFormState["address"]>) =>
    onChange({ ...value, address: { ...ad, ...patch } });
  const b = value.business;
  const setBusiness = (patch: Partial<ApplicationFormState["business"]>) =>
    onChange({ ...value, business: { ...b, ...patch } });

  return (
    <div className="space-y-6">
      <div>
        <TextField
          label={t("name")}
          hint={t("nameHint")}
          maxLength={200}
          autoComplete="off"
          value={value.legalName}
          onChange={(v) => onChange({ ...value, legalName: v })}
          error={errors["legalName"]}
        />
        <DuplicateCheck name={value.legalName} />
        <NameCertificateStatus name={value.legalName} holder={value.applicant.fullName} />
      </div>

      <div>
        <ChoiceGroup
          name="businessType"
          legend={t("type")}
          value={value.businessType}
          onChange={(v) => onChange({ ...value, businessType: v })}
          options={BUSINESS_TYPES.map((b) => ({ value: b, label: tBiz(b) }))}
        />
        {errors["businessType"] ? (
          <p className="mt-1.5 text-theme-xs text-error-500">{errors["businessType"]}</p>
        ) : (
          <p className="mt-1.5 text-theme-xs text-gray-400">{t("typeNote")}</p>
        )}
      </div>

      {CAPITAL_RULES[value.businessType] && (
        <TextField
          className="sm:max-w-xs"
          label={t("shareCapital")}
          hint={t("shareCapitalHint")}
          inputMode="decimal"
          maxLength={20}
          value={value.shareCapital}
          onChange={(v) => onChange({ ...value, shareCapital: v })}
          error={errors["shareCapital"]}
        />
      )}

      <ChoiceGroup
        name="businessOrigin"
        legend={t("origin")}
        value={b.origin}
        onChange={(v) => setBusiness({ origin: v })}
        options={BUSINESS_ORIGINS.map((o) => ({ value: o, label: tOrigin(o) }))}
      />

      <div className="grid gap-5 sm:grid-cols-2">
        <TextField
          label={t("phone")}
          optional
          maxLength={50}
          autoComplete="off"
          value={b.phoneNumber}
          onChange={(v) => setBusiness({ phoneNumber: v })}
        />
        <TextField
          label={t("email")}
          optional
          type="email"
          maxLength={256}
          autoComplete="off"
          value={b.email}
          onChange={(v) => setBusiness({ email: v })}
          error={errors["business.email"]}
        />
        {CAPITAL_RULES[value.businessType] && (
          <TextField
            label={t("objectClause")}
            hint={t("objectClauseHint")}
            optional
            maxLength={20}
            autoComplete="off"
            value={b.objectClauseArticle}
            onChange={(v) => setBusiness({ objectClauseArticle: v })}
          />
        )}
        <TextField
          label={t("existingTin")}
          hint={t("existingTinHint")}
          optional
          maxLength={50}
          autoComplete="off"
          value={b.existingTaxIdentificationNumber}
          onChange={(v) => setBusiness({ existingTaxIdentificationNumber: v })}
        />
      </div>

      <fieldset className="grid gap-5 sm:grid-cols-3">
        <legend className="mb-3 text-sm font-semibold text-gray-800 dark:text-white/90">{t("address")}</legend>
        <SelectField
          label={t("municipality")}
          value={ad.municipality}
          onChange={(v) => setAddress({ municipality: v })}
          placeholder={t("chooseMunicipality")}
          options={MUNICIPALITIES.map((m) => ({ value: m, label: m }))}
          error={errors["address.municipality"]}
        />
        <TextField
          label={t("adminPost")}
          optional
          maxLength={100}
          value={ad.administrativePost}
          onChange={(v) => setAddress({ administrativePost: v })}
        />
        <TextField label={t("suco")} optional maxLength={100} value={ad.suco} onChange={(v) => setAddress({ suco: v })} />
        <TextField
          className="sm:col-span-3"
          label={t("street")}
          placeholder={t("streetPlaceholder")}
          maxLength={300}
          value={ad.streetAddress}
          onChange={(v) => setAddress({ streetAddress: v })}
          error={errors["address.streetAddress"]}
        />
      </fieldset>
    </div>
  );
}

function DuplicateCheck({ name }: { name: string }) {
  const t = useTranslations("intake.business");
  const { data, isFetching } = useDuplicateNames(name);
  if (name.trim().length < 3 || (!data && isFetching)) return null;
  if (!data?.length) return <p className="mt-2 text-theme-xs text-success-600 dark:text-success-500">{t("noDuplicates")}</p>;
  return (
    <div role="status" className="mt-3 rounded-xl border border-warning-300 bg-warning-50 p-4 dark:border-warning-500/30 dark:bg-warning-500/10">
      <p className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("duplicatesTitle")}</p>
      <p className="mt-0.5 text-theme-xs text-gray-600 dark:text-gray-300">{t("duplicatesHelp")}</p>
      <ul className="mt-2 space-y-1">
        {data.slice(0, 5).map((d) => (
          <li key={d.id} className="flex flex-wrap items-center gap-2 text-theme-sm">
            <Link href={`/register/${d.id}`} target="_blank" className="font-medium text-brand-600 hover:underline dark:text-brand-400">
              {d.legalName}
            </Link>
            <RecordStatusBadge status={d.status} />
            {d.businessNumber && <span className="font-mono text-theme-xs text-gray-500">{d.businessNumber}</span>}
          </li>
        ))}
      </ul>
    </div>
  );
}

const sameName = (a: string, b: string) => a.trim().replace(/\s+/g, " ").toLowerCase() === b.trim().replace(/\s+/g, " ").toLowerCase();

/** SERVE needs a valid name certificate (CAF) before the application can be submitted. */
export function NameCertificateStatus({ name, holder }: { name: string; holder: string }) {
  const t = useTranslations("intake.business");
  const [issuing, setIssuing] = useState(false);
  const enabled = name.trim().length >= 3;
  const { data, isFetching } = useNameReservations({ state: "Valid", searchTerm: name.trim(), pageSize: 10 }, enabled);
  if (!enabled || (!data && isFetching)) return null;

  const certificate = data?.items.find((r) => sameName(r.name, name));
  return (
    <div className="mt-3">
      {certificate ? (
        <p className="text-theme-xs text-success-600 dark:text-success-500">
          {t("certificateValid", {
            number: certificate.certificateNumber ?? "",
            date: certificate.expiresAtUtc ? formatDate(certificate.expiresAtUtc) : "",
          })}
        </p>
      ) : (
        <div className="flex flex-wrap items-center gap-3">
          <p className="text-theme-xs text-warning-700 dark:text-warning-500">{t("certificateMissing")}</p>
          <Button size="sm" variant="outline" onClick={() => setIssuing(true)}>
            {t("issueCertificate")}
          </Button>
        </div>
      )}
      {issuing && (
        <IssueNameDialog open onClose={() => setIssuing(false)} initialName={name.trim()} initialHolder={holder.trim()} />
      )}
    </div>
  );
}

/** Licensing is outside SERVE, but the applicant should hear about it before registering. */
export function LicenceNote({ activity }: { activity?: { requiresSectorLicence: boolean; licensingAuthority?: string | null } }) {
  const t = useTranslations("intake.activities");
  if (!activity?.requiresSectorLicence) return null;
  return (
    <p className="mt-2 rounded-lg bg-warning-50 px-3 py-2 text-theme-xs text-warning-700 dark:bg-warning-500/10 dark:text-warning-500">
      {activity.licensingAuthority ? t("licence", { authority: activity.licensingAuthority }) : t("licenceUnknown")}
    </p>
  );
}

export function ActivitiesSection({ value, onChange, errors }: SectionProps) {
  const t = useTranslations("intake.activities");
  const primaryName = useId(); // unique per form: several can be open in tabs
  const { data: catalog, isLoading } = useActivities();
  const byId = new Map((catalog ?? []).map((c) => [c.id, c]));

  const update = (i: number, patch: Partial<Activity>) =>
    onChange({
      ...value,
      activities: value.activities.map((a, j) =>
        // Only one primary activity: choosing a new one clears the others
        j === i ? { ...a, ...patch } : patch.isPrimary ? { ...a, isPrimary: false } : a,
      ),
    });

  const selectActivity = (i: number, economicActivityId: string) => {
    const chosen = (catalog ?? []).find((c) => c.id === economicActivityId);
    update(i, {
      economicActivityId,
      activityCode: chosen?.code ?? "",
      description: chosen?.name ?? "",
    });
  };

  if (!isLoading && !catalog?.length) {
    return <EmptyState message={t("empty")} />;
  }

  return (
    <div className="space-y-4">
      {errors["activities"] && (
        <p role="alert" className="text-sm text-error-500">
          {errors["activities"]}
        </p>
      )}
      {value.activities.map((a, i) => (
        <fieldset key={i} className="rounded-xl border border-gray-200 p-4 dark:border-gray-800">
          <legend className="px-1 text-theme-xs font-medium text-gray-500">{t("item", { n: i + 1 })}</legend>
          <ActivityPicker
            label={t("select")}
            placeholder={t("placeholder")}
            value={a.economicActivityId}
            onChange={(v) => selectActivity(i, v)}
            error={errors[`activities.${i}.economicActivityId`]}
          />
          <LicenceNote activity={byId.get(a.economicActivityId)} />
          <div className="mt-3 flex flex-wrap items-center justify-between gap-2">
            <label className="flex items-center gap-2 text-sm text-gray-700 dark:text-gray-300">
              <input
                type="radio"
                name={primaryName}
                checked={a.isPrimary}
                onChange={() => update(i, { isPrimary: true })}
                className="size-4 accent-brand-500"
              />
              {t("primary")}
            </label>
            {value.activities.length > 1 && (
              <Button
                size="sm"
                variant="ghost"
                onClick={() => onChange({ ...value, activities: value.activities.filter((_, j) => j !== i) })}
              >
                {t("remove")}
              </Button>
            )}
          </div>
        </fieldset>
      ))}
      <Button
        size="sm"
        variant="outline"
        onClick={() =>
          onChange({ ...value, activities: [...value.activities, emptyActivity(value.activities.length === 0)] })
        }
      >
        {t("add")}
      </Button>
    </div>
  );
}

export function PeopleSection({ value, onChange, errors }: SectionProps) {
  const t = useTranslations("intake.people");
  const capitalRule = CAPITAL_RULES[value.businessType];
  const tRole = useTranslations("personRole");
  const tId = useTranslations("idDocumentType");
  const tCivil = useTranslations("civilStatus");
  const update = (i: number, patch: Partial<Person>) =>
    onChange({ ...value, people: value.people.map((p, j) => (j === i ? { ...p, ...patch } : p)) });

  const applicantListed = value.people.some(
    (p) => p.identificationNumber.trim() && p.identificationNumber.trim() === value.applicant.identificationNumber.trim(),
  );
  const addApplicant = () =>
    onChange({
      ...value,
      people: [
        ...value.people.filter((p) => p.fullName.trim() || p.identificationNumber.trim()),
        {
          ...emptyPerson(),
          fullName: value.applicant.fullName,
          identificationType: value.applicant.identificationType,
          identificationNumber: value.applicant.identificationNumber,
          role: value.applicant.capacity === "Director" ? "Director" : value.applicant.capacity === "Owner" ? "Owner" : "LegalRepresentative",
          nationality: value.applicant.nationality,
          phoneNumber: value.applicant.phoneNumber,
        },
      ],
    });

  return (
    <div className="space-y-4">
      {errors["people"] && (
        <p role="alert" className="text-sm text-error-500">
          {errors["people"]}
        </p>
      )}
      {value.people.map((p, i) => (
        <fieldset key={i} className="rounded-xl border border-gray-200 p-4 dark:border-gray-800">
          <legend className="px-1 text-theme-xs font-medium text-gray-500">{t("item", { n: i + 1 })}</legend>
          <div className="grid gap-4 sm:grid-cols-2">
            <TextField
              label={t("fullName")}
              maxLength={200}
              value={p.fullName}
              onChange={(v) => update(i, { fullName: v })}
              error={errors[`people.${i}.fullName`]}
            />
            <SelectField
              label={t("role")}
              value={p.role}
              onChange={(v) => update(i, { role: v })}
              options={PERSON_ROLES.map((r) => ({ value: r, label: tRole(r) }))}
            />
            <SelectField
              label={t("idType")}
              value={p.identificationType}
              onChange={(v) => update(i, { identificationType: v })}
              placeholder={t("notRecorded")}
              options={ID_DOCUMENT_TYPES.map((d) => ({ value: d, label: tId(d) }))}
            />
            <TextField
              label={t("idNumber")}
              maxLength={50}
              value={p.identificationNumber}
              onChange={(v) => update(i, { identificationNumber: v })}
              error={errors[`people.${i}.identificationNumber`]}
            />
            <TextField
              label={t("nationality")}
              optional
              maxLength={100}
              value={p.nationality}
              onChange={(v) => update(i, { nationality: v })}
            />
            <SelectField
              label={t("civilStatus")}
              value={p.civilStatus}
              onChange={(v) => update(i, { civilStatus: v })}
              placeholder={t("notRecorded")}
              options={CIVIL_STATUSES.map((c) => ({ value: c, label: tCivil(c) }))}
            />
            <TextField
              label={t("personalTin")}
              optional
              maxLength={50}
              value={p.personalTaxIdentificationNumber}
              onChange={(v) => update(i, { personalTaxIdentificationNumber: v })}
            />
            <TextField
              label={t("phone")}
              optional
              maxLength={50}
              value={p.phoneNumber}
              onChange={(v) => update(i, { phoneNumber: v })}
            />
            {capitalRule && (
              <TextField
                label={t("contribution")}
                hint={t("contributionHint")}
                optional
                inputMode="decimal"
                maxLength={20}
                value={p.capitalContribution}
                onChange={(v) => update(i, { capitalContribution: v })}
                error={errors[`people.${i}.capitalContribution`]}
              />
            )}
          </div>
          <Button
            size="sm"
            variant="ghost"
            className="mt-2"
            onClick={() => onChange({ ...value, people: value.people.filter((_, j) => j !== i) })}
          >
            {t("remove")}
          </Button>
        </fieldset>
      ))}
      <div className="flex flex-wrap gap-2">
        {!applicantListed && value.applicant.fullName.trim() && (
          <Button size="sm" onClick={addApplicant}>
            {t("addApplicant")}
          </Button>
        )}
        <Button size="sm" variant="outline" onClick={() => onChange({ ...value, people: [...value.people, emptyPerson()] })}>
          {t("add")}
        </Button>
      </div>
    </div>
  );
}

// ── Read-only summary (wizard review step and application page) ─────────────

export type ApplicationSummaryValue = Omit<ApplicationInput, "activities"> & { activities: Activity[] };

export function ApplicationSummary({
  value,
  onEdit,
}: {
  value: ApplicationSummaryValue;
  onEdit?: (section: Section) => void;
}) {
  const t = useTranslations("application.details");
  const tIntake = useTranslations("intake");
  const tBiz = useTranslations("businessType");
  const tId = useTranslations("idDocumentType");
  const tCap = useTranslations("applicantCapacity");
  const tRole = useTranslations("personRole");
  const tLang = useTranslations("communicationLanguage");
  const tOrigin = useTranslations("businessOrigin");
  const tCivil = useTranslations("civilStatus");
  const label = (fn: { has: (k: string) => boolean; (k: string): string }, key: string) => (fn.has(key) ? fn(key) : key);
  const address = [value.address.streetAddress, value.address.suco, value.address.administrativePost, value.address.municipality]
    .filter(Boolean)
    .join(", ");


  return (
    <div className="space-y-5">
      <SummaryBlock title={t("applicant")} editLabel={tIntake("review.edit")} onEdit={onEdit && (() => onEdit("applicant"))}>
        <p className="font-medium">{value.applicant.fullName || t("none")}</p>
        <p className="text-gray-600 dark:text-gray-300">
          {label(tId, value.applicant.identificationType)} · {value.applicant.identificationNumber || "—"}
        </p>
        <p className="text-gray-600 dark:text-gray-300">
          {[value.applicant.phoneNumber, value.applicant.email].filter(Boolean).join(" · ") || "—"}
        </p>
        <p className="text-gray-600 dark:text-gray-300">
          {t("capacity")}: {label(tCap, value.applicant.capacity)}
        </p>
        {(value.applicant.nationality || value.applicant.dateOfBirth) && (
          <p className="text-gray-600 dark:text-gray-300">
            {[value.applicant.nationality, value.applicant.dateOfBirth && t("born", { date: formatDate(value.applicant.dateOfBirth) })]
              .filter(Boolean)
              .join(" · ")}
          </p>
        )}
        {value.applicant.residentialAddress && (
          <p className="text-gray-600 dark:text-gray-300">
            {t("residence")}: {value.applicant.residentialAddress}
          </p>
        )}
        {value.applicant.preferredLanguage && (
          <p className="text-gray-600 dark:text-gray-300">
            {t("language")}: {label(tLang, value.applicant.preferredLanguage)}
          </p>
        )}
      </SummaryBlock>
      <SummaryBlock title={tIntake("steps.business")} editLabel={tIntake("review.edit")} onEdit={onEdit && (() => onEdit("business"))}>
        <p className="font-medium">{value.legalName || t("none")}</p>
        <p className="text-gray-600 dark:text-gray-300">{value.businessType ? label(tBiz, value.businessType) : "—"}</p>
        <p className="mt-1 text-gray-600 dark:text-gray-300">
          {t("address")}: {address || t("none")}
        </p>
        {value.shareCapital != null && (
          <p className="text-gray-600 dark:text-gray-300">
            {t("shareCapital")}: {formatAmount(value.shareCapital)}
          </p>
        )}
        {value.business && (
          <>
            <p className="text-gray-600 dark:text-gray-300">
              {[label(tOrigin, value.business.origin), value.business.phoneNumber, value.business.email].filter(Boolean).join(" · ")}
            </p>
            {value.business.objectClauseArticle && (
              <p className="text-gray-600 dark:text-gray-300">{t("objectClause", { article: value.business.objectClauseArticle })}</p>
            )}
            {value.business.existingTaxIdentificationNumber && (
              <p className="text-gray-600 dark:text-gray-300">
                {t("existingTin")}: {value.business.existingTaxIdentificationNumber}
              </p>
            )}
          </>
        )}
      </SummaryBlock>
      <SummaryBlock title={t("activities")} editLabel={tIntake("review.edit")} onEdit={onEdit && (() => onEdit("activities"))}>
        {value.activities.length === 0 ? (
          t("none")
        ) : (
          <ul className="space-y-1">
            {value.activities.map((a, i) => (
              <li key={i}>
                <span className="font-mono text-theme-xs text-gray-500">{a.activityCode}</span> {a.description}
                {a.isPrimary && <span className="ms-2 text-theme-xs font-medium text-brand-600 dark:text-brand-400">{t("primary")}</span>}
              </li>
            ))}
          </ul>
        )}
      </SummaryBlock>
      <SummaryBlock title={t("people")} editLabel={tIntake("review.edit")} onEdit={onEdit && (() => onEdit("people"))}>
        {value.people.length === 0 ? (
          t("none")
        ) : (
          <ul className="space-y-1">
            {value.people.map((p, i) => (
              <li key={i}>
                <span className="font-medium">{p.fullName}</span>{" "}
                <span className="text-gray-500">
                  · {label(tRole, p.role)} · {p.identificationType ? `${label(tId, p.identificationType)} ` : ""}
                  {p.identificationNumber}
                  {p.nationality ? ` · ${p.nationality}` : ""}
                  {p.civilStatus ? ` · ${label(tCivil, p.civilStatus)}` : ""}
                  {p.personalTaxIdentificationNumber ? ` · TIN ${p.personalTaxIdentificationNumber}` : ""}
                  {p.phoneNumber ? ` · ${p.phoneNumber}` : ""}
                  {p.capitalContribution != null ? ` · ${t("contribution", { amount: formatAmount(p.capitalContribution) })}` : ""}
                </span>
              </li>
            ))}
          </ul>
        )}
      </SummaryBlock>
    </div>
  );
}

function SummaryBlock({
  title,
  editLabel,
  onEdit,
  children,
}: {
  title: string;
  editLabel: string;
  onEdit?: () => void;
  children: React.ReactNode;
}) {
  return (
    <section className="border-b border-gray-100 pb-5 last:border-0 last:pb-0 dark:border-gray-800">
      <div className="mb-2 flex items-center justify-between gap-2">
        <h3 className="text-theme-xs font-medium text-gray-500 uppercase dark:text-gray-400">{title}</h3>
        {onEdit && (
          <Button size="sm" variant="ghost" onClick={onEdit}>
            {editLabel}
          </Button>
        )}
      </div>
      <div className="text-sm text-gray-800 dark:text-white/90">{children}</div>
    </section>
  );
}
