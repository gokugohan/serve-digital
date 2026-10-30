"use client";

import { Card, DetailList, LoadingBlock, RecordStatusBadge } from "@/components/common/Page";
import { TextField } from "@/components/form/Field";
import PortalShell from "@/components/layout/PortalShell";
import Button from "@/components/ui/button/Button";
import { ApiError } from "@/lib/api/client";
import { formatDate, formatDateTime } from "@/lib/format";
import { useVerifyBusiness } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useSearchParams } from "next/navigation";
import { Suspense, useState } from "react";

export default function VerifyPage() {
  return (
    <PortalShell>
      <Suspense>
        <Verify />
      </Suspense>
    </PortalShell>
  );
}

/** Anyone (a bank, a landlord, a supplier) can confirm a business is registered and in good standing. */
function Verify() {
  const t = useTranslations("verify");
  const tBiz = useTranslations("businessType");
  const initial = useSearchParams().get("nue") ?? "";
  const [input, setInput] = useState(initial);
  const [number, setNumber] = useState(initial);
  const { data, isFetching, error, dataUpdatedAt } = useVerifyBusiness(number);
  const notFound = error instanceof ApiError && error.status === 404;

  return (
    <div className="mx-auto max-w-2xl">
      <h1 className="text-title-sm font-bold text-gray-800 dark:text-white/90">{t("title")}</h1>
      <p className="mt-2 text-sm text-gray-500 dark:text-gray-400">{t("lead")}</p>

      <form
        className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-end"
        onSubmit={(e) => {
          e.preventDefault();
          setNumber(input);
        }}
      >
        <TextField className="flex-1" label={t("number")} placeholder="TL-00000001" maxLength={50} value={input} onChange={setInput} />
        <Button type="submit" disabled={!input.trim()}>
          {t("check")}
        </Button>
      </form>

      <div className="mt-6" role="status" aria-live="polite">
        {isFetching ? (
          <LoadingBlock rows={3} />
        ) : notFound ? (
          <Card>
            <p className="text-sm font-medium text-error-600 dark:text-error-400">{t("notFound", { number: number.trim().toUpperCase() })}</p>
            <p className="mt-1 text-sm text-gray-500 dark:text-gray-400">{t("notFoundHelp")}</p>
          </Card>
        ) : error ? (
          <Card>
            <p className="text-sm text-gray-600 dark:text-gray-300">{t("error")}</p>
          </Card>
        ) : data ? (
          <Card
            title={
              <span className="flex flex-wrap items-center gap-3">
                {data.legalName}
                <RecordStatusBadge status={data.status} />
              </span>
            }
          >
            <DetailList
              columns={2}
              items={[
                { label: t("number"), value: <span className="font-mono">{data.businessNumber}</span> },
                { label: t("type"), value: tBiz.has(data.businessType) ? tBiz(data.businessType) : data.businessType },
                { label: t("registered"), value: formatDate(data.registeredAtUtc) },
                { label: t("activeSince"), value: formatDate(data.activeSinceUtc) },
                { label: t("expires"), value: data.expiresAtUtc ? formatDate(data.expiresAtUtc) : t("noExpiry") },
              ]}
            />
            {data.activities.length > 0 && (
              <div className="mt-5">
                <h2 className="text-theme-xs font-medium text-gray-500 uppercase dark:text-gray-400">{t("activities")}</h2>
                <ul className="mt-2 space-y-1 text-sm text-gray-800 dark:text-white/90">
                  {data.activities.map((a) => (
                    <li key={a.code}>
                      <span className="font-mono text-theme-xs text-gray-500">{a.code}</span> {a.description}
                    </li>
                  ))}
                </ul>
              </div>
            )}
            <p className="mt-5 text-theme-xs text-gray-400">{t("asOf", { date: formatDateTime(new Date(dataUpdatedAt).toISOString()) })}</p>
          </Card>
        ) : null}
      </div>
    </div>
  );
}
