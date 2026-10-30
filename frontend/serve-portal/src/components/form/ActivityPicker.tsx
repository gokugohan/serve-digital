"use client";

import { ClassificationTree, classesOf } from "@/components/classification/ClassificationTree";
import { FieldShell } from "@/components/form/Field";
import { useClassification } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import { useId, useState } from "react";

/**
 * Chooses one class of the official classification (Decree-Law 83/2022). The field shows the choice
 * and where it sits (section, division, group); it opens the classification inline, as the decree lists
 * it, so it also works inside dialogs.
 */
export function ActivityPicker({
  label,
  placeholder,
  value,
  onChange,
  error,
}: {
  label: string;
  placeholder: string;
  value: string;
  onChange: (id: string) => void;
  error?: string | null;
}) {
  const t = useTranslations("activityPicker");
  const panelId = useId();
  const { data: sections, isLoading } = useClassification();
  const [browsing, setBrowsing] = useState(false);
  const chosen = classesOf(sections ?? []).find((c) => c.id === value);

  return (
    <div>
      <FieldShell label={label} error={error}>
        {({ id, describedBy, invalid }) => (
          <button
            id={id}
            type="button"
            onClick={() => setBrowsing(!browsing)}
            disabled={isLoading}
            aria-expanded={browsing}
            aria-controls={panelId}
            aria-describedby={describedBy}
            className={cn(
              "flex w-full items-center gap-3 rounded-lg border px-4 py-2.5 text-start shadow-theme-xs focus:ring-3 focus:outline-hidden disabled:opacity-60 dark:bg-gray-900",
              invalid
                ? "border-error-500 focus:ring-error-500/15"
                : "border-gray-300 focus:border-brand-300 focus:ring-brand-500/15 dark:border-gray-700",
            )}
          >
            <span className="min-w-0 flex-1">
              {chosen ? (
                <>
                  <span className="block text-sm text-gray-800 dark:text-white/90">
                    <span className="me-2 font-mono text-gray-500">{chosen.code}</span>
                    {chosen.name}
                  </span>
                  <span className="mt-0.5 block text-theme-xs text-gray-500 dark:text-gray-400">
                    {t("path", { section: chosen.sectionCode, division: chosen.divisionCode, group: chosen.groupCode })}
                  </span>
                </>
              ) : (
                <span className="text-sm text-gray-400">{isLoading ? t("loading") : placeholder}</span>
              )}
            </span>
            <span className="shrink-0 text-sm font-medium text-brand-600 dark:text-brand-400">
              {browsing ? t("close") : chosen ? t("change") : t("browse")}
            </span>
          </button>
        )}
      </FieldShell>

      {browsing && (
        <div id={panelId} className="mt-3 rounded-xl border border-gray-200 p-3 sm:p-4 dark:border-gray-800">
          <ClassificationTree
            sections={sections ?? []}
            selectedId={value}
            initiallyOpen={chosen ? [chosen.sectionCode, chosen.divisionCode] : []}
            listClassName="max-h-96 overflow-y-auto"
            onSelect={(c) => {
              onChange(c.id);
              setBrowsing(false);
            }}
          />
        </div>
      )}
    </div>
  );
}
