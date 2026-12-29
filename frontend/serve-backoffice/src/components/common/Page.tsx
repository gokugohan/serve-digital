"use client";

import Badge from "@/components/ui/badge/Badge";
import Button from "@/components/ui/button/Button";
import { Modal } from "@/components/ui/modal";
import { Link } from "@/i18n/navigation";
import {
  APPLICATION_STATUS_COLOR,
  RECORD_STATUS_COLOR,
  type ApplicationStatus,
  type RecordStatus,
} from "@/lib/domain";
import { useUserDirectory } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import type { ReactNode } from "react";

// ── Layout ───────────────────────────────────────────────────────────────────

export function PageHeader({
  title,
  description,
  back,
  actions,
}: {
  title: ReactNode;
  description?: ReactNode;
  back?: { href: string; label: string };
  actions?: ReactNode;
}) {
  return (
    <div className="mb-6">
      {back && (
        <Link
          href={back.href}
          className="mb-3 inline-flex items-center gap-1 text-theme-sm text-gray-500 hover:text-brand-500 dark:text-gray-400"
        >
          <span aria-hidden="true">←</span> {back.label}
        </Link>
      )}
      <div className="flex flex-wrap items-end justify-between gap-4 border-b border-gray-800 pb-4 dark:border-gray-700">
        <div className="min-w-0">
          <h1 className="text-title-sm font-semibold tracking-tight text-gray-800 dark:text-white/90">{title}</h1>
          {description && <p className="mt-1 max-w-3xl text-sm text-gray-500 dark:text-gray-400">{description}</p>}
        </div>
        {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
      </div>
    </div>
  );
}

export function Card({
  title,
  description,
  actions,
  children,
  className,
  bodyClassName,
}: {
  title?: ReactNode;
  description?: ReactNode;
  actions?: ReactNode;
  children: ReactNode;
  className?: string;
  bodyClassName?: string;
}) {
  return (
    <section
      className={cn(
        "rounded-2xl border border-gray-200 bg-white dark:border-gray-800 dark:bg-white/3",
        className,
      )}
    >
      {(title || actions) && (
        <div className="flex flex-wrap items-start justify-between gap-3 border-b border-gray-100 px-5 py-4 dark:border-gray-800">
          <div>
            {title && <h2 className="text-base font-semibold text-gray-800 dark:text-white/90">{title}</h2>}
            {description && <p className="mt-0.5 text-theme-sm text-gray-500 dark:text-gray-400">{description}</p>}
          </div>
          {actions}
        </div>
      )}
      <div className={cn("p-5", bodyClassName)}>{children}</div>
    </section>
  );
}

/** Label / value pairs for record summaries. */
export function DetailList({
  items,
  columns = 3,
}: {
  /** `wide` items span the full row and wrap instead of truncating. */
  items: { label: ReactNode; value: ReactNode; wide?: boolean }[];
  columns?: 1 | 2 | 3;
}) {
  const grid = { 1: "", 2: "sm:grid-cols-2", 3: "sm:grid-cols-2 lg:grid-cols-3" }[columns];
  return (
    <dl className={cn("grid gap-x-6 gap-y-4", grid)}>
      {items.map((item, i) => (
        <div key={i} className={cn("min-w-0", item.wide && "sm:col-span-full")}>
          <dt className="label-mono text-gray-500 dark:text-gray-400">{item.label}</dt>
          <dd className={cn("mt-1 text-sm font-medium text-gray-800 dark:text-white/90", !item.wide && "truncate")}>{item.value}</dd>
        </div>
      ))}
    </dl>
  );
}

// ── Status ───────────────────────────────────────────────────────────────────

export function ApplicationStatusBadge({ status }: { status: string }) {
  const t = useTranslations("applicationStatus");
  const color = APPLICATION_STATUS_COLOR[status as ApplicationStatus] ?? "light";
  return (
    <Badge size="sm" color={color}>
      {t.has(status) ? t(status) : status}
    </Badge>
  );
}

export function RecordStatusBadge({ status }: { status: string }) {
  const t = useTranslations("recordStatus");
  const color = RECORD_STATUS_COLOR[status as RecordStatus] ?? "light";
  return (
    <Badge size="sm" color={color}>
      {t.has(status) ? t(status) : status}
    </Badge>
  );
}

// ── People ───────────────────────────────────────────────────────────────────

/** Shows a user's name from the staff directory instead of their ID. */
export function UserName({ id, fallback }: { id: string | null | undefined; fallback?: string }) {
  const t = useTranslations("common");
  const { byId } = useUserDirectory();
  if (!id) return <>{fallback ?? t("system")}</>;
  const user = byId.get(id);
  return <span title={user?.email}>{user?.displayName ?? t("unknownUser")}</span>;
}

// ── Loading / empty / error ──────────────────────────────────────────────────

export function Skeleton({ className }: { className?: string }) {
  return <div className={cn("animate-pulse rounded-md bg-gray-100 dark:bg-white/5", className)} />;
}

export function LoadingBlock({ rows = 4 }: { rows?: number }) {
  const t = useTranslations("common");
  return (
    <div role="status" aria-label={t("loading")} className="space-y-3">
      {Array.from({ length: rows }, (_, i) => (
        <Skeleton key={i} className="h-10 w-full" />
      ))}
    </div>
  );
}

export function EmptyState({ message, action }: { message: ReactNode; action?: ReactNode }) {
  return (
    <div className="flex flex-col items-center gap-3 px-6 py-12 text-center">
      <p className="text-sm text-gray-500 dark:text-gray-400">{message}</p>
      {action}
    </div>
  );
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const t = useTranslations("common");
  return (
    <div role="alert" className="flex flex-col items-center gap-3 px-6 py-12 text-center">
      <p className="text-sm font-medium text-gray-800 dark:text-white/90">{t("errorTitle")}</p>
      <p className="max-w-md text-sm text-gray-500 dark:text-gray-400">
        {error instanceof Error ? error.message : String(error)}
      </p>
      {onRetry && (
        <Button size="sm" variant="outline" onClick={onRetry}>
          {t("retry")}
        </Button>
      )}
    </div>
  );
}

// ── Navigation within a page ─────────────────────────────────────────────────

export function Tabs<T extends string>({
  tabs,
  value,
  onChange,
  label,
}: {
  tabs: { value: T; label: ReactNode; count?: number }[];
  value: T;
  onChange: (value: T) => void;
  label: string;
}) {
  return (
    <div role="tablist" aria-label={label} className="no-scrollbar flex gap-1 overflow-x-auto">
      {tabs.map((tab) => {
        const selected = tab.value === value;
        return (
          <button
            key={tab.value}
            role="tab"
            type="button"
            aria-selected={selected}
            onClick={() => onChange(tab.value)}
            className={cn(
              "inline-flex items-center gap-2 rounded-lg px-3 py-2 text-theme-sm font-medium whitespace-nowrap transition",
              selected
                ? "bg-brand-50 text-brand-600 dark:bg-brand-500/15 dark:text-brand-400"
                : "text-gray-500 hover:bg-gray-100 hover:text-gray-700 dark:text-gray-400 dark:hover:bg-white/5",
            )}
          >
            {tab.label}
            {tab.count !== undefined && (
              <span
                className={cn(
                  "rounded-md px-1.5 font-mono text-theme-xs",
                  selected ? "bg-brand-100 dark:bg-brand-500/20" : "bg-gray-100 dark:bg-white/5",
                )}
              >
                {tab.count}
              </span>
            )}
          </button>
        );
      })}
    </div>
  );
}

export function Pagination({
  page,
  pageSize,
  total,
  onPageChange,
}: {
  page: number;
  pageSize: number;
  total: number;
  onPageChange: (page: number) => void;
}) {
  const t = useTranslations("common");
  const pages = Math.max(1, Math.ceil(total / pageSize));
  if (total === 0) return null;
  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, total);

  return (
    <nav
      aria-label="Pagination"
      className="flex flex-wrap items-center justify-between gap-3 border-t border-gray-100 px-5 py-3 dark:border-gray-800"
    >
      <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t("showing", { from, to, total })}</p>
      <div className="flex items-center gap-2">
        <Button size="sm" variant="outline" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
          {t("previous")}
        </Button>
        <span className="text-theme-sm text-gray-500 dark:text-gray-400">{t("pageOf", { page, pages })}</span>
        <Button size="sm" variant="outline" disabled={page >= pages} onClick={() => onPageChange(page + 1)}>
          {t("next")}
        </Button>
      </div>
    </nav>
  );
}

// ── Dialogs ──────────────────────────────────────────────────────────────────

export function Dialog({
  open,
  onClose,
  title,
  description,
  children,
  footer,
}: {
  open: boolean;
  onClose: () => void;
  title: ReactNode;
  description?: ReactNode;
  children?: ReactNode;
  footer: ReactNode;
}) {
  return (
    <Modal isOpen={open} onClose={onClose} className="m-4 max-w-lg p-6 sm:p-8">
      <div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
        <h2 id="dialog-title" className="pe-10 text-lg font-semibold text-gray-800 dark:text-white/90">
          {title}
        </h2>
        {description && <p className="mt-2 text-sm text-gray-500 dark:text-gray-400">{description}</p>}
        {children && <div className="mt-5 space-y-4">{children}</div>}
        <div className="mt-6 flex flex-wrap justify-end gap-2">{footer}</div>
      </div>
    </Modal>
  );
}
