"use client";

import { DeadlineBadge } from "@/components/applications/DeadlineBadge";
import { DataTable, type Column } from "@/components/common/DataTable";
import {
  ApplicationStatusBadge,
  Card,
  EmptyState,
  ErrorState,
  LoadingBlock,
  PageHeader,
  Pagination,
  UserName,
} from "@/components/common/Page";
import { SelectField, TextField } from "@/components/form/Field";
import { Link } from "@/i18n/navigation";
import { num, type Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { APPLICATION_STATUSES, APPLICATION_TYPES } from "@/lib/domain";
import { formatDate } from "@/lib/format";
import { caseReportExportUrl, useCaseReport } from "@/lib/queries";
import { useUrlState } from "@/lib/useUrlState";
import { useTranslations } from "next-intl";
import { Suspense } from "react";

const PAGE_SIZE = 25;

export default function ReportsPage() {
  const { can } = useAuth();
  const tCommon = useTranslations("common");
  if (!can("viewReports")) {
    return (
      <Card>
        <EmptyState message={tCommon("noPermission")} />
      </Card>
    );
  }
  return (
    <Suspense>
      <Reports />
    </Suspense>
  );
}

// Date inputs give local calendar days; the API filters on UTC instants
const toUtcStart = (d: string) => (d ? new Date(`${d}T00:00:00`).toISOString() : undefined);
const toUtcEnd = (d: string) => (d ? new Date(`${d}T23:59:59.999`).toISOString() : undefined);

function Reports() {
  const t = useTranslations("reports");
  const tApps = useTranslations("applications");
  const tStatus = useTranslations("applicationStatus");
  const tType = useTranslations("applicationType");
  const [state, setState] = useUrlState({ from: "", to: "", status: "", type: "", page: "1" });
  const page = Number(state.page) || 1;

  const filters = {
    fromDateUtc: toUtcStart(state.from),
    toDateUtc: toUtcEnd(state.to),
    status: state.status || undefined,
    caseType: state.type || undefined,
  };
  const { data, isLoading, error, refetch, isFetching } = useCaseReport({ ...filters, page, pageSize: PAGE_SIZE });
  const rows = data?.items ?? [];
  const total = num(data?.totalCount);

  const columns: Column<Schemas["CaseReportItemDto"]>[] = [
    {
      key: "reference",
      header: tApps("col.reference"),
      cell: (r) => (
        <Link href={`/applications/${r.id}`} className="font-medium text-brand-600 hover:underline dark:text-brand-400">
          {r.caseReference}
        </Link>
      ),
    },
    { key: "business", header: tApps("col.business"), cell: (r) => r.legalName },
    { key: "type", header: tApps("col.type"), hideBelow: "md", cell: (r) => (tType.has(r.caseType) ? tType(r.caseType) : r.caseType) },
    { key: "status", header: tApps("col.status"), cell: (r) => <ApplicationStatusBadge status={r.status} /> },
    {
      key: "assignee",
      header: tApps("col.assignee"),
      hideBelow: "lg",
      cell: (r) => (r.assignedToUserId ? <UserName id={r.assignedToUserId} /> : "—"),
    },
    { key: "submitted", header: tApps("col.submitted"), hideBelow: "sm", cell: (r) => formatDate(r.submittedAtUtc) },
    {
      key: "deadline",
      header: tApps("col.deadline"),
      cell: (r) => <DeadlineBadge state={r.deadlineState} dueAtUtc={r.dueAtUtc} />,
    },
  ];

  return (
    <>
      <PageHeader
        title={t("title")}
        description={t("subtitle")}
        actions={
          <a
            href={caseReportExportUrl(filters)}
            className="inline-flex h-11 items-center justify-center rounded-lg bg-brand-500 px-5 text-sm font-medium text-white shadow-theme-xs hover:bg-brand-600"
          >
            {t("export")}
          </a>
        }
      />

      <Card bodyClassName="p-0">
        <div className="grid gap-4 border-b border-gray-100 p-4 sm:grid-cols-2 lg:grid-cols-4 dark:border-gray-800">
          <TextField label={t("from")} type="date" value={state.from} onChange={(v) => setState({ from: v })} />
          <TextField label={t("to")} type="date" value={state.to} onChange={(v) => setState({ to: v })} />
          <SelectField
            label={t("status")}
            value={state.status}
            onChange={(v) => setState({ status: v })}
            placeholder={t("anyStatus")}
            options={APPLICATION_STATUSES.map((s) => ({ value: s, label: tStatus(s) }))}
          />
          <SelectField
            label={t("type")}
            value={state.type}
            onChange={(v) => setState({ type: v })}
            placeholder={t("anyType")}
            options={APPLICATION_TYPES.map((s) => ({ value: s, label: tType(s) }))}
          />
        </div>

        <p className="px-5 pt-4 text-theme-sm text-gray-500 dark:text-gray-400" aria-live="polite">
          {data && t("resultCount", { count: total })}
        </p>

        <div aria-busy={isFetching} className={isFetching && !isLoading ? "opacity-70 transition-opacity" : undefined}>
          {isLoading ? (
            <div className="p-5">
              <LoadingBlock rows={6} />
            </div>
          ) : error ? (
            <ErrorState error={error} onRetry={() => refetch()} />
          ) : rows.length === 0 ? (
            <EmptyState message={t("empty")} />
          ) : (
            <DataTable caption={t("title")} columns={columns} rows={rows} rowKey={(r) => r.id} />
          )}
        </div>

        {data && <Pagination page={page} pageSize={PAGE_SIZE} total={total} onPageChange={(p) => setState({ page: String(p) })} />}
      </Card>
    </>
  );
}
