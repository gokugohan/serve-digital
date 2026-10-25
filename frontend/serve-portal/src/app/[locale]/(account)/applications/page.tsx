"use client";

import { ApplicationStatusBadge, Card, EmptyState, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
import { Link } from "@/i18n/navigation";
import type { Schemas } from "@/lib/api/client";
import { NEEDS_APPLICANT } from "@/lib/domain";
import { formatDate } from "@/lib/format";
import { useMyApplications } from "@/lib/queries";
import { useTranslations } from "next-intl";

type Application = Schemas["CaseSummaryDto"];
const FINISHED = ["Approved", "Rejected", "Closed"];

export default function MyApplicationsPage() {
  const t = useTranslations("applications");
  const { data, isLoading, error, refetch } = useMyApplications();
  const items = data?.items ?? [];

  const groups = [
    { key: "needsYou", items: items.filter((a) => NEEDS_APPLICANT.includes(a.status)) },
    { key: "inProgress", items: items.filter((a) => !NEEDS_APPLICANT.includes(a.status) && !FINISHED.includes(a.status)) },
    { key: "finished", items: items.filter((a) => FINISHED.includes(a.status)) },
  ] as const;

  const startLink = (label: string) => (
    <Link
      href="/applications/new"
      className="inline-flex h-11 items-center justify-center rounded-lg bg-brand-500 px-5 text-sm font-medium text-white shadow-theme-xs hover:bg-brand-600"
    >
      {label}
    </Link>
  );

  return (
    <>
      <PageHeader title={t("title")} description={t("lead")} actions={items.length > 0 && startLink(t("start"))} />

      {isLoading ? (
        <LoadingBlock rows={4} />
      ) : error ? (
        <Card>
          <ErrorState error={error} onRetry={() => refetch()} />
        </Card>
      ) : items.length === 0 ? (
        <Card>
          <EmptyState message={t("empty")} action={startLink(t("emptyAction"))} />
        </Card>
      ) : (
        <div className="space-y-8">
          {groups.map(
            (g) =>
              g.items.length > 0 && (
                <section key={g.key} aria-labelledby={`group-${g.key}`}>
                  <h2 id={`group-${g.key}`} className="mb-3 text-theme-sm font-semibold text-gray-500 uppercase dark:text-gray-400">
                    {t(g.key)}
                  </h2>
                  <ul className="grid gap-3">
                    {g.items.map((a) => (
                      <li key={a.id}>
                        <ApplicationCard application={a} highlight={g.key === "needsYou"} />
                      </li>
                    ))}
                  </ul>
                </section>
              ),
          )}
        </div>
      )}
    </>
  );
}

function ApplicationCard({ application: a, highlight }: { application: Application; highlight: boolean }) {
  const t = useTranslations("applications");
  const tType = useTranslations("applicationType");
  const tStatus = useTranslations("application.status");
  return (
    <Link
      href={`/applications/${a.id}`}
      className={`block rounded-2xl border bg-white p-5 transition hover:border-brand-300 focus-visible:ring-3 focus-visible:ring-brand-500/20 focus-visible:outline-hidden dark:bg-white/3 dark:hover:border-brand-800 ${
        highlight ? "border-warning-300 dark:border-warning-500/40" : "border-gray-200 dark:border-gray-800"
      }`}
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="truncate text-base font-semibold text-gray-800 dark:text-white/90">{a.legalName}</p>
          <p className="mt-0.5 text-theme-sm text-gray-500 dark:text-gray-400">
            {tType.has(a.caseType) ? tType(a.caseType) : a.caseType} · {t("reference", { ref: a.caseReference })}
          </p>
        </div>
        <ApplicationStatusBadge status={a.status} />
      </div>
      <p className="mt-3 text-sm text-gray-600 dark:text-gray-300">
        {tStatus.has(`${a.status}.title`) ? tStatus(`${a.status}.title`) : a.status}
      </p>
      <p className="mt-1 text-theme-xs text-gray-400">{t("updated", { date: formatDate(a.createdAtUtc) })}</p>
    </Link>
  );
}
