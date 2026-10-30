"use client";

import Badge from "@/components/ui/badge/Badge";
import { formatDate } from "@/lib/format";
import { useTranslations } from "next-intl";

/**
 * Standing against the legal processing limit, as computed by RegistrationCase.DeadlineState:
 * Overdue / DueSoon / OnTrack while SERVE holds the application, OnTime / Late once decided.
 */
export function DeadlineBadge({ state, dueAtUtc }: { state?: string | null; dueAtUtc?: string | null }) {
  const t = useTranslations("deadline");
  if (!state || !dueAtUtc) return <span className="text-gray-400">—</span>;

  const date = formatDate(dueAtUtc);
  switch (state) {
    case "Overdue":
      return (
        <Badge size="sm" color="error">
          {t("overdue", { date })}
        </Badge>
      );
    case "DueSoon":
      return (
        <Badge size="sm" color="warning">
          {t("due", { date })}
        </Badge>
      );
    case "OnTrack":
      return <span className="whitespace-nowrap text-gray-600 dark:text-gray-400">{t("due", { date })}</span>;
    case "OnTime":
      return (
        <Badge size="sm" color="success">
          {t("onTime")}
        </Badge>
      );
    case "Late":
      return (
        <Badge size="sm" color="warning">
          {t("late")}
        </Badge>
      );
    default:
      return <span className="text-gray-400">—</span>;
  }
}
