"use client";

import {
  Card,
  DetailList,
  Dialog,
  EmptyState,
  ErrorState,
  LoadingBlock,
  PageHeader,
  RecordStatusBadge,
  Tabs,
  UserName,
} from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import DocumentsPanel from "@/components/documents/DocumentsPanel";
import AmendmentDialog from "@/components/records/AmendmentDialog";
import CertificatesPanel from "@/components/records/CertificatesPanel";
import RegisterChangeDialog from "@/components/records/RegisterChangeDialog";
import { ActivityPicker } from "@/components/form/ActivityPicker";
import { SelectField, TextAreaField, TextField } from "@/components/form/Field";
import Alert from "@/components/ui/alert/Alert";
import Badge from "@/components/ui/badge/Badge";
import Button from "@/components/ui/button/Button";
import { ApiError, num } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { LicenceNote } from "@/components/intake/ApplicationForm";
import { CIVIL_STATUSES, ID_DOCUMENT_TYPES, parseAmount } from "@/lib/domain";
import { formatAmount, formatDate, formatDateTime } from "@/lib/format";
import {
  useActivities,
  useDocuments,
  useProcessSettings,
  useRecord,
  useRecordActions,
  useRecordActivities,
  useRecordRepresentatives,
} from "@/lib/queries";
import { useTranslations } from "next-intl";
import { use, useState } from "react";

type Tab = "activities" | "representatives" | "history" | "certificates" | "documents";

