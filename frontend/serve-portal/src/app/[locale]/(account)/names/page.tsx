"use client";

import { Card, EmptyState, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { NameCheck } from "@/components/portal/NameCheck";
import Badge from "@/components/ui/badge/Badge";
import Button from "@/components/ui/button/Button";
import { Link } from "@/i18n/navigation";
import { formatDate } from "@/lib/format";
import { useMyNames, useRequestName, type NameReservation } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

const STATE_COLOR: Record<string, "warning" | "success" | "info" | "light" | "dark" | "error"> = {
  Pending: "warning",
  Valid: "success",
  InUse: "info",
  Used: "light",
  Expired: "dark",
  Rejected: "error",
};

export default function NamesPage() {
  const t = useTranslations("names");
  const toast = useToast();
  const request = useRequestName();
  const { data, isLoading, error, refetch } = useMyNames();
  const [name, setName] = useState("");

  const reserve = async (proposed: string) => {
    try {
      await request.mutateAsync(proposed);
      toast.success(t("requested"));
      setName("");
    } catch (e) {
      toast.error(e);
    }
  };

  const items = data?.items ?? [];

  return (
    <>
      <PageHeader title={t("title")} description={t("lead")} />
      <div className="space-y-6">
        <Card title={t("requestTitle")} description={t("requestHelp")} className="max-w-2xl">
          <NameCheck
            value={name}
            onChange={setName}
            action={(proposed) => (
              <Button size="sm" onClick={() => reserve(proposed)} loading={request.isPending}>
                {t("reserve")}
              </Button>
            )}
          />
        </Card>

        <Card title={t("mine")} bodyClassName="p-0">
          {isLoading ? (
            <div className="p-5">
              <LoadingBlock rows={3} />
            </div>
          ) : error ? (
            <ErrorState error={error} onRetry={() => refetch()} />
          ) : items.length === 0 ? (
            <EmptyState message={t("empty")} />
          ) : (
            <ul className="divide-y divide-gray-100 dark:divide-gray-800">
              {items.map((r) => (
                <NameRow key={r.id} reservation={r} />
              ))}
            </ul>
          )}
        </Card>
      </div>
    </>
  );
}

function NameRow({ reservation: r }: { reservation: NameReservation }) {
  const t = useTranslations("names");
  const tState = useTranslations("names.state");

  return (
    <li className="flex flex-wrap items-center justify-between gap-3 px-5 py-4">
      <div className="min-w-0">
        <p className="flex flex-wrap items-center gap-2 text-sm font-medium text-gray-800 dark:text-white/90">
          {r.name}
          <Badge size="sm" color={STATE_COLOR[r.state] ?? "light"}>
            {tState.has(r.state) ? tState(r.state) : r.state}
          </Badge>
        </p>
        <p className="mt-0.5 text-theme-xs text-gray-500 dark:text-gray-400">
          {r.state === "Rejected" && r.rejectionReason
            ? t("rejectedBecause", { reason: r.rejectionReason })
            : r.certificateNumber && r.expiresAtUtc
              ? t("certificate", { number: r.certificateNumber, date: formatDate(r.expiresAtUtc) })
              : t("requestedOn", { date: formatDate(r.requestedAtUtc) })}
        </p>
      </div>
      {r.state === "Valid" && (
        <Link
          href={`/applications/new?name=${encodeURIComponent(r.name)}`}
          className="inline-flex h-9 items-center rounded-lg bg-brand-500 px-3.5 text-theme-sm font-medium text-white hover:bg-brand-600"
        >
          {t("startApplication")}
        </Link>
      )}
    </li>
  );
}
