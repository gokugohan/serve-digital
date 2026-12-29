"use client";

import { useSidebar } from "@/context/SidebarContext";
import { useWorkspace } from "@/context/WorkspaceContext";
import { Link, usePathname } from "@/i18n/navigation";
import { BellIcon, CheckCircleIcon, DocsIcon, ListIcon, PlusIcon, FolderIcon, GridIcon, HorizontaLDots, PieChartIcon, TaskIcon } from "@/icons";
import { useAuth } from "@/lib/auth";
import { STAGE_QUEUES, type Permission, type StageQueue } from "@/lib/domain";
import { useStageCount } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import Image from "next/image";
import { useSearchParams } from "next/navigation";

type NavItem = {
  key: string;
  path: string;
  icon: React.ReactNode;
  permission?: Permission;
  /** Position in the registration workflow; unnumbered items are tools, not steps. */
  step?: number;
  /** Queue pages show how many cases are waiting at this stage. */
  queue?: StageQueue;
};

export const NAV_GROUPS: { key: string; items: NavItem[] }[] = [
  {
    key: "overview",
    items: [{ key: "overview", path: "/", icon: <GridIcon />, permission: "viewReports" }],
  },
  {
    key: "workflow",
    items: [
      { key: "names", path: "/names", icon: <CheckCircleIcon />, permission: "manageApplications", step: 1 },
      { key: "newRegistration", path: "/applications/new", icon: <PlusIcon />, permission: "manageApplications", step: 2 },
      { key: "intake", path: "/applications?tab=intake", icon: <TaskIcon />, permission: "manageApplications", step: 3, queue: "intake" },
      { key: "review", path: "/applications?tab=review", icon: <TaskIcon />, permission: "manageApplications", step: 4, queue: "review" },
      { key: "decision", path: "/applications?tab=decision", icon: <TaskIcon />, permission: "manageApplications", step: 5, queue: "decision" },
      { key: "register", path: "/register", icon: <FolderIcon />, permission: "viewRegister", step: 6 },
    ],
  },
  {
    key: "tools",
    items: [
      { key: "applications", path: "/applications", icon: <TaskIcon />, permission: "manageApplications" },
      { key: "documents", path: "/documents", icon: <DocsIcon />, permission: "viewRegister" },
      { key: "reports", path: "/reports", icon: <PieChartIcon />, permission: "viewReports" },
      { key: "notifications", path: "/notifications", icon: <BellIcon /> },
    ],
  },
  {
    key: "system",
    items: [
      { key: "activities", path: "/activities", icon: <ListIcon />, permission: "manageActivities" },
      { key: "configuration", path: "/configuration", icon: <DocsIcon />, permission: "manageConfiguration" },
    ],
  },
];

/** Waiting-case count for a workflow stage; renders nothing until it loads or while the stage is empty. */
function StageCount({ queue }: { queue: StageQueue }) {
  const { data } = useStageCount(STAGE_QUEUES[queue]);
  if (!data) return null;
  return (
    <span className="ms-auto rounded-md bg-accent px-1.5 font-mono text-theme-xs font-medium text-brand-950">
      {data}
    </span>
  );
}

const AppSidebar: React.FC = () => {
  const { isExpanded, isMobileOpen, isHovered, setIsHovered } = useSidebar();
  const pathname = usePathname();
  const t = useTranslations("nav");
  const tApp = useTranslations("app");
  const { can } = useAuth();
  const { hrefFor } = useWorkspace();
  const showText = isExpanded || isHovered || isMobileOpen;

  const searchParams = useSearchParams();
  const tab = searchParams.get("tab");

  const isActive = (item: NavItem) => {
    if (item.queue) return pathname.startsWith("/applications") && tab === item.queue;
    if (item.path === "/") return pathname === "/";
    if (item.path === "/applications")
      return pathname.startsWith("/applications") && !pathname.startsWith("/applications/new") && !(tab && tab in STAGE_QUEUES);
    return pathname.startsWith(item.path);
  };

  return (
    <aside
      aria-label={tApp("name")}
      className={cn(
        "fixed top-0 left-0 z-50 flex h-full flex-col bg-brand-950 px-5 text-white transition-all duration-300 ease-in-out rtl:right-0 rtl:left-auto dark:border-e dark:border-gray-800",
        showText ? "w-72.5" : "w-22.5",
        isMobileOpen ? "translate-x-0" : "-translate-x-full rtl:translate-x-full",
        "xl:translate-x-0 xl:rtl:translate-x-0",
      )}
      onMouseEnter={() => !isExpanded && setIsHovered(true)}
      onMouseLeave={() => setIsHovered(false)}
    >
      <div className={cn("flex py-8", !showText ? "xl:justify-center" : "justify-start")}>
        <Link href="/" aria-label={tApp("name")}>
          {showText ? (
            <Image src="/images/logo/logo-dark.svg" alt="" width={170} height={40} priority />
          ) : (
            <Image src="/images/logo/logo-icon.svg" alt="" width={32} height={32} priority />
          )}
        </Link>
      </div>

      <nav className="no-scrollbar flex flex-col gap-6 overflow-y-auto">
        {NAV_GROUPS.map((group) => {
          const items = group.items.filter((i) => !i.permission || can(i.permission));
          if (items.length === 0) return null;
          return (
            <div key={group.key}>
              <h2
                className={cn(
                  "label-mono mb-3 flex text-brand-200",
                  !showText ? "xl:justify-center" : "justify-start",
                )}
              >
                {showText ? t(`groups.${group.key}`) : <HorizontaLDots aria-hidden="true" />}
              </h2>
              <ul className="flex flex-col gap-1">
                {items.map((item) => {
                  const active = isActive(item);
                  return (
                    <li key={item.key}>
                      <Link
                        href={hrefFor(item.path)}
                        aria-current={active ? "page" : undefined}
                        title={!showText ? (item.step ? `${item.step}. ${t(item.key)}` : t(item.key)) : undefined}
                        className={cn(
                          "group menu-item",
                          active ? "menu-item-active" : "menu-item-inactive",
                          !showText && "xl:justify-center",
                        )}
                      >
                        {item.step ? (
                          <span
                            aria-hidden="true"
                            className={cn(
                              "flex size-6 shrink-0 items-center justify-center rounded-md border font-mono text-theme-xs font-medium",
                              active
                                ? "border-accent bg-accent text-brand-950"
                                : "border-white/25 text-brand-200",
                            )}
                          >
                            {item.step}
                          </span>
                        ) : (
                          <span className={active ? "menu-item-icon-active" : "menu-item-icon-inactive"}>
                            {item.icon}
                          </span>
                        )}
                        {showText && <span className="menu-item-text">{t(item.key)}</span>}
                        {showText && item.queue && <StageCount queue={item.queue} />}
                      </Link>
                    </li>
                  );
                })}
              </ul>
            </div>
          );
        })}
      </nav>
    </aside>
  );
};

export default AppSidebar;
