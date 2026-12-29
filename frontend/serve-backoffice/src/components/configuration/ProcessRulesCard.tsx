"use client";

import { Card, ErrorState, LoadingBlock } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import Button from "@/components/ui/button/Button";
import type { Schemas } from "@/lib/api/client";
import { useProcessSettings, useUpdateProcessSettings } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

type Settings = Schemas["ProcessSettingsDto"];

const RULES = ["requireNameCertificateForNameChange", "requireCertificateBeforeActivation"] as const;

/** Switches the process rules SERVE can choose to apply. They take effect for everyone as soon as they are saved. */
export default function ProcessRulesCard() {
  const t = useTranslations("configuration.rules");
  const toast = useToast();
  const { data: saved, isLoading, error, refetch } = useProcessSettings();
  const update = useUpdateProcessSettings();
  // Only what the administrator changed; everything else follows the saved rules
  const [draft, setDraft] = useState<Partial<Settings>>({});
  const changed = !!saved && RULES.some((r) => draft[r] !== undefined && draft[r] !== saved[r]);

  const save = async () => {
    if (!saved) return;
    try {
      await update.mutateAsync({ ...saved, ...draft });
      setDraft({});
      toast.success(t("saved"));
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Card title={t("title")} description={t("lead")} className="max-w-3xl">
      {isLoading ? (
        <LoadingBlock rows={2} />
      ) : error || !saved ? (
        <ErrorState error={error} onRetry={() => refetch()} />
      ) : (
        <div className="space-y-5">
          {RULES.map((rule) => {
            const on = draft[rule] ?? saved[rule];
            return (
              <label key={rule} className="flex items-start gap-3">
                <input
                  type="checkbox"
                  checked={on}
                  disabled={update.isPending}
                  onChange={(e) => setDraft({ ...draft, [rule]: e.target.checked })}
                  aria-describedby={`${rule}-help`}
                  className="mt-0.5 size-4 shrink-0 accent-brand-500"
                />
                <span>
                  <span className="block text-sm font-medium text-gray-800 dark:text-white/90">{t(`${rule}.label`)}</span>
                  <span id={`${rule}-help`} className="mt-0.5 block text-theme-sm text-gray-500 dark:text-gray-400">
                    {t(on ? `${rule}.on` : `${rule}.off`)}
                  </span>
                </span>
              </label>
            );
          })}
          <Button onClick={save} loading={update.isPending} disabled={!changed}>
            {t("save")}
          </Button>
        </div>
      )}
    </Card>
  );
}
