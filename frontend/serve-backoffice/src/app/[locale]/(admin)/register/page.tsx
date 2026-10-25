"use client";

import { DataTable, type Column } from "@/components/common/DataTable";
import {
  Card,
  EmptyState,
  ErrorState,
  LoadingBlock,
  PageHeader,
  Pagination,
  RecordStatusBadge,
} from "@/components/common/Page";
import { SelectField } from "@/components/form/Field";
import { Link, useRouter } from "@/i18n/navigation";
import { num, type Schemas } from "@/lib/api/client";
import { RECORD_STATUSES } from "@/lib/domain";
import { formatDate } from "@/lib/format";
import { useRecords } from "@/lib/queries";
import { useUrlState } from "@/lib/useUrlState";
import { useTranslations } from "next-intl";
import { Suspense, useEffect, useState } from "react";

const PAGE_SIZE = 20;

export default function RegisterPage() {
  return (
    <Suspense>
      <Register />
    </Suspense>
  );
}

function Register() {
  const t = useTranslations("register");
  const tStatus = useTranslations("recordStatus");
  const tBiz = useTranslations("businessType");
  const router = useRouter();
  const [state, setState] = useUrlState({ status: "", q: "", page: "1" });
  const page = Number(state.page) || 1;

  const [search, setSearch] = useState(state.q);
  const [syncedQ, setSyncedQ] = useState(state.q);
  if (syncedQ !== state.q) {
    setSyncedQ(state.q);
    setSearch(state.q);
  }
  useEffect(() => {
    if (search === state.q) return;
    const timer = setTimeout(() => setState({ q: search }), 300);
    return () => clearTimeout(timer);
  }, [search, state.q, setState]);

  const { data, isLoading, error, refetch, isFetching } = useRecords({
    status: state.status || undefined,
    searchTerm: state.q,
    page,
    pageSize: PAGE_SIZE,
  });
  const rows = data?.items ?? [];

  const columns: Column<Schemas["BusinessRecordSummary"]>[] = [
    {
      key: "name",
      header: t("col.name"),
      cell: (r) => (
        <Link
          href={`/register/${r.id}`}
          onClick={(e) => e.stopPropagation()}
          className="font-medium text-gray-800 hover:text-brand-500 dark:text-white/90"
        >
          {r.legalName}
        </Link>
      ),
    },
    {
      key: "number",
      header: t("col.number"),
      cell: (r) =>
        r.businessNumber ? (
          <span className="font-mono text-theme-xs">{r.businessNumber}</span>
        ) : (
          <span className="text-gray-400">{t("noNumber")}</span>
        ),
    },
    {
      key: "type",
      header: t("col.type"),
      hideBelow: "md",
      cell: (r) => (tBiz.has(r.businessType) ? tBiz(r.businessType) : r.businessType),
    },
    { key: "status", header: t("col.status"), cell: (r) => <RecordStatusBadge status={r.status} /> },
    { key: "registered", header: t("col.registered"), hideBelow: "sm", cell: (r) => formatDate(r.createdAtUtc) },
  ];

  return (
    <>
      <PageHeader title={t("title")} description={t("subtitle")} />
      <Card bodyClassName="p-0">
        <div className="flex flex-col gap-3 border-b border-gray-100 p-4 sm:flex-row sm:items-center sm:justify-between dark:border-gray-800">
          <div className="sm:w-80">
            <label htmlFor="register-search" className="sr-only">
              {t("searchPlaceholder")}
            </label>
            <input
              id="register-search"
              type="search"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder={t("searchPlaceholder")}
              className="h-11 w-full rounded-lg border border-gray-300 bg-transparent px-4 text-sm text-gray-800 shadow-theme-xs placeholder:text-gray-400 focus:border-brand-300 focus:ring-3 focus:ring-brand-500/15 focus:outline-hidden dark:border-gray-700 dark:bg-gray-900 dark:text-white/90"
            />
          </div>
          <SelectField
            label={<span className="sr-only">{t("col.status")}</span>}
            className="sm:w-52 [&>label]:mb-0"
            value={state.status}
            onChange={(v) => setState({ status: v })}
            placeholder={t("anyStatus")}
            options={RECORD_STATUSES.map((s) => ({ value: s, label: tStatus(s) }))}
          />
        </div>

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
            <DataTable
              caption={t("title")}
              columns={columns}
              rows={rows}
              rowKey={(r) => r.id}
              onRowClick={(r) => router.push(`/register/${r.id}`)}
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
