import type { ReactNode } from "react";

/** A card title prefixed with its position in the application journey. */
export function StepTitle({ step, children }: { step: number; children: ReactNode }) {
  return (
    <span className="flex items-center gap-3">
      <span
        aria-hidden="true"
        className="flex size-7 shrink-0 items-center justify-center rounded-md bg-brand-950 font-mono text-theme-xs font-medium text-accent"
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
