"use client";

import { APPLICATION_STAGES, stageOf } from "@/lib/domain";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";

/** Horizontal progress indicator for the main application workflow. */
export default function StageTracker({ status }: { status: string }) {
  const t = useTranslations("applicationStage");
  const stage = stageOf(status);
  const currentIndex =
    stage === "Draft" ? -1 : stage === "ReturnedForCorrection" ? 1 : APPLICATION_STAGES.indexOf(stage);
  const rejected = status === "Rejected";

  return (
    <ol className="flex w-full items-start" aria-label="Progress">
      {APPLICATION_STAGES.map((s, i) => {
        const done = i < currentIndex || (i === currentIndex && s === "Decided");
        const current = i === currentIndex && s !== "Decided";
        const paused = current && stage === "ReturnedForCorrection";
        return (
          <li key={s} className="relative flex flex-1 flex-col items-center text-center">
            {i > 0 && (
              <span
                aria-hidden="true"
                className={cn(
                  "absolute top-3.5 right-1/2 h-0.5 w-full -translate-y-1/2",
                  i <= currentIndex ? "bg-brand-500" : "bg-gray-200 dark:bg-gray-800",
                )}
              />
            )}
            <span
              aria-current={current ? "step" : undefined}
              className={cn(
                "relative z-1 flex size-7 items-center justify-center rounded-md border-2 font-mono text-theme-xs font-semibold",
                done && !(s === "Decided" && rejected) && "border-brand-500 bg-brand-500 text-white",
                done && s === "Decided" && rejected && "border-error-500 bg-error-500 text-white",
                current && !paused && "border-brand-500 bg-white text-brand-600 dark:bg-gray-900",
                paused && "border-error-500 bg-white text-error-600 dark:bg-gray-900",
                !done && !current && "border-gray-300 bg-white text-gray-400 dark:border-gray-700 dark:bg-gray-900",
              )}
            >
              {done ? (s === "Decided" && rejected ? "✕" : "✓") : i + 1}
            </span>
            <span
              className={cn(
                "mt-2 px-1 text-theme-xs",
                current ? "font-semibold text-gray-800 dark:text-white/90" : "text-gray-500 dark:text-gray-400",
              )}
            >
              {t(s)}
            </span>
          </li>
        );
      })}
    </ol>
  );
}
