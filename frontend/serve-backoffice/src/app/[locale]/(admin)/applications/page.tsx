"use client";

import { DataTable, type Column } from "@/components/common/DataTable";
import {
  ApplicationStatusBadge,
  Card,
  EmptyState,
  ErrorState,
  LoadingBlock,
  PageHeader,
  Pagination,
  Tabs,
  UserName,
} from "@/components/common/Page";
import { SelectField } from "@/components/form/Field";
import { Link, useRouter } from "@/i18n/navigation";
import { num, type Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { DeadlineBadge } from "@/components/applications/DeadlineBadge";
import { APPLICATION_STATUSES, OPEN_FOR_STAFF, STAGE_QUEUES } from "@/lib/domain";
import { formatDate } from "@/lib/format";
import { useApplications, type ApplicationFilters } from "@/lib/queries";
import { useUrlState } from "@/lib/useUrlState";
import { useTranslations } from "next-intl";
import { Suspense, useEffect, useState } from "react";

type Tab = "needsAction" | "intake" | "review" | "decision" | "overdue" | "drafts" | "mine" | "returned" | "decided" | "all";
const PAGE_SIZE = 20;

export default function ApplicationsPage() {
  return (
    <Suspense>
      <Applications />
    </Suspense>
  );
}

function Applications() {
  const t = useTranslations("applications");
  const tStatus = useTranslations("applicationStatus");
  const tType = useTranslations("applicationType");
  const tBiz = useTranslations("businessType");
  const { user } = useAuth();
  const router = useRouter();
  const [state, setState] = useUrlState({ tab: "needsAction", status: "", q: "", page: "1" });
  const tab = state.tab as Tab;
  const page = Number(state.page) || 1;

  // Debounced search box, synced to the URL
  const [search, setSearch] = useState(state.q);
  const [syncedQ, setSyncedQ] = useState(state.q);
  if (syncedQ !== state.q) {
    // The URL changed (back button, header search): adopt it in the input
    setSyncedQ(state.q);
    setSearch(state.q);
  }
  useEffect(() => {
    if (search === state.q) return;
    const timer = setTimeout(() => setState({ q: search }), 300);
    return () => clearTimeout(timer);
  }, [search, state.q, setState]);

  const filters: ApplicationFilters = { page, pageSize: PAGE_SIZE, searchTerm: state.q };
  if (tab === "needsAction") filters.status = OPEN_FOR_STAFF.join(",");
  if (tab === "intake" || tab === "review" || tab === "decision") filters.status = STAGE_QUEUES[tab];
  if (tab === "overdue") filters.overdue = true;
  if (tab === "drafts") filters.status = "Draft";
  if (tab === "mine") filters.assignedToUserId = user?.userId;
  if (tab === "returned") filters.status = "ReturnedForCorrection";
  if (tab === "decided") filters.status = "Approved,Rejected,Closed";
  if (tab === "all" && state.status) filters.status = state.status;

  const { data, isLoading, error, refetch, isFetching } = useApplications(filters);
  const rows = data?.items ?? [];

  const columns: Column<Schemas["CaseSummaryDto"]>[] = [
    {
      key: "reference",
      header: t("col.reference"),
      cell: (r) => (
        <Link
          href={`/applications/${r.id}`}
          onClick={(e) => e.stopPropagation()}
          className="font-medium whitespace-nowrap text-brand-600 hover:underline dark:text-brand-400"
        >
          {r.caseReference}
        </Link>
      ),
    },
    {
      key: "business",
      header: t("col.business"),
      cell: (r) => (
        <div className="min-w-48">
          <div className="font-medium text-gray-800 dark:text-white/90">{r.legalName}</div>
          <div className="text-theme-xs text-gray-500">{tBiz.has(r.businessType) ? tBiz(r.businessType) : r.businessType}</div>
        </div>
      ),
    },
    {
      key: "type",
      header: t("col.type"),
      hideBelow: "lg",
      cell: (r) => (tType.has(r.caseType) ? tType(r.caseType) : r.caseType),
    },
    { key: "status", header: t("col.status"), cell: (r) => <ApplicationStatusBadge status={r.status} /> },
    {
      key: "assignee",
      header: t("col.assignee"),
      hideBelow: "md",
      cell: (r) =>
        r.assignedToUserId ? (
          <UserName id={r.assignedToUserId} />
        ) : (
          <span className="text-gray-400">{t("unassigned")}</span>
        ),
    },
    {
      key: "due",
      header: t("col.due"),
      cell: (r) => (
        <DeadlineBadge dueAtUtc={r.dueAtUtc} state={r.deadlineState} />
      ),
    },
    {
      key: "submitted",
      header: t("col.submitted"),
      hideBelow: "sm",
      cell: (r) =>
        r.submittedAtUtc ? (
          <time dateTime={r.submittedAtUtc}>{formatDate(r.submittedAtUtc)}</time>
        ) : (
          <span className="text-gray-400">{t("notSubmitted")}</span>
        ),
    },
  ];

  return (
    <>
      <PageHeader
        title={t("title")}
        description={t("subtitle")}
        actions={
          <Link
            href="/applications/new"
            className="inline-flex h-11 items-center justify-center rounded-lg bg-brand-500 px-5 text-sm font-medium text-white shadow-theme-xs hover:bg-brand-600"
          >
            {t("newRegistration")}
          </Link>
        }
      />

      <Card bodyClassName="p-0">
        <div className="flex flex-col gap-3 border-b border-gray-100 p-4 lg:flex-row lg:items-center lg:justify-between dark:border-gray-800">
          <Tabs<Tab>
            label={t("title")}
            value={tab}
            onChange={(v) => setState({ tab: v, status: "" })}
            tabs={[
              { value: "needsAction", label: t("tabs.needsAction") },
              { value: "intake", label: t("tabs.intake") },
              { value: "review", label: t("tabs.review") },
              { value: "decision", label: t("tabs.decision") },
              { value: "overdue", label: t("tabs.overdue") },
              { value: "drafts", label: t("tabs.drafts") },
              { value: "mine", label: t("tabs.mine") },
              { value: "returned", label: t("tabs.returned") },
              { value: "decided", label: t("tabs.decided") },
              { value: "all", label: t("tabs.all") },
            ]}
          />
          <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
            {tab === "all" && (
              <SelectField
                label={<span className="sr-only">{t("statusFilter")}</span>}
                className="sm:w-52 [&>label]:mb-0"
                value={state.status}
                onChange={(v) => setState({ status: v })}
                placeholder={t("anyStatus")}
                options={APPLICATION_STATUSES.map((s) => ({ value: s, label: tStatus(s) }))}
              />
            )}
            <div className="sm:w-72">
              <label htmlFor="applications-search" className="sr-only">
                {t("searchPlaceholder")}
              </label>
              <input
                id="applications-search"
                type="search"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder={t("searchPlaceholder")}
                className="h-11 w-full rounded-lg border border-gray-300 bg-transparent px-4 text-sm text-gray-800 shadow-theme-xs placeholder:text-gray-400 focus:border-brand-300 focus:ring-3 focus:ring-brand-500/15 focus:outline-hidden dark:border-gray-700 dark:bg-gray-900 dark:text-white/90"
              />
            </div>
          </div>
        </div>

        <div aria-busy={isFetching} className={isFetching && !isLoading ? "opacity-70 transition-opacity" : undefined}>
          {isLoading ? (
            <div className="p-5">
              <LoadingBlock rows={6} />
            </div>
          ) : error ? (
            <ErrorState error={error} onRetry={() => refetch()} />
          ) : rows.length === 0 ? (
            <EmptyState
              message={
                state.q
                  ? t("empty")
                  : tab === "needsAction"
                    ? t("emptyNeedsAction")
                    : tab === "overdue"
                      ? t("emptyOverdue")
                      : tab === "drafts"
                        ? t("emptyDrafts")
                        : tab === "intake" || tab === "review" || tab === "decision"
                          ? t("emptyStage")
                        : t("empty")
              }
            />
          ) : (
            <DataTable
              caption={t("title")}
              columns={columns}
              rows={rows}
              rowKey={(r) => r.id}
              onRowClick={(r) => router.push(`/applications/${r.id}`)}
            />
          )}
        </div>

        {data && (
          <Pagination
            page={page}
            pageSize={PAGE_SIZE}
            total={num(data.totalCount)}
            onPageChange={(p) => setState({ page: String(p) })}
          />
        )}
      </Card>
    </>
  );
}
