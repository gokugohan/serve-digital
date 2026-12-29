"use client";

import { Card, ErrorState, LoadingBlock, PageHeader, Skeleton, UserName } from "@/components/common/Page";
import { Link, useRouter } from "@/i18n/navigation";
import { num, type Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { APPLICATION_STATUSES, OPEN_FOR_STAFF, RECORD_STATUSES } from "@/lib/domain";
import { formatRelative } from "@/lib/format";
import { useDashboard } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import { useEffect } from "react";

export default function OverviewPage() {
  const { can } = useAuth();
  const router = useRouter();
  const allowed = can("viewReports");

  // Officers have no access to reporting; their home is the work queue
  useEffect(() => {
    if (!allowed) router.replace("/applications");
  }, [allowed, router]);

  if (!allowed) return null;
  return <Overview />;
}

function Overview() {
  const t = useTranslations("overview");
  const tStatus = useTranslations("applicationStatus");
  const tRecord = useTranslations("recordStatus");
  const { data, isLoading, error, refetch } = useDashboard();

  const cases = data?.casesByStatus ?? {};
  const records = data?.businessRecordsByStatus ?? {};
  const count = (map: Record<string, number | string>, ...keys: string[]) =>
    keys.reduce((sum, k) => sum + num(map[k]), 0);

  const kpis = [
    { label: t("kpiOpen"), hint: t("kpiOpenHint"), value: count(cases, ...OPEN_FOR_STAFF), href: "/applications" },
    {
      label: t("kpiDecision"),
      hint: t("kpiDecisionHint"),
      value: count(cases, "AwaitingDecision"),
      href: "/applications?tab=all&status=AwaitingDecision",
    },
    {
      label: t("kpiCorrection"),
      hint: t("kpiCorrectionHint"),
      value: count(cases, "ReturnedForCorrection"),
      href: "/applications?tab=returned",
    },
    {
      label: t("kpiActive"),
      hint: t("kpiActiveHint"),
      value: count(records, "Active"),
      href: "/register?status=Active",
    },
  ];

  return (
    <>
      <PageHeader
        title={t("title")}
        description={t("subtitle")}
        actions={
          data && (
            <span className="text-theme-xs text-gray-500 dark:text-gray-400">
              {t("updated", { time: formatRelative(data.generatedAtUtc) })}
            </span>
          )
        }
      />

      {error ? (
        <Card>
          <ErrorState error={error} onRetry={() => refetch()} />
        </Card>
      ) : (
        <div className="space-y-6">
          {/* Headline numbers */}
          <div className="grid grid-cols-1 gap-px border border-gray-200 bg-gray-200 sm:grid-cols-2 xl:grid-cols-4 dark:border-gray-800 dark:bg-gray-800">
            {kpis.map((k) => (
              <Link
                key={k.label}
                href={k.href}
                className="bg-white p-5 transition-colors hover:bg-gray-50 focus-visible:z-1 focus-visible:ring-3 focus-visible:ring-brand-500/30 focus-visible:outline-hidden dark:bg-gray-900 dark:hover:bg-gray-dark"
              >
                <p className="label-mono text-gray-500 dark:text-gray-400">{k.label}</p>
                {isLoading ? (
                  <Skeleton className="mt-3 h-9 w-16" />
                ) : (
                  <p className="mt-3 font-mono text-title-md font-medium tracking-tight text-gray-800 tabular-nums dark:text-white/90">
                    {k.value}
                  </p>
                )}
                <p className="mt-1 text-theme-xs text-gray-400">{k.hint}</p>
              </Link>
            ))}
          </div>

          <ProcessingTime processing={data?.processing} loading={isLoading} />

          <div className="grid grid-cols-1 gap-6 xl:grid-cols-3">
            {/* Applications by status — single-series bar list, every bar labelled with its value */}
            <Card
              title={t("byStage")}
              description={t("byStageHint")}
              className="xl:col-span-2"
              actions={
                data && (
                  <span className="text-theme-sm text-gray-500 dark:text-gray-400">
                    {t("total", { count: num(data.totalCases) })}
                  </span>
                )
              }
            >
              {isLoading ? (
                <LoadingBlock rows={6} />
              ) : (
                <BarList
                  rows={APPLICATION_STATUSES.map((s) => ({
                    key: s,
                    label: tStatus(s),
                    value: count(cases, s),
                    href: `/applications?tab=all&status=${s}`,
                  }))}
                />
              )}
            </Card>

            <Card
              title={t("register")}
              description={t("registerHint")}
              actions={
                data && (
                  <span className="text-theme-sm text-gray-500 dark:text-gray-400">
                    {t("total", { count: num(data.totalBusinessRecords) })}
                  </span>
                )
              }
            >
              {isLoading ? (
                <LoadingBlock rows={4} />
              ) : (
                <BarList
                  rows={RECORD_STATUSES.filter((s) => count(records, s) > 0 || s === "Active").map((s) => ({
                    key: s,
                    label: tRecord(s),
                    value: count(records, s),
                    href: `/register?status=${s}`,
                  }))}
                />
              )}
            </Card>
          </div>

          <Card title={t("recent")}>
            {isLoading ? <LoadingBlock rows={5} /> : <ActivityFeed events={data?.recentActivity ?? []} />}
          </Card>
        </div>
      )}
    </>
  );
}

function BarList({ rows }: { rows: { key: string; label: string; value: number; href: string }[] }) {
  const max = Math.max(1, ...rows.map((r) => r.value));
  return (
    <ul className="space-y-1">
      {rows.map((r) => (
        <li key={r.key}>
          <Link
            href={r.href}
            className="group grid grid-cols-[minmax(8rem,11rem)_1fr_2.5rem] items-center gap-3 rounded-lg px-2 py-1.5 hover:bg-gray-50 focus-visible:ring-3 focus-visible:ring-brand-500/20 focus-visible:outline-hidden dark:hover:bg-white/3"
          >
            <span className="truncate text-theme-sm text-gray-700 dark:text-gray-300">{r.label}</span>
            <span className="h-2 bg-gray-100 dark:bg-white/5" aria-hidden="true">
              <span
                className="block h-2 bg-brand-500 transition-[width] group-hover:bg-brand-600"
                style={{ width: r.value ? `max(4px, ${(r.value / max) * 100}%)` : 0 }}
              />
            </span>
            <span className="text-end text-theme-sm font-medium text-gray-800 tabular-nums dark:text-white/90">
              {r.value}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  );
}

type AuditEvent = {
  id: string;
  actionType: string;
  targetEntityType: string;
  targetEntityId: string;
  actorUserId: string | null;
  occurredAtUtc: string;
};

function ActivityFeed({ events }: { events: AuditEvent[] }) {
  const t = useTranslations("activity");
  const tOverview = useTranslations("overview");
  if (events.length === 0) {
    return <p className="text-sm text-gray-500 dark:text-gray-400">{tOverview("noActivity")}</p>;
  }
  const hrefFor = (e: AuditEvent) =>
    e.targetEntityType === "RegistrationCase"
      ? `/applications/${e.targetEntityId}`
      : e.targetEntityType === "BusinessRecord"
        ? `/register/${e.targetEntityId}`
        : null;

  return (
    <ol className="divide-y divide-gray-100 dark:divide-gray-800">
      {events.map((e) => {
        const href = hrefFor(e);
        const label = t.has(e.actionType) ? t(e.actionType) : t("fallback", { action: e.actionType });
        return (
          <li key={e.id} className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 py-3">
            <span className="text-theme-sm text-gray-700 dark:text-gray-300">
              {href ? (
                <Link href={href} className="font-medium text-gray-800 hover:text-brand-500 dark:text-white/90">
                  {label}
                </Link>
              ) : (
                <span className="font-medium text-gray-800 dark:text-white/90">{label}</span>
              )}{" "}
              <span className="text-gray-500 dark:text-gray-400">
                · <UserName id={e.actorUserId} />
              </span>
            </span>
            <time dateTime={e.occurredAtUtc} className="text-theme-xs text-gray-400">
              {formatRelative(e.occurredAtUtc)}
            </time>
          </li>
        );
      })}
    </ol>
  );
}

/** Standing against the legal processing limit of 5 working days (DL 16/2017, art. 25). */
function ProcessingTime({ processing, loading }: { processing?: Schemas["ProcessingSummaryDto"]; loading: boolean }) {
  const t = useTranslations("overview.processing");
  const overdue = num(processing?.overdue);
  const decided = num(processing?.decidedLast30Days);
  const onTime = num(processing?.decidedOnTimeLast30Days);
  const rate = decided > 0 ? Math.round((onTime / decided) * 100) : null;

  return (
    <Card title={t("title")} description={t("help")}>
      <dl className="grid grid-cols-1 gap-6 sm:grid-cols-3">
        <div>
          <dt className="label-mono text-gray-500 dark:text-gray-400">{t("overdue")}</dt>
          <dd className="mt-1">
            {loading ? (
              <Skeleton className="h-9 w-16" />
            ) : (
              <Link
                href="/applications?tab=overdue"
                className={cn(
                  "font-mono text-title-sm font-medium tracking-tight tabular-nums hover:underline",
                  overdue > 0 ? "text-error-600 dark:text-error-400" : "text-gray-800 dark:text-white/90",
                )}
              >
                {overdue}
              </Link>
            )}
          </dd>
          <p className="mt-1 text-theme-xs text-gray-400">{t("overdueHint")}</p>
        </div>
        <div>
          <dt className="label-mono text-gray-500 dark:text-gray-400">{t("dueSoon")}</dt>
          <dd className="mt-2 font-mono text-title-sm font-medium tracking-tight text-gray-800 tabular-nums dark:text-white/90">
            {loading ? <Skeleton className="h-9 w-16" /> : num(processing?.dueWithinOneDay)}
          </dd>
          <p className="mt-1 text-theme-xs text-gray-400">{t("dueSoonHint")}</p>
        </div>
        <div>
          <dt className="label-mono text-gray-500 dark:text-gray-400">{t("onTime")}</dt>
          <dd className="mt-2 font-mono text-title-sm font-medium tracking-tight text-gray-800 tabular-nums dark:text-white/90">
            {loading ? <Skeleton className="h-9 w-16" /> : rate === null ? "—" : `${rate}%`}
          </dd>
          <p className="mt-1 text-theme-xs text-gray-400">{t("onTimeHint", { onTime, decided })}</p>
        </div>
      </dl>
    </Card>
  );
}
