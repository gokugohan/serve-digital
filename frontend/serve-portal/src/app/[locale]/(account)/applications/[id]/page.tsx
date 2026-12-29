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
import { StepTitle } from "@/components/common/StepTitle";
import { useToast } from "@/components/common/Toast";
import { ApplicationSummary, type ApplicationSummaryValue } from "@/components/portal/ApplicationForm";
import { ApplicationDocuments } from "@/components/portal/ApplicationDocuments";
import { DocumentChecklist } from "@/components/portal/DocumentChecklist";
import { JourneyTracker } from "@/components/portal/JourneyTracker";
import Button from "@/components/ui/button/Button";
import { Link } from "@/i18n/navigation";
import { ApiError, num, type Schemas } from "@/lib/api/client";
import { APPLICANT_EDITABLE } from "@/lib/domain";
import { formatDate, formatDateTime } from "@/lib/format";
import { useApplication, useApplicationActions, useApplicationDocuments, useDocumentChecklist } from "@/lib/queries";
import { cn } from "@/utils";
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
        {app.caseType === "NewRegistration" && (
          <Card
            title={<StepTitle step={2}>{t("checklist.title")}</StepTitle>}
            description={t("checklist.help")}
          >
            <DocumentChecklist caseId={app.id} businessType={app.businessType} />
          </Card>
        )}
        <Card
          title={<StepTitle step={app.caseType === "NewRegistration" ? 3 : 2}>{t("documents")}</StepTitle>}
          description={editable ? t("documentsLead") : t("documentsLocked")}
          bodyClassName="p-0"
        >
          <ApplicationDocuments caseId={app.id} editable={editable} />
        </Card>
        {editable && <SubmitBar application={app} step={app.caseType === "NewRegistration" ? 4 : 3} />}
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

/** The saved details in the shape the form's summary shows; null until the applicant has filled them in. */
function summaryOf(app: Application): ApplicationSummaryValue | null {
  const d = app.application;
  if (!d.applicant || !d.address) return null;
  return {
    legalName: app.legalName,
    businessType: app.businessType,
    applicant: d.applicant,
    address: d.address,
    shareCapital: d.shareCapital,
    business: d.business,
    activities: d.activities,
    people: d.people,
  };
}

function DetailsCard({ application: app }: { application: Application }) {
  const t = useTranslations("application");
  const tBiz = useTranslations("businessType");
  const canEdit = APPLICANT_EDITABLE.includes(app.status) && app.caseType === "NewRegistration";
  const missing = app.application.missing;
  const summary = summaryOf(app);

  return (
    <Card
      title={<StepTitle step={1}>{t("details")}</StepTitle>}
      actions={
        canEdit && (
          <Link
            href={`/applications/${app.id}/edit`}
            className={cn(
              "inline-flex h-9 items-center rounded-lg px-3.5 text-theme-sm font-medium",
              missing.length > 0
                ? "bg-brand-500 text-white hover:bg-brand-600"
                : "text-gray-700 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3",
            )}
          >
            {missing.length > 0 ? t("fillIn") : t("edit")}
          </Link>
        )
      }
    >
      <DetailList
        items={[
          { label: t("businessType"), value: tBiz.has(app.businessType) ? tBiz(app.businessType) : app.businessType },
          { label: t("reference"), value: app.caseReference },
          ...(app.nameCertificateRequired || app.nameCertificate
            ? [
                {
                  label: t("nameCertificate"),
                  value: app.nameCertificate ? app.nameCertificate.certificateNumber : t("noNameCertificate"),
                },
              ]
            : []),
          { label: t("started"), value: formatDate(app.createdAtUtc) },
          { label: t("submitted"), value: app.submittedAtUtc ? formatDate(app.submittedAtUtc) : t("notSubmitted") },
          ...(app.receiptNumber
            ? [
                { label: t("receipt"), value: app.receiptNumber },
                { label: t("collectionDue"), value: formatDate(app.collectionDueAtUtc) },
              ]
            : []),
        ]}
      />
      {app.caseType === "ActivityAddition" && (
        <div className="mt-5">
          <h3 className="text-theme-xs font-medium text-gray-500 uppercase dark:text-gray-400">{t("requestedActivities")}</h3>
          <ul className="mt-2 space-y-1 text-sm text-gray-800 dark:text-white/90">
            {app.application.activities.map((a) => (
              <li key={a.id}>
                <span className="font-mono text-theme-xs text-gray-500">{a.activityCode}</span> {a.description}
              </li>
            ))}
          </ul>
        </div>
      )}
      {canEdit && missing.length > 0 && (
        <p className="mt-5 border-s-4 border-accent bg-warning-50 px-4 py-3 text-sm text-gray-800 dark:bg-warning-500/10 dark:text-white/90">
          {t("stillNeeded", { items: missing.join(", ") })}
        </p>
      )}
      {summary && (
        <div className="mt-6 border-t border-gray-100 pt-5 dark:border-gray-800">
          <ApplicationSummary value={summary} />
        </div>
      )}
    </Card>
  );
}

function SubmitBar({ application: app, step }: { application: Application; step: number }) {
  const t = useTranslations("application");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { submit } = useApplicationActions(app.id);
  const tType = useTranslations("documentType");
  const { data: documents } = useApplicationDocuments(app.id);
  const { data: checklist } = useDocumentChecklist(app.id, app.businessType);
  const [confirming, setConfirming] = useState(false);
  const noDocuments = num(documents?.totalCount) === 0;
  const missingDocs = checklist?.applies ? checklist.missingRequired : [];
  // Mirrors SubmitCaseHandler: a new registration needs SERVE's required documents, anything else at least one
  const needsDocuments = !checklist || missingDocs.length > 0 || (!checklist.applies && noDocuments);
  const missingDetails = app.application.missing;
  const needsCertificate = app.nameCertificateRequired && !app.nameCertificate;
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
      <p className="text-sm text-gray-700 dark:text-gray-300">
        <StepTitle step={step}>
          <strong className="font-semibold text-gray-800 dark:text-white/90">{t("submitStep")}</strong>
        </StepTitle>
        <span className="mt-2 block">
        {needsCertificate ? (
          <>
            {t("needCertificate")}{" "}
            <Link href="/names" className="font-medium text-brand-600 hover:underline dark:text-brand-400">
              {t("reserveName")}
            </Link>
          </>
        ) : missingDetails.length > 0 ? (
          <>
            {t("needDetails")}{" "}
            <Link href={`/applications/${app.id}/edit`} className="font-medium text-brand-600 hover:underline dark:text-brand-400">
              {t("fillIn")}
            </Link>
          </>
        ) : needsDocuments && checklist ? (
          missingDocs.length > 0 ? (
            t("needDocuments", { items: missingDocs.map((d) => (tType.has(d) ? tType(d) : d)).join(", ") })
          ) : (
            t("needAnyDocument")
          )
        ) : (
          t("submitBody")
        )}
        </span>
      </p>
      <Button onClick={() => setConfirming(true)} className="shrink-0" disabled={needsCertificate || missingDetails.length > 0 || needsDocuments}>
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
      />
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
