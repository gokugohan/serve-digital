"use client";

import { JOURNEY, journeyIndex } from "@/lib/domain";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";

/** The applicant's four-step view of the application journey. */
export function JourneyTracker({ status }: { status: string }) {
  const t = useTranslations("journey");
  const current = journeyIndex(status);
  const finished = ["Approved", "Rejected", "Closed"].includes(status);
  const attention = status === "ReturnedForCorrection";

  return (
    <ol className="flex w-full items-start" aria-label="Progress">
      {JOURNEY.map((step, i) => {
        const done = i < current || (finished && i === current);
        const isCurrent = i === current && !finished;
        return (
          <li key={step} className="relative flex flex-1 flex-col items-center text-center">
            {i > 0 && (
              <span
                aria-hidden="true"
                className={cn(
                  "absolute top-3.5 right-1/2 h-0.5 w-full -translate-y-1/2",
                  i <= current ? "bg-brand-500" : "bg-gray-200 dark:bg-gray-800",
                )}
              />
            )}
            <span
              aria-current={isCurrent ? "step" : undefined}
              className={cn(
                "relative z-1 flex size-7 items-center justify-center rounded-md border-2 font-mono text-theme-xs font-semibold",
                done && status !== "Rejected" && "border-brand-500 bg-brand-500 text-white",
                done && status === "Rejected" && i === current && "border-error-500 bg-error-500 text-white",
                done && status === "Rejected" && i < current && "border-brand-500 bg-brand-500 text-white",
                isCurrent && !attention && "border-brand-500 bg-white text-brand-600 dark:bg-gray-900",
                isCurrent && attention && "border-warning-500 bg-white text-warning-600 dark:bg-gray-900",
                !done && !isCurrent && "border-gray-300 bg-white text-gray-400 dark:border-gray-700 dark:bg-gray-900",
              )}
            >
              {done ? (status === "Rejected" && i === current ? "✕" : "✓") : i + 1}
            </span>
            <span
              className={cn(
                "mt-2 px-1 text-theme-xs sm:text-theme-sm",
                isCurrent ? "font-semibold text-gray-800 dark:text-white/90" : "text-gray-500 dark:text-gray-400",
              )}
            >
              {t(step)}
            </span>
          </li>
        );
      })}
    </ol>
  );
}
