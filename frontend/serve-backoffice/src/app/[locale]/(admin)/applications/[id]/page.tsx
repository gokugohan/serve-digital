"use client";

import ActionPanel from "@/components/applications/ActionPanel";
import History from "@/components/applications/History";
import StageTracker from "@/components/applications/StageTracker";
import {
  ApplicationStatusBadge,
  Card,
  DetailList,
  ErrorState,
  LoadingBlock,
  PageHeader,
  Tabs,
  UserName,
} from "@/components/common/Page";
import ApplicationDetailsCard from "@/components/applications/ApplicationDetailsCard";
import { DeadlineBadge } from "@/components/applications/DeadlineBadge";
import DocumentChecklist from "@/components/applications/DocumentChecklist";
import DocumentsPanel from "@/components/documents/DocumentsPanel";
import Alert from "@/components/ui/alert/Alert";
import { Link } from "@/i18n/navigation";
import { ApiError } from "@/lib/api/client";
import { formatDate } from "@/lib/format";
import { useApplication } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { use, useState } from "react";

type Tab = "application" | "work" | "history" | "documents";

export default function ApplicationPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations("application");
  const tStatusHelp = useTranslations("applicationStatusHelp");
  const tType = useTranslations("applicationType");
  const tBiz = useTranslations("businessType");
  const tCommon = useTranslations("common");
  const [tab, setTab] = useState<Tab>("work");
  const tDetails = useTranslations("application.details");
  const tChecklist = useTranslations("application.checklist");
  const { data: app, isLoading, error, refetch } = useApplication(id);

  const back = { href: "/applications", label: t("back") };

  if (isLoading) {
    return (
      <>
        <PageHeader title={tCommon("loading")} back={back} />
        <LoadingBlock rows={6} />
      </>
    );
  }

  if (error || !app) {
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

  const latestCorrection = app.correctionRequests.at(-1);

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
        description={`${app.caseReference} · ${tType.has(app.caseType) ? tType(app.caseType) : app.caseType}`}
      />

      <div className="grid grid-cols-1 gap-6 xl:grid-cols-3">
        <div className="space-y-6 xl:col-span-2">
          <Card>
            <StageTracker status={app.status} />
            <div className="mt-6 rounded-xl bg-gray-50 p-4 dark:bg-white/3">
              <p className="text-sm text-gray-800 dark:text-white/90">
                {app.status === "Draft" && app.intakeChannel === "Counter"
                  ? tStatusHelp("DraftCounter")
                  : tStatusHelp.has(app.status)
                    ? tStatusHelp(app.status)
                    : app.status}
              </p>
              <p className="mt-1 text-theme-sm text-gray-500 dark:text-gray-400">
                <span className="font-medium text-gray-700 dark:text-gray-300">{t("nextStep")}:</span>{" "}
                {t.has(`next.${app.status}`) ? t(`next.${app.status}`) : "—"}
              </p>
            </div>
            {app.status === "ReturnedForCorrection" && latestCorrection && (
              <div className="mt-4">
                <Alert
                  variant="warning"
                  title={t("corrections")}
                  message={`${latestCorrection.instructions} — ${latestCorrection.items
                    .map((i) => `${i.fieldOrDocument}: ${i.description}`)
                    .join("; ")}`}
                />
              </div>
            )}
          </Card>

          <div>
            <Tabs<Tab>
              label={app.caseReference}
              value={tab}
              onChange={setTab}
              tabs={[
                { value: "work", label: t("tabs.work") },
                { value: "application", label: tDetails("title") },
                { value: "history", label: t("tabs.history") },
                { value: "documents", label: t("tabs.documents") },
              ]}
            />
            <div className="mt-4" role="tabpanel">
              {tab === "work" && <ActionPanel application={app} />}
              {tab === "application" && <ApplicationDetailsCard application={app} />}
              {tab === "history" && (
                <Card>
                  <History application={app} />
                </Card>
              )}
              {tab === "documents" && (
                <div className="space-y-6">
                  {app.caseType === "NewRegistration" && (
                    <Card title={tChecklist("title")} description={tChecklist("help")}>
                      <DocumentChecklist caseId={app.id} />
                    </Card>
                  )}
                  <Card bodyClassName="p-0">
                    <DocumentsPanel caseId={app.id} />
                  </Card>
                </div>
              )}
            </div>
          </div>
        </div>

        <aside className="space-y-6">
          <Card title={app.caseReference}>
            <DetailList
              columns={1}
              items={[
                app.intakeChannel === "Counter" && app.application.applicant
                  ? { label: t("applicant"), value: app.application.applicant.fullName }
                  : { label: t("applicant"), value: <UserName id={app.applicantId} /> },
                ...(app.intakeChannel === "Counter"
                  ? [{ label: t("capturedBy"), value: <UserName id={app.applicantId} /> }]
                  : []),
                {
                  label: t("businessType"),
                  value: tBiz.has(app.businessType) ? tBiz(app.businessType) : app.businessType,
                },
                {
                  label: t("applicationType"),
                  value: tType.has(app.caseType) ? tType(app.caseType) : app.caseType,
                },
                ...(app.nameCertificateRequired || app.nameCertificate
                  ? [
                      {
                        label: t("nameCertificate"),
                        value: app.nameCertificate ? (
                          <span className="font-mono text-theme-xs">{app.nameCertificate.certificateNumber}</span>
                        ) : (
                          <span className="text-error-600 dark:text-error-400">{t("noNameCertificate")}</span>
                        ),
                      },
                    ]
                  : []),
                { label: t("created"), value: formatDate(app.createdAtUtc) },
                { label: t("submitted"), value: formatDate(app.submittedAtUtc) },
                ...(app.receiptNumber
                  ? [
                      {
                        label: t("receipt"),
                        value: (
                          <a
                            href={`/receipt/${app.id}`}
                            target="_blank"
                            rel="noopener"
                            className="font-mono text-theme-xs text-brand-600 hover:underline dark:text-brand-400"
                          >
                            {app.receiptNumber}
                          </a>
                        ),
                      },
                      {
                        label: t("collectionDue"),
                        value: <DeadlineBadge state={app.deadlineState} dueAtUtc={app.collectionDueAtUtc} />,
                      },
                    ]
                  : []),
                ...(app.changeReason
                  ? [
                      {
                        label: t("changeReason"),
                        value: <span className="block break-words whitespace-pre-line">{app.changeReason}</span>,
                      },
                    ]
                  : []),
                {
                  label: t("assignedTo"),
                  value: app.assignedToUserId ? <UserName id={app.assignedToUserId} /> : t("unassigned"),
                },
              ]}
            />
            {app.businessRecordId && (
              <Link
                href={`/register/${app.businessRecordId}`}
                className="mt-5 inline-flex text-theme-sm font-medium text-brand-600 hover:underline dark:text-brand-400"
              >
                {t("viewInRegister")} →
              </Link>
            )}
          </Card>
        </aside>
      </div>
    </>
  );
}