export default function RecordPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations("record");
  const tBiz = useTranslations("businessType");
  const tOrigin = useTranslations("businessOrigin");
  const tCommon = useTranslations("common");
  const { can } = useAuth();
  const [tab, setTab] = useState<Tab>("activities");
  const [changing, setChanging] = useState(false);
  const [amending, setAmending] = useState(false);
  const { data: record, isLoading, error, refetch } = useRecord(id);
  const back = { href: "/register", label: t("back") };

  if (isLoading) {
    return (
      <>
        <PageHeader title={tCommon("loading")} back={back} />
        <LoadingBlock rows={6} />
      </>
    );
  }
  if (error || !record) {
    const notFound = error instanceof ApiError && error.status === 404;
    return (
      <>
        <PageHeader title={notFound ? tCommon("notFound") : tCommon("errorTitle")} back={back} />
        <Card>
          <ErrorState error={error ?? tCommon("notFound")} onRetry={notFound ? undefined : () => refetch()} />
        </Card>
      </>
    );
  }

  // The server decides what may still be edited directly (DirectEditRules); the rest goes through an application
  const manages = can("manageRegister");
  const requestChange =
    can("manageApplications") && ["Draft", "Active", "Suspended"].includes(record.status) ? () => setChanging(true) : undefined;

  return (
    <>
      <PageHeader
        back={back}
        title={
          <span className="flex flex-wrap items-center gap-3">
            {record.legalName}
            <RecordStatusBadge status={record.status} />
          </span>
        }
        description={record.businessNumber ?? undefined}
        actions={can("manageRegister") && <StatusActions id={record.id} status={record.status} />}
      />

      <div className="space-y-6">
        <Card
          title={t("details")}
          actions={
            // Mirrors CreateAmendmentCaseHandler
            can("manageApplications") &&
            ["Active", "Suspended"].includes(record.status) && (
              <Button size="sm" variant="outline" onClick={() => setAmending(true)}>
                {t("amend.open")}
              </Button>
            )
          }
        >
          <DetailList
            items={[
              { label: t("number"), value: record.businessNumber ?? "—" },
              { label: t("type"), value: tBiz.has(record.businessType) ? tBiz(record.businessType) : record.businessType },
              { label: t("registered"), value: formatDate(record.createdAtUtc) },
              { label: t("updated"), value: formatDate(record.updatedAtUtc) },
              { label: t("expires"), value: formatDate(record.expirationDateUtc) },
              { label: t("renewed"), value: formatDate(record.lastRenewedAtUtc) },
              { label: t("shareCapital"), value: formatAmount(record.shareCapital) },
              { label: t("origin"), value: record.origin ? tOrigin(record.origin) : "—" },
              { label: t("contact"), value: [record.contactPhone, record.contactEmail].filter(Boolean).join(" · ") || "—" },
              {
                label: t("tin"),
                value: <TinValue id={record.id} tin={record.taxIdentificationNumber} editable={can("manageRegister")} />,
              },
              {
                label: t("commencement"),
                value: record.commencementDeclaredAtUtc
                  ? t("commencementBy", {
                      name: record.commencementDeclaredBy ?? "",
                      date: formatDate(record.commencementDeclaredAtUtc),
                    })
                  : t("commencementPending"),
              },
              {
                wide: true,
                label: t("address"),
                value: record.registeredAddress
                  ? [
                      record.registeredAddress.streetAddress,
                      record.registeredAddress.suco,
                      record.registeredAddress.administrativePost,
                      record.registeredAddress.municipality,
                    ]
                      .filter(Boolean)
                      .join(", ")
                  : "—",
              },
            ]}
          />
        </Card>

        <Tabs<Tab>
          label={record.legalName}
          value={tab}
          onChange={setTab}
          tabs={[
            { value: "activities", label: t("tabs.activities") },
            { value: "representatives", label: t("tabs.representatives") },
            { value: "history", label: t("tabs.history"), count: record.history.length },
            { value: "certificates", label: t("tabs.certificates") },
            { value: "documents", label: t("tabs.documents") },
          ]}
        />
        <div role="tabpanel">
          {tab === "activities" && <Activities id={record.id} editable={manages && record.activitiesEditable} onRequestChange={requestChange} />}
          {tab === "representatives" && (
            <Representatives
              id={record.id}
              editable={manages && record.peopleEditable}
              onRequestChange={requestChange}
              shareCapital={record.shareCapital}
            />
          )}
          {tab === "history" && (
            <Card>
              {record.history.length === 0 ? (
                <EmptyState message={t("history.empty")} />
              ) : (
                <ol className="divide-y divide-gray-100 dark:divide-gray-800">
                  {[...record.history]
                    .sort((a, b) => b.changedAtUtc.localeCompare(a.changedAtUtc))
                    .map((h) => (
                      <li key={h.id} className="py-3 first:pt-0">
                        <p className="text-sm font-medium text-gray-800 dark:text-white/90">
                          {t("history.change", { field: h.fieldName })}
                        </p>
                        <p className="mt-1 text-theme-sm text-gray-600 dark:text-gray-300">
                          <span className="text-gray-400">{t("history.from")}:</span> {h.oldValue ?? "—"}{" "}
                          <span aria-hidden="true">→</span>{" "}
                          <span className="text-gray-400">{t("history.to")}:</span> {h.newValue ?? "—"}
                        </p>
                        {h.changeReason && (
                          <p className="mt-1 text-theme-xs text-gray-500">{t("history.reason", { reason: h.changeReason })}</p>
                        )}
                        <p className="mt-1 text-theme-xs text-gray-400">
                          <UserName id={h.changedByUserId} /> · {formatDateTime(h.changedAtUtc)}
                        </p>
                      </li>
                    ))}
                </ol>
              )}
            </Card>
          )}
          {tab === "certificates" && (
            <CertificatesPanel
              recordId={record.id}
              issuable={!!record.businessNumber && (record.status === "Draft" || record.status === "Active")}
              canIssue={can("manageRegister")}
            />
          )}
          {tab === "documents" && (
            <Card bodyClassName="p-0">
              <DocumentsPanel businessRecordId={record.id} />
            </Card>
          )}
        </div>
      </div>
      {amending && <AmendmentDialog record={record} onClose={() => setAmending(false)} />}
      {changing && (
        <RegisterChangeDialog recordId={record.id} businessType={record.businessType} onClose={() => setChanging(false)} />
      )}
    </>
  );
}

