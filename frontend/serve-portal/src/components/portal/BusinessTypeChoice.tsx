"use client";

import { BUSINESS_TYPES } from "@/lib/domain";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";

/** Business type as explained choices rather than a bare dropdown. */
export function BusinessTypeChoice({
  value,
  onChange,
  legend,
  note,
}: {
  value: string;
  onChange: (value: string) => void;
  legend: string;
  note?: string;
}) {
  const t = useTranslations("businessType");
  const tHelp = useTranslations("businessTypeHelp");
  return (
    <fieldset>
      <legend className="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400">{legend}</legend>
      <div className="grid gap-2 sm:grid-cols-2">
        {BUSINESS_TYPES.map((type) => {
          const checked = value === type;
          return (
            <label
              key={type}
              className={cn(
                "flex cursor-pointer gap-3 rounded-xl border p-4 transition",
                checked
                  ? "border-brand-500 bg-brand-50 dark:bg-brand-500/10"
                  : "border-gray-300 hover:bg-gray-50 dark:border-gray-700 dark:hover:bg-white/3",
              )}
            >
              <input
                type="radio"
                name="businessType"
                value={type}
                checked={checked}
                onChange={() => onChange(type)}
                className="mt-0.5 size-4 accent-brand-500"
              />
              <span>
                <span className="block text-sm font-medium text-gray-800 dark:text-white/90">{t(type)}</span>
                <span className="mt-0.5 block text-theme-xs text-gray-500 dark:text-gray-400">{tHelp(type)}</span>
              </span>
            </label>
          );
        })}
      </div>
      {note && <p className="mt-2 text-theme-xs text-gray-400">{note}</p>}
    </fieldset>
  );
}
