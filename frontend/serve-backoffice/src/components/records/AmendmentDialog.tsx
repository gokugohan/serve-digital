"use client";

import { Dialog } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { ChoiceGroup, SelectField, TextAreaField, TextField } from "@/components/form/Field";
import { NameCertificateStatus } from "@/components/intake/ApplicationForm";
import Button from "@/components/ui/button/Button";
import { useRouter } from "@/i18n/navigation";
import type { Schemas } from "@/lib/api/client";
import { BUSINESS_TYPES, CAPITAL_RULES, MUNICIPALITIES, parseAmount } from "@/lib/domain";
import { formatAmount } from "@/lib/format";
import { useProcessSettings, useRecordRepresentatives, useRequestAmendment } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

const cents = (amount: number) => Math.round(amount * 100);

/**
 * Requests a change to a registered business's name, legal form, address or share capital. It creates an
 * application, so the register only changes once a second officer approves it.
 */
export default function AmendmentDialog({
  record,
  onClose,
}: {
  record: Schemas["BusinessRecordDetailDto"];
  onClose: () => void;
}) {
  const t = useTranslations("record.amend");
  const tForm = useTranslations("intake.business");
  const tErrors = useTranslations("intake.errors");
  const tBiz = useTranslations("businessType");
  const tRole = useTranslations("personRole");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const router = useRouter();
  const { data: rules } = useProcessSettings();
  const { data: representatives } = useRecordRepresentatives(record.id);
  const request = useRequestAmendment();

  const [legalName, setLegalName] = useState(record.legalName);
  const [businessType, setBusinessType] = useState(record.businessType);
  const [moving, setMoving] = useState(false);
  const [address, setAddress] = useState({
    municipality: record.registeredAddress?.municipality ?? "",
    administrativePost: record.registeredAddress?.administrativePost ?? "",
    suco: record.registeredAddress?.suco ?? "",
    streetAddress: record.registeredAddress?.streetAddress ?? "",
  });
  const [capitalChosen, setCapitalChosen] = useState(false);
  const [shareCapital, setShareCapital] = useState(record.shareCapital == null ? "" : String(record.shareCapital));
  // Only the amounts typed here; everyone else shows what the register holds
  const [typed, setTyped] = useState<Record<string, string>>({});
  const [reason, setReason] = useState("");
  const [showErrors, setShowErrors] = useState(false);

  const people = (representatives ?? []).filter((p) => p.isActive);
  const amountOf = (p: (typeof people)[number]) =>
    typed[p.id] ?? (p.capitalContribution == null ? "" : String(p.capitalContribution));
  const nameChanged = legalName.trim() !== record.legalName;
  const typeChanged = businessType !== record.businessType;
  const rule = CAPITAL_RULES[businessType];
  // A new legal form has its own rules on who holds the capital, so it is stated again
  const changesCapital = !!rule && (typeChanged || capitalChosen);
  const nothing = !nameChanged && !typeChanged && !moving && !changesCapital;

  // Mirrors CapitalRules
  const capital = parseAmount(shareCapital);
  const parts = people.map((p) => ({ representativeId: p.id, amount: parseAmount(amountOf(p)) }));
  const held = parts.filter((p): p is { representativeId: string; amount: number } => p.amount !== null);
  const total = held.reduce((sum, p) => sum + p.amount, 0);
  const capitalError = !changesCapital
    ? null
    : capital === null
      ? tErrors("required")
      : !(capital > 0)
        ? tErrors("amount")
        : null;
  const partsError =
    !rule || !changesCapital || capitalError
      ? null
      : held.some((p) => !(p.amount > 0))
        ? tErrors("amount")
        : rule.exactlyOne
          ? held.length !== 1
            ? tErrors("oneOwner")
            : null
          : held.length < rule.minOwners
            ? tErrors("owners", { count: rule.minOwners })
            : null;
  const sumError =
    changesCapital && !capitalError && !partsError && cents(total) !== cents(capital ?? 0)
      ? tErrors("capitalSum", { total: total.toLocaleString("en"), capital: (capital ?? 0).toLocaleString("en") })
      : null;
  const municipalityError = moving && !address.municipality ? tErrors("required") : undefined;
  const streetError = moving && !address.streetAddress.trim() ? tErrors("required") : undefined;
  const invalid = capitalError || partsError || sumError || municipalityError || streetError;

  const submit = async () => {
    setShowErrors(true);
    if (invalid) return;
    try {
      const created = await request.mutateAsync({
        businessRecordId: record.id,
        legalName: legalName.trim(),
        businessType,
        changeReason: reason.trim(),
        newAddress: moving
          ? {
              municipality: address.municipality,
              administrativePost: address.administrativePost.trim() || null,
              suco: address.suco.trim() || null,
              streetAddress: address.streetAddress.trim(),
            }
          : null,
        newShareCapital: changesCapital ? capital : null,
        newContributions: changesCapital ? held : null,
      });
      toast.success(t("created"));
      onClose();
      router.push(`/applications/${created.id}`);
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={t("title")}
      description={t("help")}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button
            onClick={submit}
            loading={request.isPending}
            disabled={nothing || !legalName.trim() || !reason.trim() || !representatives}
          >
            {t("submit")}
          </Button>
        </>
      }
    >
      <div>
        <TextField label={tForm("name")} maxLength={200} autoComplete="off" value={legalName} onChange={setLegalName} />
        {nameChanged && rules?.requireNameCertificateForNameChange && (
          <>
            <NameCertificateStatus name={legalName} holder="" />
            <p className="mt-2 text-theme-xs text-gray-500 dark:text-gray-400">{t("legalFormOnly")}</p>
          </>
        )}
      </div>

      <ChoiceGroup
        name="amendBusinessType"
        legend={tForm("type")}
        value={businessType}
        onChange={setBusinessType}
        options={BUSINESS_TYPES.map((b) => ({ value: b as string, label: tBiz(b) }))}
      />

      <Tick checked={moving} onChange={setMoving} label={t("changeAddress")} />
      {moving && (
        <div className="grid gap-4 sm:grid-cols-2">
          <SelectField
            label={tForm("municipality")}
            value={address.municipality}
            onChange={(v) => setAddress({ ...address, municipality: v })}
            placeholder={tForm("chooseMunicipality")}
            options={MUNICIPALITIES.map((m) => ({ value: m, label: m }))}
            error={showErrors ? municipalityError : undefined}
          />
          <TextField
            label={tForm("adminPost")}
            optional
            maxLength={100}
            value={address.administrativePost}
            onChange={(v) => setAddress({ ...address, administrativePost: v })}
          />
          <TextField
            label={tForm("suco")}
            optional
            maxLength={100}
            value={address.suco}
            onChange={(v) => setAddress({ ...address, suco: v })}
          />
          <TextField
            className="sm:col-span-2"
            label={tForm("street")}
            placeholder={tForm("streetPlaceholder")}
            maxLength={300}
            value={address.streetAddress}
            onChange={(v) => setAddress({ ...address, streetAddress: v })}
            error={showErrors ? streetError : undefined}
          />
        </div>
      )}

      {rule ? (
        <>
          <Tick
            checked={changesCapital}
            onChange={setCapitalChosen}
            disabled={typeChanged}
            label={typeChanged ? t("stateCapital") : t("changeCapital")}
          />
          {changesCapital && (
            <div className="space-y-4">
              <TextField
                label={tForm("shareCapital")}
                hint={record.shareCapital == null ? undefined : t("now", { amount: formatAmount(record.shareCapital) })}
                inputMode="decimal"
                maxLength={20}
                value={shareCapital}
                onChange={setShareCapital}
                error={showErrors ? (capitalError ?? undefined) : undefined}
              />
              <fieldset>
                <legend className="text-sm font-medium text-gray-700 dark:text-gray-400">{t("holders")}</legend>
                <p className="mt-0.5 mb-3 text-theme-xs text-gray-500 dark:text-gray-400">{t("holdersHelp")}</p>
                {people.length === 0 ? (
                  <p className="text-sm text-gray-500 dark:text-gray-400">{t("noPeople")}</p>
                ) : (
                  <div className="space-y-3">
                    {people.map((p) => (
                      <TextField
                        key={p.id}
                        label={`${p.fullName} · ${tRole.has(p.role) ? tRole(p.role) : p.role}`}
                        inputMode="decimal"
                        maxLength={20}
                        value={amountOf(p)}
                        onChange={(v) => setTyped({ ...typed, [p.id]: v })}
                      />
                    ))}
                  </div>
                )}
                {showErrors && (partsError || sumError) && (
                  <p role="alert" className="mt-2 text-sm text-error-600 dark:text-error-400">
                    {partsError ?? sumError}
                  </p>
                )}
              </fieldset>
            </div>
          )}
        </>
      ) : (
        typeChanged &&
        record.shareCapital != null && (
          <p className="text-sm text-gray-600 dark:text-gray-300">
            {t("capitalEnds", { amount: formatAmount(record.shareCapital) })}
          </p>
        )
      )}

      <TextAreaField label={t("reason")} rows={3} maxLength={2000} value={reason} onChange={setReason} />
    </Dialog>
  );
}

function Tick({
  checked,
  onChange,
  label,
  disabled,
}: {
  checked: boolean;
  onChange: (checked: boolean) => void;
  label: string;
  disabled?: boolean;
}) {
  return (
    <label className="flex items-center gap-2 text-sm font-medium text-gray-700 dark:text-gray-300">
      <input
        type="checkbox"
        checked={checked}
        disabled={disabled}
        onChange={(e) => onChange(e.target.checked)}
        className="size-4 accent-brand-500"
      />
      {label}
    </label>
  );
}
