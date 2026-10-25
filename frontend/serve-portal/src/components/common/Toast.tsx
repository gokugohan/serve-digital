"use client";

import { cn } from "@/utils";
import { createContext, useCallback, useContext, useState } from "react";

type Toast = { id: number; tone: "success" | "error"; message: string };

const ToastContext = createContext<((tone: Toast["tone"], message: string) => void) | undefined>(undefined);

export function ToastProvider({ children }: { children: React.ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);

  const push = useCallback((tone: Toast["tone"], message: string) => {
    const id = Date.now() + Math.random();
    setToasts((t) => [...t, { id, tone, message }]);
    setTimeout(() => setToasts((t) => t.filter((x) => x.id !== id)), tone === "error" ? 8000 : 4500);
  }, []);

  return (
    <ToastContext.Provider value={push}>
      {children}
      <div
        aria-live="polite"
        className="pointer-events-none fixed inset-x-4 bottom-4 z-999999 flex flex-col items-end gap-2 sm:inset-x-auto sm:end-6"
      >
        {toasts.map((t) => (
          <div
            key={t.id}
            role={t.tone === "error" ? "alert" : "status"}
            className={cn(
              "pointer-events-auto w-full max-w-sm rounded-xl border px-4 py-3 text-sm shadow-theme-lg",
              t.tone === "success"
                ? "border-success-200 bg-success-50 text-success-800 dark:border-success-500/30 dark:bg-gray-900 dark:text-success-400"
                : "border-error-200 bg-error-50 text-error-800 dark:border-error-500/30 dark:bg-gray-900 dark:text-error-400",
            )}
          >
            {t.message}
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast() {
  const push = useContext(ToastContext);
  if (!push) throw new Error("useToast must be used within a ToastProvider");
  return {
    success: (message: string) => push("success", message),
    error: (error: unknown) => push("error", error instanceof Error ? error.message : String(error)),
  };
}
