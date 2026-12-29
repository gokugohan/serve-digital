"use client";

import { HOME_KEY, useWorkspace } from "@/context/WorkspaceContext";
import { Link } from "@/i18n/navigation";
import { GridIcon } from "@/icons";
import { NAV_GROUPS } from "@/layout/AppSidebar";
import { useAuth } from "@/lib/auth";
import { useOpenRecordName } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import { useEffect, useRef } from "react";

const MENU_ITEMS = NAV_GROUPS.flatMap((g) => g.items);

/** The open screens, one tab each. Overview is always first and stays open. */
export default function TabStrip() {
  const t = useTranslations("workspace");
  const tNav = useTranslations("nav");
  const { can } = useAuth();
  const { tabs, activeKey } = useWorkspace();
  const strip = useRef<HTMLUListElement>(null);

  useEffect(() => {
    strip.current
      ?.querySelector('[data-active="true"]')
      ?.scrollIntoView({ block: "nearest", inline: "nearest" });
  }, [activeKey, tabs.length]);

  return (
    <nav
      aria-label={t("openTabs")}
      className="border-b border-gray-200 bg-gray-100 px-3 pt-1.5 xl:px-6 dark:border-gray-800 dark:bg-gray-950"
    >
      <ul
        ref={strip}
        className="-mb-px no-scrollbar flex gap-1 overflow-x-auto"
      >
        {can("viewReports") && (
          <li
            data-active={activeKey === HOME_KEY}
            className={tabClass(activeKey === HOME_KEY)}
          >
            <Link
              href={HOME_KEY}
              aria-label={tNav("overview")}
              title={tNav("overview")}
              aria-current={activeKey === HOME_KEY ? "page" : undefined}
              className="flex h-9 items-center px-3"
            >
              <GridIcon aria-hidden="true" />
            </Link>
          </li>
        )}
        {tabs
          .filter((tab) => tab.key !== HOME_KEY)
          .map((tab) => (
            <OpenTab
              key={tab.key}
              tabKey={tab.key}
              href={tab.href}
              active={tab.key === activeKey}
            />
          ))}
      </ul>
    </nav>
  );
}

function tabClass(active: boolean) {
  return cn(
    "flex shrink-0 items-center border border-t-3 text-theme-sm transition-colors",
    active
      ? "border-gray-200 border-t-accent border-b-canvas bg-canvas font-medium text-gray-800 dark:border-gray-800 dark:border-t-accent dark:border-b-gray-900 dark:bg-gray-900 dark:text-white/90"
      : "border-transparent text-gray-600 hover:bg-white/60 hover:text-gray-800 dark:text-gray-400 dark:hover:bg-white/5 dark:hover:text-white/90",
  );
}

function OpenTab({
  tabKey,
  href,
  active,
}: {
  tabKey: string;
  href: string;
  active: boolean;
}) {
  const t = useTranslations("workspace");
  const tNav = useTranslations("nav");
  const { closeTab } = useWorkspace();
  const recordName = useOpenRecordName(tabKey);
  const item = MENU_ITEMS.find((i) => i.path === tabKey);
  const title = item
    ? tNav(item.key)
    : (recordName ??
      (tabKey.startsWith("/register/")
        ? t("business")
        : tabKey.startsWith("/applications/")
          ? t("application")
          : tabKey));

  return (
    <li data-active={active} className={tabClass(active)}>
      <Link
        href={href}
        title={title}
        aria-current={active ? "page" : undefined}
        className="flex h-9 max-w-56 items-center ps-3 pe-1"
      >
        <span className="truncate">{title}</span>
      </Link>
      <button
        type="button"
        onClick={() => closeTab(tabKey)}
        aria-label={t("closeTab", { title })}
        className="me-1 flex size-6 items-center justify-center rounded-md text-gray-500 hover:bg-gray-200 hover:text-gray-800 dark:text-gray-400 dark:hover:bg-white/10 dark:hover:text-white"
      >
        <svg width="10" height="10" viewBox="0 0 10 10" aria-hidden="true">
          <path d="M1 1l8 8M9 1L1 9" stroke="currentColor" strokeWidth="1.5" />
        </svg>
      </button>
    </li>
  );
}
