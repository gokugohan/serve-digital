"use client";

import {
  ApplicationStatusBadge,
  Card,
  DetailList,
  Dialog,
  ErrorState,
  LoadingBlock,
  PageHeader,
} from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { TextField } from "@/components/form/Field";
import { BusinessTypeChoice } from "@/components/portal/BusinessTypeChoice";
import { ApplicationDocuments } from "@/components/portal/ApplicationDocuments";
import { JourneyTracker } from "@/components/portal/JourneyTracker";
import Alert from "@/components/ui/alert/Alert";
import Button from "@/components/ui/button/Button";
import { Link } from "@/i18n/navigation";
import { ApiError, num, type Schemas } from "@/lib/api/client";
import { APPLICANT_EDITABLE } from "@/lib/domain";
import { formatDate, formatDateTime } from "@/lib/format";
import { useApplication, useApplicationActions, useApplicationDocuments } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { use, useState } from "react";

type Application = Schemas["CaseDetailDto"];

export default function ApplicationPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations("application");
  const tCommon = useTranslations("common");
  const tType = useTranslations("applicationType");
  const { data: app, isLoading, error, refetch } = useApplication(id);
  const back = { href: "/applications", label: t("back") };

  if (isLoading) {
    return (
      <>
        <PageHeader title={tCommon("loading")} back={back} />
        <LoadingBlock rows={5} />
      </>
    );
  }
  if (error || !app) {
    const missing = error instanceof ApiError && (error.status === 404 || error.status === 403);
    return (
      <>
        <PageHeader title={missing ? tCommon("notFound") : tCommon("errorTitle")} back={back} />
        {!missing && (
          <Card>
            <ErrorState error={error} onRetry={() => refetch()} />
          </Card>
        )}
      </>
    );
  }

  const editable = APPLICANT_EDITABLE.includes(app.status);

  return (
    <>
      <PageHeader
        back={back}
        title={
          <span className="flex flex-wrap items-center gap-3">
            {app.legalName}
            <ApplicationStatusBadge status={app.status} />
          </span>
        }
        description={`${tType.has(app.caseType) ? tType(app.caseType) : app.caseType} · ${app.caseReference}`}
      />

      <div className="space-y-6">
        <StatusPanel application={app} />
        <DetailsCard application={app} />
        <Card title={t("documents")} description={editable ? t("documentsLead") : t("documentsLocked")} bodyClassName="p-0">
          <ApplicationDocuments caseId={app.id} editable={editable} />
        </Card>
        {editable && <SubmitBar application={app} />}
        <ProgressCard application={app} />
      </div>
    </>
  );
}

function StatusPanel({ application: app }: { application: Application }) {
  const t = useTranslations("application");
  const tStatus = useTranslations("application.status");
  const correction = app.correctionRequests.at(-1);
  const decision = app.decisions.at(-1);
  const has = (k: string) => tStatus.has(`${app.status}.${k}`);

  return (
    <Card>
      <JourneyTracker status={app.status} />
      <div className="mt-6">
        <h2 className="text-lg font-semibold text-gray-800 dark:text-white/90">
          {has("title") ? tStatus(`${app.status}.title`) : app.status}
        </h2>
        {has("body") && <p className="mt-1 text-sm text-gray-600 dark:text-gray-300">{tStatus(`${app.status}.body`)}</p>}
      </div>

      {app.status === "ReturnedForCorrection" && correction && (
        <div className="mt-5 rounded-xl border border-warning-300 bg-warning-50 p-4 dark:border-warning-500/30 dark:bg-warning-500/10">
          <h3 className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("corrections")}</h3>
          <p className="mt-0.5 text-theme-xs text-gray-500 dark:text-gray-400">
            {t("correctionsFrom", { date: formatDate(correction.requestedAtUtc) })}
          </p>
          <p className="mt-3 text-sm text-gray-700 dark:text-gray-300">{correction.instructions}</p>
          <ul className="mt-3 space-y-2">
            {correction.items.map((item) => (
              <li key={item.id} className="rounded-lg bg-white px-3 py-2 text-sm dark:bg-gray-900">
                <span className="font-medium text-gray-800 dark:text-white/90">{item.fieldOrDocument}</span>
                <span className="block text-gray-600 dark:text-gray-400">{item.description}</span>
              </li>
            ))}
          </ul>
        </div>
      )}

      {(app.status === "Approved" || app.status === "Rejected") && decision && (
        <div className="mt-5 rounded-xl bg-gray-50 p-4 dark:bg-white/3">
          <h3 className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("reasons")}</h3>
          <p className="mt-1 text-sm whitespace-pre-line text-gray-700 dark:text-gray-300">{decision.reasons}</p>
        </div>
      )}

      {app.status === "Approved" && (
        <Link
          href="/businesses"
          className="mt-5 inline-flex text-sm font-medium text-brand-600 hover:underline dark:text-brand-400"
        >
          {t("viewBusiness")} →
        </Link>
      )}
    </Card>
  );
}

