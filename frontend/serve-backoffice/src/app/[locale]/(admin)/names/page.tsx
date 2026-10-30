"use client";

import { DataTable, type Column } from "@/components/common/DataTable";
import {
  Card,
  Dialog,
  EmptyState,
  ErrorState,
  LoadingBlock,
  PageHeader,
  Pagination,
  Tabs,
  UserName,
} from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { TextAreaField } from "@/components/form/Field";
import { IssueNameDialog, NameStateBadge } from "@/components/names/NameParts";
import Button from "@/components/ui/button/Button";
import { num } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { NAME_STATES } from "@/lib/domain";
import { formatDate } from "@/lib/format";
import { useDuplicateNames, useNameActions, useNameReservations, type NameReservation } from "@/lib/queries";
import { useUrlState } from "@/lib/useUrlState";
import { useTranslations } from "next-intl";
import { Suspense, useEffect, useState } from "react";

const PAGE_SIZE = 20;

export default function NamesPage() {
  return (
    <Suspense>
      <Names />
    </Suspense>
  );
}

function Names() {
  const t = useTranslations("names");
  const tState = useTranslations("names.state");
  const tCommon = useTranslations("common");
  const { can } = useAuth();
  const [state, setState] = useUrlState({ state: "Pending", q: "", page: "1" });
  const page = Number(state.page) || 1;
  const [search, setSearch] = useState(state.q);
  const [issuing, setIssuing] = useState(false);
  const [deciding, setDeciding] = useState<{ item: NameReservation; approve: boolean } | null>(null);

  useEffect(() => {
    if (search === state.q) return;
    const timer = setTimeout(() => setState({ q: search, page: "1" }), 300);
    return () => clearTimeout(timer);
  }, [search, state.q, setState]);

  const { data, isLoading, error, refetch, isFetching } = useNameReservations({
    state: state.state === "All" ? undefined : state.state,
    searchTerm: state.q,
    page,
    pageSize: PAGE_SIZE,
  });

  if (!can("manageApplications")) {
    return (
      <Card>
        <EmptyState message={tCommon("noPermission")} />
      </Card>
    );
  }

  const rows = data?.items ?? [];
  const columns: Column<NameReservation>[] = [
    { key: "name", header: t("col.name"), cell: (r) => <span className="font-medium text-gray-800 dark:text-white/90">{r.name}</span> },
    {
      key: "certificate",
      header: t("col.certificate"),
      cell: (r) =>
        r.certificateNumber ? <span className="font-mono text-theme-xs">{r.certificateNumber}</span> : <span className="text-gray-400">—</span>,
    },
    {
      key: "requester",
      header: t("col.requester"),
      hideBelow: "md",
      cell: (r) => r.holderName ?? <UserName id={r.requestedByUserId} />,
    },
    { key: "requested", header: t("col.requested"), hideBelow: "sm", cell: (r) => formatDate(r.requestedAtUtc) },
    { key: "expires", header: t("col.expires"), hideBelow: "lg", cell: (r) => (r.expiresAtUtc ? formatDate(r.expiresAtUtc) : "—") },
    { key: "state", header: t("col.state"), cell: (r) => <NameStateBadge state={r.state} /> },
    {
      key: "actions",
      header: <span className="sr-only">{tCommon("actions")}</span>,
      className: "text-end",
      cell: (r) =>
        r.state === "Pending" ? (
          <div className="flex justify-end gap-2">
            <Button size="sm" onClick={() => setDeciding({ item: r, approve: true })}>
              {t("approve")}
            </Button>
            <Button size="sm" variant="outline" onClick={() => setDeciding({ item: r, approve: false })}>
              {t("reject")}
            </Button>
          </div>
        ) : null,
    },
  ];

  return (
    <>
      <PageHeader
        title={t("title")}
        description={t("subtitle")}
        actions={<Button onClick={() => setIssuing(true)}>{t("issue.open")}</Button>}
      />
      <Card bodyClassName="p-0">
        <div className="flex flex-col gap-3 border-b border-gray-100 p-4 lg:flex-row lg:items-center lg:justify-between dark:border-gray-800">
          <Tabs
            label={t("title")}
            value={state.state}
            onChange={(v) => setState({ state: v, page: "1" })}
            tabs={[...NAME_STATES, "All"].map((s) => ({ value: s, label: s === "All" ? tCommon("all") : tState(s) }))}
          />
          <div className="lg:w-72">
            <label htmlFor="names-search" className="sr-only">
              {t("searchPlaceholder")}
            </label>
            <input
              id="names-search"
              type="search"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder={t("searchPlaceholder")}
              className="h-11 w-full rounded-lg border border-gray-300 bg-transparent px-4 text-sm text-gray-800 shadow-theme-xs placeholder:text-gray-400 focus:border-brand-300 focus:ring-3 focus:ring-brand-500/15 focus:outline-hidden dark:border-gray-700 dark:bg-gray-900 dark:text-white/90"
            />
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
            <EmptyState message={t("empty")} />
          ) : (
            <DataTable caption={t("title")} columns={columns} rows={rows} rowKey={(r) => r.id} />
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

      {issuing && <IssueNameDialog open onClose={() => setIssuing(false)} />}
      {deciding && <DecideDialog item={deciding.item} approve={deciding.approve} onClose={() => setDeciding(null)} />}
    </>
  );
}

function DecideDialog({ item, approve, onClose }: { item: NameReservation; approve: boolean; onClose: () => void }) {
  const t = useTranslations("names");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const actions = useNameActions();
  const [reason, setReason] = useState("");
  const pending = actions.approve.isPending || actions.reject.isPending;

  const run = async () => {
    try {
      if (approve) {
        const done = await actions.approve.mutateAsync(item.id);
        toast.success(t("approved", { number: done.certificateNumber ?? "" }));
      } else {
        await actions.reject.mutateAsync({ id: item.id, reason: reason.trim() });
        toast.success(t("rejected"));
      }
      onClose();
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={approve ? t("approveTitle", { name: item.name }) : t("rejectTitle", { name: item.name })}
      description={approve ? t("approveHelp") : t("rejectHelp")}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button
            variant={approve ? "primary" : "danger"}
            onClick={run}
            loading={pending}
            disabled={!approve && !reason.trim()}
          >
            {approve ? t("approve") : t("reject")}
          </Button>
        </>
      }
    >
      <SimilarBusinesses name={item.name} />
      {!approve && (
        <TextAreaField label={t("reason")} maxLength={1000} value={reason} onChange={setReason} />
      )}
    </Dialog>
  );
}

/** Registered businesses whose names could be confused with the requested one (FR-011). */
function SimilarBusinesses({ name }: { name: string }) {
  const t = useTranslations("names");
  const { data } = useDuplicateNames(name);
  if (!data) return null;
  return data.length === 0 ? (
    <p className="text-sm text-success-600 dark:text-success-500">{t("noSimilar")}</p>
  ) : (
    <div className="rounded-xl border border-warning-300 bg-warning-50 p-4 dark:border-warning-500/30 dark:bg-warning-500/10">
      <p className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("similar")}</p>
      <ul className="mt-2 space-y-1 text-theme-sm text-gray-700 dark:text-gray-300">
        {data.slice(0, 5).map((d) => (
          <li key={d.id}>
            {d.legalName}
            {d.businessNumber && <span className="ms-2 font-mono text-theme-xs text-gray-500">{d.businessNumber}</span>}
          </li>
        ))}
      </ul>
    </div>
  );
}
