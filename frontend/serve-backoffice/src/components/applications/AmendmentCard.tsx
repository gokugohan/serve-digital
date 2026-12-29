"use client";

import { Card, ErrorState, LoadingBlock } from "@/components/common/Page";
import Alert from "@/components/ui/alert/Alert";
import type { Schemas } from "@/lib/api/client";
import { CAPITAL_RULES } from "@/lib/domain";
import { formatAmount } from "@/lib/format";
import { useRecord } from "@/lib/queries";
import { useTranslations } from "next-intl";

type Address = Schemas["AddressDto"];

const addressText = (a: Address | null | undefined) =>
  a ? [a.streetAddress, a.suco, a.administrativePost, a.municipality].filter(Boolean).join(", ") : "—";

/**
 * What an amendment changes, next to what the register shows now. Once approved the register already
 * holds the new values, so only those are shown.
 */
export default function AmendmentCard({ application: app }: { application: Schemas["CaseDetailDto"] }) {
  const t = useTranslations("application.details");
  const tBiz = useTranslations("businessType");
  const { data: record, isLoading, error, refetch } = useRecord(app.businessRecordId ?? "");
  const d = app.application;
  const approved = app.status === "Approved" || app.status === "Closed";
  const type = (v: string) => (tBiz.has(v) ? tBiz(v) : v);

  if (isLoading || error || !record) {
    return (
      <Card title={t("requestedChanges")}>
        {isLoading ? <LoadingBlock rows={3} /> : <ErrorState error={error} onRetry={() => refetch()} />}
      </Card>
    );
  }

  const endsCapital = !CAPITAL_RULES[app.businessType] && record.shareCapital != null;
  const rows = [
    { label: t("legalName"), from: record.legalName, to: app.legalName, show: approved || record.legalName !== app.legalName },
    {
      label: t("legalForm"),
      from: type(record.businessType),
      to: type(app.businessType),
      show: approved || record.businessType !== app.businessType,
    },
    { label: t("address"), from: addressText(record.registeredAddress), to: addressText(d.address), show: !!d.address },
    {
      label: t("newShareCapital"),
      from: formatAmount(record.shareCapital),
      to: endsCapital ? t("capitalEnds") : formatAmount(d.shareCapital),
      show: d.shareCapital != null || (!approved && endsCapital),
    },
  ].filter((r) => r.show);
  // The portal cannot ask for the capital yet, so an owner's change to a company may arrive without it
  const capitalMissing =
    !approved && app.businessType !== record.businessType && !!CAPITAL_RULES[app.businessType] && d.shareCapital == null;

  return (
    <Card title={t("requestedChanges")}>
      <div className="space-y-5">
        {capitalMissing && <Alert variant="warning" title={t("capitalMissingTitle")} message={t("capitalMissing")} />}
        <dl className="space-y-4">
          {rows.map((r) => (
            <div key={r.label}>
              <dt className="text-theme-xs font-medium text-gray-500 uppercase dark:text-gray-400">{r.label}</dt>
              <dd className="mt-1 text-sm break-words text-gray-800 dark:text-white/90">
                {!approved && (
                  <span className="block text-gray-500 dark:text-gray-400">{t("currently", { value: r.from })}</span>
                )}
                <span className="font-medium">{r.to}</span>
              </dd>
            </div>
          ))}
        </dl>
        {d.contributions.length > 0 && (
          <section>
            <h3 className="mb-1.5 text-theme-xs font-medium text-gray-500 uppercase dark:text-gray-400">{t("newHolders")}</h3>
            <ul className="space-y-1 text-sm text-gray-800 dark:text-white/90">
              {d.contributions.map((c) => (
                <li key={c.representativeId}>
                  {c.fullName} · {formatAmount(c.amount)}
                </li>
              ))}
            </ul>
          </section>
        )}
      </div>
    </Card>
  );
}