function StatusActions({ id, status }: { id: string; status: string }) {
  const t = useTranslations("record.actions");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const actions = useRecordActions(id);
  const [dialog, setDialog] = useState<"commence" | "activate" | "suspend" | "revoke" | null>(null);
  const [reason, setReason] = useState("");
  const [signedBy, setSignedBy] = useState("");
  const { data: activities } = useRecordActivities(id);
  const { data: catalog } = useActivities(true);
  const { data: rules } = useProcessSettings();
  const { data: issued } = useDocuments({ businessRecordId: id, documentType: "RegistrationCertificate", pageSize: 1 });
  // Mirrors DeclareCommencementHandler
  const certificateMissing =
    !!rules?.requireCertificateBeforeActivation && !!issued && num(issued.totalCount) === 0;
  const declared = (activities ?? []).filter((a) => a.isActive);
  const catalogById = new Map((catalog ?? []).map((c) => [c.id, c]));

  // Mirrors BusinessRecord.DeclareCommencement / Activate / Suspend / Revoke guards in the domain
  const canCommence = status === "Draft";
  const canActivate = status === "Suspended";
  const canSuspend = status === "Active";
  const canRevoke = status === "Active" || status === "Suspended";

  const run = async () => {
    try {
      if (dialog === "commence") await actions.commence.mutateAsync(signedBy.trim());
      if (dialog === "activate") await actions.activate.mutateAsync();
      if (dialog === "suspend") await actions.suspend.mutateAsync(reason.trim());
      if (dialog === "revoke") await actions.revoke.mutateAsync(reason.trim());
      toast.success(t("done"));
      setDialog(null);
      setReason("");
    } catch (e) {
      toast.error(e);
    }
  };

  const pending =
    actions.commence.isPending || actions.activate.isPending || actions.suspend.isPending || actions.revoke.isPending;
  const needsReason = dialog === "suspend" || dialog === "revoke";

  return (
    <>
      {canCommence && <Button onClick={() => setDialog("commence")}>{t("commence")}</Button>}
      {canActivate && (
        <Button variant="outline" onClick={() => setDialog("activate")}>
          {t("activate")}
        </Button>
      )}
      {canSuspend && (
        <Button variant="outline" onClick={() => setDialog("suspend")}>
          {t("suspend")}
        </Button>
      )}
      {canRevoke && (
        <Button variant="danger" onClick={() => setDialog("revoke")}>
          {t("revoke")}
        </Button>
      )}
      <Dialog
        open={!!dialog}
        onClose={() => setDialog(null)}
        title={
          dialog === "commence"
            ? t("commenceTitle")
            : dialog === "activate"
              ? t("activate")
              : dialog === "suspend"
                ? t("suspendTitle")
                : t("revokeTitle")
        }
        description={
          dialog === "commence"
            ? t("commenceHelp")
            : dialog === "activate"
              ? t("activateConfirm")
              : dialog === "suspend"
                ? t("suspendHelp")
                : t("revokeHelp")
        }
        footer={
          <>
            <Button variant="outline" onClick={() => setDialog(null)}>
              {tCommon("cancel")}
            </Button>
            <Button
              variant={dialog === "revoke" ? "danger" : "primary"}
              onClick={run}
              loading={pending}
              disabled={(needsReason && !reason.trim()) || (dialog === "commence" && (!signedBy.trim() || declared.length === 0 || certificateMissing))}
            >
              {tCommon("confirm")}
            </Button>
          </>
        }
      >
        {dialog === "commence" && (
          <>
            {certificateMissing && <Alert variant="warning" title={t("noCertificateTitle")} message={t("noCertificate")} />}
            {declared.length === 0 ? (
              <Alert variant="warning" title={t("noActivitiesTitle")} message={t("noActivities")} />
            ) : (
              <div>
                <p className="mb-2 text-sm font-medium text-gray-700 dark:text-gray-400">{t("declaredActivities")}</p>
                <ul className="space-y-1 text-sm text-gray-800 dark:text-white/90">
                  {declared.map((a) => (
                    <li key={a.id}>
                      <span className="font-mono text-theme-xs text-gray-500">{a.activityCode}</span> {a.description}
                      <LicenceNote activity={catalogById.get(a.economicActivityId)} />
                    </li>
                  ))}
                </ul>
              </div>
            )}
            <TextField label={t("signedBy")} hint={t("signedByHint")} maxLength={200} value={signedBy} onChange={setSignedBy} />
          </>
        )}
        {needsReason && <TextAreaField label={t("reason")} rows={3} maxLength={1000} value={reason} onChange={setReason} />}
      </Dialog>
    </>
  );
}

