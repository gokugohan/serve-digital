"use client";

import { TextField } from "@/components/form/Field";
import { formatDate } from "@/lib/format";
import { useNameCheck } from "@/lib/queries";
import { useTranslations } from "next-intl";
import type { ReactNode } from "react";

/** SERVE's public name check. `action` renders next to an available name, e.g. a reserve button. */
export function NameCheck({
  value,
  onChange,
  action,
}: {
  value: string;
  onChange: (value: string) => void;
  action?: (name: string) => ReactNode;
}) {
  const t = useTranslations("names.check");
  const { data, isFetching } = useNameCheck(value);
  const ready = value.trim().length >= 3 && !!data && data.searchTerm === value.trim();

  return (
    <div>
      <TextField label={t("label")} hint={t("hint")} maxLength={200} value={value} onChange={onChange} />
      <div role="status" aria-live="polite" className="mt-3 min-h-6">
        {value.trim().length >= 3 && !ready && isFetching && (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t("checking")}</p>
        )}
        {ready && (
          <>
            <div className="flex flex-wrap items-center gap-3">
              <p
                className={
                  data.available
                    ? "text-sm font-medium text-success-600 dark:text-success-500"
                    : "text-sm font-medium text-error-600 dark:text-error-400"
                }
              >
                {data.available ? t("available") : t("taken")}
              </p>
              {data.available && action?.(value.trim())}
            </div>
            {data.matches.length > 0 && (
              <div className="mt-3">
                <p className="text-theme-xs font-medium text-gray-500 uppercase dark:text-gray-400">{t("similar")}</p>
                <ul className="mt-1 space-y-1 text-sm text-gray-700 dark:text-gray-300">
                  {data.matches.map((m) => (
                    <li key={`${m.kind}-${m.name}`}>
                      {m.name}{" "}
                      <span className="text-theme-xs text-gray-500">
                        ·{" "}
                        {m.kind === "Reserved" && m.reservedUntilUtc
                          ? t("reservedUntil", { date: formatDate(m.reservedUntilUtc) })
                          : t("registered")}
                      </span>
                    </li>
                  ))}
                </ul>
              </div>
            )}
          </>
        )}
      </div>
    </div>
  );
}
