"use client";

import { Card, EmptyState, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
import Badge from "@/components/ui/badge/Badge";
import Button from "@/components/ui/button/Button";
import { Link } from "@/i18n/navigation";
import { num } from "@/lib/api/client";
import { formatDateTime } from "@/lib/format";
import { useNotificationActions, useNotifications } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";

const TYPE_COLOR = { Warning: "warning", ActionRequired: "error" } as const;

/** Where a notification's related item lives in the portal. */
function hrefFor(type: string | null, id: string | null) {
  if (type === "RegistrationCase" && id) return `/applications/${id}`;
  if (type === "BusinessRecord") return "/businesses";
  return null;
}

export default function NotificationsPage() {
  const t = useTranslations("notifications");
  const { data, isLoading, error, refetch } = useNotifications();
  const { markRead, markAllRead } = useNotificationActions();
  const items = data?.items ?? [];
  const unread = num(data?.unreadCount);

  return (
    <>
      <PageHeader
        title={t("title")}
        description={t("lead")}
        actions={
          unread > 0 && (
            <Button variant="outline" onClick={() => markAllRead.mutate()} loading={markAllRead.isPending}>
              {t("markAllRead")}
            </Button>
          )
        }
      />
      <Card bodyClassName="p-0">
        {isLoading ? (
          <div className="p-5">
            <LoadingBlock rows={4} />
          </div>
        ) : error ? (
          <ErrorState error={error} onRetry={() => refetch()} />
        ) : items.length === 0 ? (
          <EmptyState message={t("empty")} />
        ) : (
          <ul className="divide-y divide-gray-100 dark:divide-gray-800">
            {items.map((n) => {
              const href = hrefFor(n.relatedEntityType, n.relatedEntityId);
              const color = TYPE_COLOR[n.type as keyof typeof TYPE_COLOR];
              return (
                <li
                  key={n.id}
                  className={cn("flex flex-wrap items-start justify-between gap-3 px-5 py-4", !n.isRead && "bg-brand-25 dark:bg-brand-500/5")}
                >
                  <div className="min-w-0">
                    <p className="flex flex-wrap items-center gap-2 text-sm font-medium text-gray-800 dark:text-white/90">
                      {!n.isRead && <span className="size-2 rounded-full bg-brand-500" role="img" aria-label={t("unreadMarker")} />}
                      {href ? (
                        <Link href={href} onClick={() => !n.isRead && markRead.mutate(n.id)} className="hover:text-brand-500">
                          {n.title}
                        </Link>
                      ) : (
                        n.title
                      )}
                      {color && (
                        <Badge size="sm" color={color}>
                          {t(`type.${n.type as keyof typeof TYPE_COLOR}`)}
                        </Badge>
                      )}
                    </p>
                    <p className="mt-1 text-sm text-gray-600 dark:text-gray-300">{n.message}</p>
                    <p className="mt-1 text-theme-xs text-gray-400">{formatDateTime(n.createdAtUtc)}</p>
                  </div>
                  {!n.isRead && (
                    <Button size="sm" variant="ghost" onClick={() => markRead.mutate(n.id)}>
                      {t("markRead")}
                    </Button>
                  )}
                </li>
              );
            })}
          </ul>
        )}
      </Card>
    </>
  );
}
