"use client";

import { Link } from "@/i18n/navigation";
import { BellIcon } from "@/icons";
import { num } from "@/lib/api/client";
import { formatRelative } from "@/lib/format";
import { useNotificationActions, useNotifications } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { Dropdown } from "../ui/dropdown/Dropdown";

/** Where a notification's "related entity" lives in the back office. */
export function notificationHref(type: string | null, id: string | null): string | null {
  if (!type || !id) return null;
  if (type === "RegistrationCase" || type === "Case") return `/applications/${id}`;
  if (type === "BusinessRecord") return `/register/${id}`;
  return null;
}

export default function NotificationDropdown() {
  const t = useTranslations("notifications");
  const [isOpen, setIsOpen] = useState(false);
  const { data } = useNotifications();
  const { markRead } = useNotificationActions();
  const items = data?.items ?? [];
  const unread = num(data?.unreadCount);

  return (
    <div className="relative">
      <button
        type="button"
        onClick={() => setIsOpen((o) => !o)}
        aria-label={unread ? `${t("open")} — ${t("unread", { count: unread })}` : t("open")}
        aria-expanded={isOpen}
        className="dropdown-toggle relative flex size-11 items-center justify-center rounded-lg border border-gray-200 bg-white text-gray-500 transition-colors hover:bg-gray-100 hover:text-gray-700 dark:border-gray-800 dark:bg-gray-900 dark:text-gray-400 dark:hover:bg-gray-800 dark:hover:text-white"
      >
        {unread > 0 && (
          <span className="absolute -top-0.5 -right-0.5 flex min-w-4.5 items-center justify-center rounded-md bg-accent px-1 font-mono text-[10px] font-medium text-brand-950">
            {unread > 9 ? "9+" : unread}
          </span>
        )}
        <BellIcon aria-hidden="true" className="fill-current" />
      </button>

      <Dropdown
        isOpen={isOpen}
        onClose={() => setIsOpen(false)}
        className="absolute -right-24 mt-4 flex max-h-120 w-87.5 flex-col rounded-2xl border border-gray-200 bg-white p-3 shadow-theme-lg sm:right-0 sm:w-90 dark:border-gray-800 dark:bg-gray-dark"
      >
        <div className="mb-3 flex items-center justify-between border-b border-gray-100 px-1 pb-3 dark:border-gray-700">
          <h2 className="text-base font-semibold text-gray-800 dark:text-gray-200">{t("title")}</h2>
          {unread > 0 && (
            <span className="text-theme-xs text-gray-500 dark:text-gray-400">{t("unread", { count: unread })}</span>
          )}
        </div>
        <ul className="custom-scrollbar flex flex-col overflow-y-auto">
          {items.length === 0 && (
            <li className="px-2 py-6 text-center text-theme-sm text-gray-500 dark:text-gray-400">{t("empty")}</li>
          )}
          {items.slice(0, 8).map((n) => {
            const href = notificationHref(n.relatedEntityType, n.relatedEntityId);
            const body = (
              <>
                <span className="flex items-center gap-2 text-theme-sm font-medium text-gray-800 dark:text-white/90">
                  {!n.isRead && <span className="size-2 shrink-0 rounded-full bg-brand-500" aria-hidden="true" />}
                  {n.title}
                </span>
                <span className="mt-0.5 block text-theme-xs text-gray-500 dark:text-gray-400">{n.message}</span>
                <span className="mt-1 block text-theme-xs text-gray-400">{formatRelative(n.createdAtUtc)}</span>
              </>
            );
            const className = cn(
              "block rounded-lg px-3 py-2.5 text-start hover:bg-gray-100 dark:hover:bg-white/5",
              !n.isRead && "bg-brand-25 dark:bg-brand-500/5",
            );
            const onOpen = () => {
              if (!n.isRead) markRead.mutate(n.id);
              setIsOpen(false);
            };
            return (
              <li key={n.id}>
                {href ? (
                  <Link href={href} className={className} onClick={onOpen}>
                    {body}
                  </Link>
                ) : (
                  <button type="button" className={cn(className, "w-full")} onClick={onOpen}>
                    {body}
                  </button>
                )}
              </li>
            );
          })}
        </ul>
        <Link
          href="/notifications"
          onClick={() => setIsOpen(false)}
          className="mt-3 flex justify-center rounded-lg border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-400 dark:hover:bg-gray-700"
        >
          {t("title")}
        </Link>
      </Dropdown>
    </div>
  );
}