function DetailsCard({ application: app }: { application: Application }) {
  const t = useTranslations("application");
  const tCommon = useTranslations("common");
  const tBiz = useTranslations("businessType");
  const tStart = useTranslations("start");
  const toast = useToast();
  const { updateDraft } = useApplicationActions(app.id);
  const [editing, setEditing] = useState(false);
  const [legalName, setLegalName] = useState(app.legalName);
  const [businessType, setBusinessType] = useState(app.businessType);

  // Only drafts can change name and type (RegistrationCase.UpdateDraft)
  const canEdit = app.status === "Draft" && app.caseType === "NewRegistration";

  const save = async () => {
    try {
      await updateDraft.mutateAsync({ legalName: legalName.trim(), businessType });
      toast.success(t("saved"));
      setEditing(false);
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Card
      title={t("details")}
      actions={
        canEdit && (
          <Button
            size="sm"
            variant="outline"
            onClick={() => {
              setLegalName(app.legalName);
              setBusinessType(app.businessType);
              setEditing(true);
            }}
          >
            {t("edit")}
          </Button>
        )
      }
    >
      <DetailList
        items={[
          { label: t("businessType"), value: tBiz.has(app.businessType) ? tBiz(app.businessType) : app.businessType },
          { label: t("reference"), value: app.caseReference },
          { label: t("started"), value: formatDate(app.createdAtUtc) },
          { label: t("submitted"), value: app.submittedAtUtc ? formatDate(app.submittedAtUtc) : t("notSubmitted") },
        ]}
      />
      <Dialog
        open={editing}
        onClose={() => setEditing(false)}
        title={t("editTitle")}
        footer={
          <>
            <Button variant="outline" onClick={() => setEditing(false)}>
              {tCommon("cancel")}
            </Button>
            <Button onClick={save} loading={updateDraft.isPending} disabled={!legalName.trim()}>
              {tCommon("save")}
            </Button>
          </>
        }
      >
        <TextField label={tStart("name")} maxLength={200} value={legalName} onChange={setLegalName} />
        <BusinessTypeChoice value={businessType} onChange={setBusinessType} legend={tStart("type")} />
      </Dialog>
    </Card>
  );
}

function SubmitBar({ application: app }: { application: Application }) {
  const t = useTranslations("application");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { submit } = useApplicationActions(app.id);
  const { data: documents } = useApplicationDocuments(app.id);
  const [confirming, setConfirming] = useState(false);
  const noDocuments = num(documents?.totalCount) === 0;
  const label = app.status === "ReturnedForCorrection" ? t("resubmit") : t("submit");

  const run = async () => {
    try {
      await submit.mutateAsync();
      toast.success(t("submittedDone"));
      setConfirming(false);
      window.scrollTo({ top: 0, behavior: "smooth" });
    } catch (e) {
      setConfirming(false);
      toast.error(e);
    }
  };

  return (
    <div className="flex flex-col gap-3 rounded-2xl border border-brand-200 bg-brand-25 p-5 sm:flex-row sm:items-center sm:justify-between dark:border-brand-500/30 dark:bg-brand-500/5">
      <p className="text-sm text-gray-700 dark:text-gray-300">{t("submitBody")}</p>
      <Button onClick={() => setConfirming(true)} className="shrink-0">
        {label}
      </Button>
      <Dialog
        open={confirming}
        onClose={() => setConfirming(false)}
        title={t("submitTitle")}
        description={t("submitBody")}
        footer={
          <>
            <Button variant="outline" onClick={() => setConfirming(false)}>
              {tCommon("cancel")}
            </Button>
            <Button onClick={run} loading={submit.isPending}>
              {label}
            </Button>
          </>
        }
      >
        {noDocuments && <Alert variant="warning" title={t("documents")} message={t("submitNoDocs")} />}
      </Dialog>
    </div>
  );
}

function ProgressCard({ application: app }: { application: Application }) {
  const t = useTranslations("application");
  const tStatus = useTranslations("applicationStatus");
  const label = (s: string) => (tStatus.has(s) ? tStatus(s) : s);

  // Several internal SERVE steps share one applicant-facing label; show each label change once
  const entries = [...app.statusHistory]
    .sort((a, b) => a.changedAtUtc.localeCompare(b.changedAtUtc))
    .filter((h, i, all) => i === 0 || label(h.toStatus) !== label(all[i - 1]!.toStatus))
    .reverse();

  return (
    <Card title={t("history")}>
      <ol className="relative space-y-5 border-s border-gray-200 ps-6 dark:border-gray-800">
        {entries.map((h) => (
          <li key={h.id} className="relative">
            <span
              aria-hidden="true"
              className="absolute -start-[1.95rem] top-1 size-3 rounded-full border-2 border-white bg-brand-500 dark:border-gray-900"
            />
            <p className="text-sm font-medium text-gray-800 dark:text-white/90">{label(h.toStatus)}</p>
            <time dateTime={h.changedAtUtc} className="text-theme-xs text-gray-500 dark:text-gray-400">
              {formatDateTime(h.changedAtUtc)}
            </time>
          </li>
        ))}
      </ol>
    </Card>
  );
}