function Activities({ id, editable, onRequestChange }: { id: string; editable: boolean; onRequestChange?: () => void }) {
  const t = useTranslations("record.activities");
  const tTabs = useTranslations("record.tabs");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { data, isLoading, error, refetch } = useRecordActivities(id);
  const actions = useRecordActions(id);
  const [adding, setAdding] = useState(false);
  const [economicActivityId, setEconomicActivityId] = useState("");
  const [primary, setPrimary] = useState(false);
  const [ending, setEnding] = useState<string | null>(null);

  const add = async () => {
    try {
      await actions.addActivity.mutateAsync({
        economicActivityId,
        isPrimary: primary,
        startDate: null,
      });
      toast.success(t("added"));
      setAdding(false);
      setEconomicActivityId("");
      setPrimary(false);
      refetch();
    } catch (e) {
      toast.error(e);
    }
  };

  const end = async () => {
    if (!ending) return;
    try {
      await actions.endActivity.mutateAsync(ending);
      toast.success(t("endedDone"));
      setEnding(null);
      refetch();
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Card actions={<EditButton editable={editable} add={t("add")} onAdd={() => setAdding(true)} onRequestChange={onRequestChange} />} title={tTabs("activities")}>
      {isLoading ? (
        <LoadingBlock rows={3} />
      ) : error ? (
        <ErrorState error={error} onRetry={() => refetch()} />
      ) : !data?.length ? (
        <EmptyState message={t("empty")} />
      ) : (
        <ul className="divide-y divide-gray-100 dark:divide-gray-800">
          {data.map((a) => (
            <li key={a.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0">
              <div>
                <p className="flex flex-wrap items-center gap-2 text-sm font-medium text-gray-800 dark:text-white/90">
                  <span className="font-mono text-theme-xs text-gray-500">{a.activityCode}</span>
                  {a.description}
                  {a.isPrimary && (
                    <Badge size="sm" color="primary">
                      {t("primary")}
                    </Badge>
                  )}
                </p>
                <p className="mt-0.5 text-theme-xs text-gray-500">
                  {a.isActive ? t("since", { date: formatDate(a.startDate) }) : t("ended", { date: formatDate(a.endDate) })}
                </p>
              </div>
              {editable && a.isActive && (
                <Button size="sm" variant="ghost" onClick={() => setEnding(a.id)}>
                  {t("end")}
                </Button>
              )}
            </li>
          ))}
        </ul>
      )}

      <Dialog
        open={adding}
        onClose={() => setAdding(false)}
        title={t("add")}
        footer={
          <>
            <Button variant="outline" onClick={() => setAdding(false)}>
              {tCommon("cancel")}
            </Button>
            <Button onClick={add} loading={actions.addActivity.isPending} disabled={!economicActivityId}>
              {tCommon("save")}
            </Button>
          </>
        }
      >
        <ActivityPicker
          label={t("select")}
          placeholder={t("placeholder")}
          value={economicActivityId}
          onChange={setEconomicActivityId}
        />
        <label className="flex items-center gap-2 text-sm text-gray-700 dark:text-gray-300">
          <input type="checkbox" checked={primary} onChange={(e) => setPrimary(e.target.checked)} className="size-4 accent-brand-500" />
          {t("primary")}
        </label>
      </Dialog>

      <Dialog
        open={!!ending}
        onClose={() => setEnding(null)}
        title={t("end")}
        description={t("endConfirm")}
        footer={
          <>
            <Button variant="outline" onClick={() => setEnding(null)}>
              {tCommon("cancel")}
            </Button>
            <Button variant="danger" onClick={end} loading={actions.endActivity.isPending}>
              {tCommon("confirm")}
            </Button>
          </>
        }
      />
    </Card>
  );
}

/** Adds directly while the business is being set up; afterwards asks for a change through an application. */
function EditButton({
  editable,
  add,
  onAdd,
  onRequestChange,
}: {
  editable: boolean;
  add: string;
  onAdd: () => void;
  onRequestChange?: () => void;
}) {
  const t = useTranslations("record.change");
  if (editable)
    return (
      <Button size="sm" onClick={onAdd}>
        {add}
      </Button>
    );
  return onRequestChange ? (
    <Button size="sm" variant="outline" onClick={onRequestChange}>
      {t("open")}
    </Button>
  ) : null;
}

function Representatives({
  id,
  editable,
  onRequestChange,
  shareCapital,
}: {
  id: string;
  editable: boolean;
  onRequestChange?: () => void;
  shareCapital?: number | string | null;
}) {
  const t = useTranslations("record.representatives");
  const tTabs = useTranslations("record.tabs");
  const tId = useTranslations("idDocumentType");
  const tCivil = useTranslations("civilStatus");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { data, isLoading, error, refetch } = useRecordRepresentatives(id);
  const actions = useRecordActions(id);
  const [adding, setAdding] = useState(false);
  const empty = {
    fullName: "",
    identificationType: "NationalId",
    identificationNumber: "",
    role: "",
    notes: "",
    contribution: "",
    nationality: "",
    civilStatus: "",
    personalTin: "",
    phone: "",
  };
  const [form, setForm] = useState(empty);
  const capital = Number(shareCapital ?? 0);
  const [removing, setRemoving] = useState<string | null>(null);
  const [reason, setReason] = useState("");

  const add = async () => {
    try {
      await actions.addRepresentative.mutateAsync({
        fullName: form.fullName.trim(),
        identificationNumber: form.identificationNumber.trim(),
        role: form.role.trim(),
        notes: form.notes.trim() || null,
        appointedDate: null,
        capitalContribution: parseAmount(form.contribution),
        identificationType: form.identificationType || null,
        nationality: form.nationality.trim() || null,
        civilStatus: form.civilStatus || null,
        personalTaxIdentificationNumber: form.personalTin.trim() || null,
        phoneNumber: form.phone.trim() || null,
      });
      toast.success(t("added"));
      setAdding(false);
      setForm(empty);
      refetch();
    } catch (e) {
      toast.error(e);
    }
  };

  const remove = async () => {
    if (!removing) return;
    try {
      await actions.revokeRepresentative.mutateAsync({ repId: removing, reason: reason.trim() });
      toast.success(t("removed"));
      setRemoving(null);
      setReason("");
      refetch();
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Card title={tTabs("representatives")} actions={<EditButton editable={editable} add={t("add")} onAdd={() => setAdding(true)} onRequestChange={onRequestChange} />}>
      {isLoading ? (
        <LoadingBlock rows={3} />
      ) : error ? (
        <ErrorState error={error} onRetry={() => refetch()} />
      ) : !data?.length ? (
        <EmptyState message={t("empty")} />
      ) : (
        <ul className="divide-y divide-gray-100 dark:divide-gray-800">
          {data.map((r) => (
            <li key={r.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0">
              <div>
                <p className="text-sm font-medium text-gray-800 dark:text-white/90">
                  {r.fullName} <span className="font-normal text-gray-500">· {r.role}</span>
                </p>
                {r.capitalContribution != null && (
                  <p className="mt-0.5 text-theme-xs text-gray-600 dark:text-gray-300">
                    {t("holds", { amount: formatAmount(r.capitalContribution) })}
                    {capital > 0 && ` (${Math.round((Number(r.capitalContribution) / capital) * 1000) / 10}%)`}
                  </p>
                )}
                <p className="mt-0.5 text-theme-xs text-gray-500">
                  {r.identificationType && `${tId.has(r.identificationType) ? tId(r.identificationType) : r.identificationType} `}
                  <span className="font-mono">{r.identificationNumber}</span> ·{" "}
                  {r.isActive ? t("appointed", { date: formatDate(r.appointedDate) }) : t("revoked", { date: formatDate(r.revokedDate) })}
                </p>
                {(r.nationality || r.civilStatus || r.personalTaxIdentificationNumber || r.phoneNumber) && (
                  <p className="mt-0.5 text-theme-xs text-gray-500">
                    {[
                      r.nationality,
                      r.civilStatus && (tCivil.has(r.civilStatus) ? tCivil(r.civilStatus) : r.civilStatus),
                      r.personalTaxIdentificationNumber && t("personalTinValue", { tin: r.personalTaxIdentificationNumber }),
                      r.phoneNumber,
                    ]
                      .filter(Boolean)
                      .join(" · ")}
                  </p>
                )}
              </div>
              {editable && r.isActive && (
                <Button size="sm" variant="ghost" onClick={() => setRemoving(r.id)}>
                  {t("remove")}
                </Button>
              )}
            </li>
          ))}
        </ul>
      )}

      <Dialog
        open={adding}
        onClose={() => setAdding(false)}
        title={t("add")}
        footer={
          <>
            <Button variant="outline" onClick={() => setAdding(false)}>
              {tCommon("cancel")}
            </Button>
            <Button
              onClick={add}
              loading={actions.addRepresentative.isPending}
              disabled={!form.fullName.trim() || !form.identificationNumber.trim() || !form.role.trim()}
            >
              {tCommon("save")}
            </Button>
          </>
        }
      >
        <TextField label={t("name")} maxLength={200} value={form.fullName} onChange={(v) => setForm({ ...form, fullName: v })} />
        <SelectField
          label={t("idType")}
          value={form.identificationType}
          onChange={(v) => setForm({ ...form, identificationType: v })}
          placeholder={t("notRecorded")}
          options={ID_DOCUMENT_TYPES.map((d) => ({ value: d, label: tId(d) }))}
        />
        <TextField
          label={t("idNumber")}
          maxLength={50}
          value={form.identificationNumber}
          onChange={(v) => setForm({ ...form, identificationNumber: v })}
        />
        <TextField
          label={t("role")}
          maxLength={100}
          placeholder={t("rolePlaceholder")}
          value={form.role}
          onChange={(v) => setForm({ ...form, role: v })}
        />
        <TextField
          label={t("contribution")}
          optional
          inputMode="decimal"
          maxLength={20}
          value={form.contribution}
          onChange={(v) => setForm({ ...form, contribution: v })}
        />
        <TextField
          label={t("nationality")}
          optional
          maxLength={100}
          value={form.nationality}
          onChange={(v) => setForm({ ...form, nationality: v })}
        />
        <SelectField
          label={t("civilStatus")}
          value={form.civilStatus}
          onChange={(v) => setForm({ ...form, civilStatus: v })}
          placeholder={t("notRecorded")}
          options={CIVIL_STATUSES.map((c) => ({ value: c, label: tCivil(c) }))}
        />
        <TextField
          label={t("personalTin")}
          optional
          maxLength={50}
          value={form.personalTin}
          onChange={(v) => setForm({ ...form, personalTin: v })}
        />
        <TextField label={t("phone")} optional maxLength={50} value={form.phone} onChange={(v) => setForm({ ...form, phone: v })} />
        <TextAreaField label={t("notes")} optional rows={2} maxLength={1000} value={form.notes} onChange={(v) => setForm({ ...form, notes: v })} />
      </Dialog>

      <Dialog
        open={!!removing}
        onClose={() => setRemoving(null)}
        title={t("removeTitle")}
        footer={
          <>
            <Button variant="outline" onClick={() => setRemoving(null)}>
              {tCommon("cancel")}
            </Button>
            <Button variant="danger" onClick={remove} loading={actions.revokeRepresentative.isPending}>
              {tCommon("confirm")}
            </Button>
          </>
        }
      >
        <TextAreaField label={t("removeReason")} optional rows={2} maxLength={1000} value={reason} onChange={setReason} />
      </Dialog>
    </Card>
  );
}

/** The TIN issued by the tax authority (ATTL), which staff record once the business has it. */
function TinValue({ id, tin, editable }: { id: string; tin?: string | null; editable: boolean }) {
  const t = useTranslations("record");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { setTin } = useRecordActions(id);
  const [open, setOpen] = useState(false);
  const [value, setValue] = useState(tin ?? "");

  const save = async () => {
    try {
      await setTin.mutateAsync(value.trim());
      toast.success(t("tinSaved"));
      setOpen(false);
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <span className="flex flex-wrap items-center gap-2">
      {tin ? <span className="font-mono">{tin}</span> : <span className="font-normal text-gray-400">{t("tinPending")}</span>}
      {editable && (
        <button type="button" onClick={() => setOpen(true)} className="text-theme-xs font-medium text-brand-600 hover:underline dark:text-brand-400">
          {tin ? tCommon("edit") : t("tinRecord")}
        </button>
      )}
      <Dialog
        open={open}
        onClose={() => setOpen(false)}
        title={t("tinTitle")}
        description={t("tinHelp")}
        footer={
          <>
            <Button variant="outline" onClick={() => setOpen(false)}>
              {tCommon("cancel")}
            </Button>
            <Button onClick={save} loading={setTin.isPending} disabled={!value.trim()}>
              {tCommon("save")}
            </Button>
          </>
        }
      >
        <TextField label={t("tin")} maxLength={30} value={value} onChange={setValue} />
      </Dialog>
    </span>
  );
}
