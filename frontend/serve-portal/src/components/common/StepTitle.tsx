import type { ReactNode } from "react";

/** A card title prefixed with its position in the application journey. */
export function StepTitle({ step, children }: { step: number; children: ReactNode }) {
  return (
    <span className="flex items-center gap-3">
      <span
        aria-hidden="true"
        className="flex size-7 shrink-0 items-center justify-center rounded-full bg-brand-500 text-theme-xs font-semibold text-white"
      >
        {step}
      </span>
      <span>
        <span className="sr-only">{`Step ${step}: `}</span>
        {children}
      </span>
    </span>
  );
}
