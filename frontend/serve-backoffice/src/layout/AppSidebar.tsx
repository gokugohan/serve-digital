"use client";

import { useSidebar } from "@/context/SidebarContext";
import { Link, usePathname } from "@/i18n/navigation";
import { BellIcon, CheckCircleIcon, DocsIcon, ListIcon, PlusIcon, FolderIcon, GridIcon, HorizontaLDots, PieChartIcon, TaskIcon } from "@/icons";
import { useAuth } from "@/lib/auth";
import type { Permission } from "@/lib/domain";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import Image from "next/image";

type NavItem = {
  key: string;
  path: string;
  icon: React.ReactNode;
  permission?: Permission;
};

const groups: { key: string; items: NavItem[] }[] = [
  {
    key: "work",
    items: [
      { key: "overview", path: "/", icon: <GridIcon />, permission: "viewReports" },
      { key: "names", path: "/names", icon: <CheckCircleIcon />, permission: "manageApplications" },
      { key: "newRegistration", path: "/applications/new", icon: <PlusIcon />, permission: "manageApplications" },
      { key: "applications", path: "/applications", icon: <TaskIcon />, permission: "manageApplications" },
      { key: "register", path: "/register", icon: <FolderIcon />, permission: "viewRegister" },
      { key: "documents", path: "/documents", icon: <DocsIcon />, permission: "viewRegister" },
    ],
  },
  {
    key: "oversight",
    items: [
      { key: "reports", path: "/reports", icon: <PieChartIcon />, permission: "viewReports" },
      { key: "notifications", path: "/notifications", icon: <BellIcon /> },
    ],
  },
  {
    key: "system",
    items: [{ key: "activities", path: "/activities", icon: <ListIcon />, permission: "manageActivities" }],
  },
];

const AppSidebar: React.FC = () => {
  const { isExpanded, isMobileOpen, isHovered, setIsHovered } = useSidebar();
  const pathname = usePathname();
  const t = useTranslations("nav");
  const tApp = useTranslations("app");
  const { can } = useAuth();
  const showText = isExpanded || isHovered || isMobileOpen;

  const isActive = (path: string) =>
    path === "/"
      ? pathname === "/"
      : path === "/applications"
        ? pathname.startsWith(path) && !pathname.startsWith("/applications/new")
        : pathname.startsWith(path);

  return (
    <aside
      aria-label={tApp("name")}
      className={cn(
        "fixed top-0 left-0 z-50 flex h-full flex-col border-r border-gray-200 bg-white px-5 text-gray-900 transition-all duration-300 ease-in-out rtl:right-0 rtl:left-auto rtl:border-r-0 rtl:border-l dark:border-gray-800 dark:bg-gray-900",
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
            <>
              <Image className="dark:hidden" src="/images/logo/logo.svg" alt="" width={170} height={40} priority />
              <Image
                className="hidden dark:block"
                src="/images/logo/logo-dark.svg"
                alt=""
                width={170}
                height={40}
                priority
              />
            </>
          ) : (
            <Image src="/images/logo/logo-icon.svg" alt="" width={32} height={32} priority />
          )}
        </Link>
      </div>

      <nav className="no-scrollbar flex flex-col gap-6 overflow-y-auto">
        {groups.map((group) => {
          const items = group.items.filter((i) => !i.permission || can(i.permission));
          if (items.length === 0) return null;
          return (
            <div key={group.key}>
              <h2
                className={cn(
                  "mb-4 flex text-xs leading-5 text-gray-400 uppercase",
                  !showText ? "xl:justify-center" : "justify-start",
                )}
              >
                {showText ? t(`groups.${group.key}`) : <HorizontaLDots aria-hidden="true" />}
              </h2>
              <ul className="flex flex-col gap-1">
                {items.map((item) => {
                  const active = isActive(item.path);
                  return (
                    <li key={item.key}>
                      <Link
                        href={item.path}
                        aria-current={active ? "page" : undefined}
                        title={!showText ? t(item.key) : undefined}
                        className={cn(
                          "group menu-item",
                          active ? "menu-item-active" : "menu-item-inactive",
                          !showText && "xl:justify-center",
                        )}
                      >
                        <span className={active ? "menu-item-icon-active" : "menu-item-icon-inactive"}>
                          {item.icon}
                        </span>
                        {showText && <span className="menu-item-text">{t(item.key)}</span>}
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
