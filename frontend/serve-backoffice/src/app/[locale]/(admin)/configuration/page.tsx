"use client";

import { Card, Dialog, EmptyState, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { SelectField } from "@/components/form/Field";
import ProcessRulesCard from "@/components/configuration/ProcessRulesCard";
import Button from "@/components/ui/button/Button";
import { num } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { useLegacyLists, useLoadLegacyList } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

export default function ConfigurationPage() {
  const t = useTranslations("configuration");
  const tCommon = useTranslations("common");
  const tType = useTranslations("businessType");
  const { can } = useAuth();
  const toast = useToast();
  const allowed = can("manageConfiguration");
  const { data, isLoading, error, refetch } = useLegacyLists(allowed);
  const load = useLoadLegacyList();
  const [key, setKey] = useState("");
  const [confirming, setConfirming] = useState(false);

  if (!allowed) {
    return (
      <Card>
        <EmptyState message={tCommon("noPermission")} />
      </Card>
    );
  }

  const lists = data?.lists ?? [];
  const chosen = lists.find((l) => l.key === key);
  const typeLabel = (type: string) => (tType.has(type) ? tType(type) : type);

  const run = async () => {
    if (!chosen) return;
    try {
      const result = await load.mutateAsync(chosen.key);
      toast.success(
        t("load.done", {
          inserted: num(result.inserted),
          skipped: num(result.skipped),
          seconds: (num(result.elapsedMs) / 1000).toFixed(1),
        }),
      );
    } catch (e) {
      toast.error(e);
    } finally {
      setConfirming(false);
    }
  };

  return (
    <>
      <PageHeader title={t("title")} description={t("subtitle")} />
      <div className="mb-6">
        <ProcessRulesCard />
      </div>
      <Card title={t("load.title")} description={t("load.lead")} className="max-w-3xl">
        {isLoading ? (
          <LoadingBlock rows={3} />
        ) : error ? (
          <ErrorState error={error} onRetry={() => refetch()} />
        ) : !data?.configured ? (
          <EmptyState message={t("load.notConfigured")} />
        ) : lists.length === 0 ? (
          <EmptyState message={t("load.noLists")} />
        ) : (
          <div className="space-y-6">
            <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
              <SelectField
                label={t("load.type")}
                className="sm:flex-1"
                value={key}
                onChange={setKey}
                placeholder={t("load.choose")}
                options={lists.map((l) => ({ value: l.key, label: `${l.label} · ${num(l.rows).toLocaleString("en")}` }))}
              />
              <Button onClick={() => setConfirming(true)} disabled={!chosen} loading={load.isPending}>
                {t("load.button")}
              </Button>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-start text-sm">
                <caption className="sr-only">{t("load.status")}</caption>
                <thead>
                  <tr className="border-b border-gray-100 text-theme-xs text-gray-500 uppercase dark:border-gray-800">
                    <th scope="col" className="py-2 pe-4 text-start font-medium">
                      {t("load.col.list")}
                    </th>
                    <th scope="col" className="hidden py-2 pe-4 text-start font-medium sm:table-cell">
                      {t("load.col.type")}
                    </th>
                    <th scope="col" className="py-2 pe-4 text-end font-medium">
                      {t("load.col.rows")}
                    </th>
                    <th scope="col" className="py-2 text-end font-medium">
                      {t("load.col.loaded")}
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {lists.map((l) => (
                    <tr key={l.key} className="border-b border-gray-100 last:border-0 dark:border-gray-800">
                      <th scope="row" className="py-2.5 pe-4 text-start font-medium text-gray-800 dark:text-white/90">
                        {l.label}
                      </th>
                      <td className="hidden py-2.5 pe-4 text-gray-600 sm:table-cell dark:text-gray-300">
                        {typeLabel(l.businessType)}
                      </td>
                      <td className="py-2.5 pe-4 text-end tabular-nums">{num(l.rows).toLocaleString("en")}</td>
                      <td className="py-2.5 text-end tabular-nums">{num(l.loaded).toLocaleString("en")}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <p className="text-theme-xs text-gray-500 dark:text-gray-400">{t("load.note")}</p>
          </div>
        )}
      </Card>

      <Dialog
        open={confirming && !!chosen}
        onClose={() => setConfirming(false)}
        title={t("load.confirmTitle", { label: chosen?.label ?? "" })}
        description={t("load.confirmBody", { count: num(chosen?.rows).toLocaleString("en") })}
        footer={
          <>
            <Button variant="outline" onClick={() => setConfirming(false)}>
              {tCommon("cancel")}
            </Button>
            <Button onClick={run} loading={load.isPending}>
              {t("load.confirm")}
            </Button>
          </>
        }
      />
    </>
  );
}
