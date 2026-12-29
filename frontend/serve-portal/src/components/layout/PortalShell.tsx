"use client";

import { ThemeToggleButton } from "@/components/common/ThemeToggleButton";
import { Dropdown } from "@/components/ui/dropdown/Dropdown";
import { Link, usePathname } from "@/i18n/navigation";
import { BellIcon, ChevronDownIcon } from "@/icons";
import { num } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { initials } from "@/lib/format";
import { useNotifications } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import Image from "next/image";
import { useState } from "react";

const NAV = [
  { key: "names", href: "/names", step: 1 },
  { key: "applications", href: "/applications", step: 2 },
  { key: "businesses", href: "/businesses", step: 3 },
] as const;

/** Small numbered marker showing the item's place in the applicant journey. */
function StepNumber({ n, active }: { n: number; active: boolean }) {
  return (
    <span
      aria-hidden="true"
      className={cn(
        "me-2 inline-flex size-5 items-center justify-center rounded-md border font-mono text-theme-xs font-medium",
        active ? "border-brand-500 bg-brand-500 text-white" : "border-gray-300 text-gray-500 dark:border-gray-600 dark:text-gray-400",
      )}
    >
      {n}
    </span>
  );
}

/** Public-facing layout: top navigation, optional full-width hero, content column, footer. */
export default function PortalShell({ children, hero }: { children: React.ReactNode; hero?: React.ReactNode }) {
  const t = useTranslations("nav");
  const tFooter = useTranslations("footer");
  return (
    <div className="flex min-h-screen flex-col bg-canvas dark:bg-gray-900">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-999999 focus:rounded-lg focus:bg-white focus:px-4 focus:py-2 focus:shadow-theme-lg"
      >
        {t("skipToContent")}
      </a>
      <PortalHeader />
      <main id="main" className="flex-1">
        {hero}
        <div className="mx-auto w-full max-w-6xl px-4 py-6 sm:px-6 md:py-10">{children}</div>
      </main>
      <footer className="mt-10 border-t-4 border-accent bg-brand-950 text-brand-100">
        <div className="mx-auto flex max-w-6xl flex-col gap-2 px-4 pt-8 pb-4 text-theme-sm sm:flex-row sm:justify-between sm:px-6">
          <span>{tFooter("rights", { year: new Date().getFullYear() })}</span>
          <span>{tFooter("help")}</span>
        </div>
        <p className="mx-auto max-w-6xl px-4 pb-8 text-theme-xs text-brand-200 sm:px-6">
          {tFooter("terms")}
        </p>
      </footer>
    </div>
  );
}

function PortalHeader() {
  const t = useTranslations("nav");
  const tApp = useTranslations("app");
  const tHome = useTranslations("home");
  const { user } = useAuth();
  const pathname = usePathname();
  const [menuOpen, setMenuOpen] = useState(false);
  const [lastPath, setLastPath] = useState(pathname);
  if (lastPath !== pathname) {
    // Close the mobile menu after navigating
    setLastPath(pathname);
    setMenuOpen(false);
  }

  const signedIn = !!user;

  return (
    <header className="sticky top-0 z-9999 border-b border-gray-200 bg-canvas dark:border-gray-800 dark:bg-gray-900">
      <div className="bg-brand-950 text-brand-200 dark:border-b dark:border-gray-800">
        <div className="label-mono mx-auto flex max-w-6xl items-center justify-between gap-4 px-4 py-2 sm:px-6">
          <span className="hidden truncate sm:block">{tApp("org")}</span>
          <Link href="/verify" className="whitespace-nowrap text-brand-100 transition-colors hover:text-accent">
            {tHome("verifyAction")}
          </Link>
        </div>
      </div>
      <div className="mx-auto flex h-16 max-w-6xl items-center justify-between gap-2 px-4 sm:gap-4 sm:px-6">
        <Link href={signedIn ? "/applications" : "/"} aria-label={tApp("name")} className="shrink-0">
          <Image src="/images/logo/logo.svg" alt="" width={170} height={40} className="dark:hidden" priority />
          <Image src="/images/logo/logo-dark.svg" alt="" width={170} height={40} className="hidden dark:block" priority />
        </Link>

        {signedIn && (
          <nav aria-label={tApp("name")} className="hidden h-full items-stretch md:flex">
            {NAV.map((item) => {
              const active = pathname.startsWith(item.href);
              return (
                <Link
                  key={item.key}
                  href={item.href}
                  aria-current={active ? "page" : undefined}
                  className={cn(
                    "-mb-px flex items-center border-y-3 border-transparent px-4 text-sm font-medium transition-colors",
                    active
                      ? "border-b-accent text-brand-600 dark:text-brand-400"
                      : "text-gray-700 hover:bg-gray-100 hover:text-brand-600 dark:text-gray-300 dark:hover:bg-white/5",
                  )}
                >
                  <StepNumber n={item.step} active={active} />
                  {t(item.key)}
                </Link>
              );
            })}
          </nav>
        )}

        <div className="flex items-center gap-1 sm:gap-2">
          <span className="hidden sm:block">
            <ThemeToggleButton />
          </span>
          {signedIn ? (
            <>
              <NotificationsLink />
              <AccountMenu />
              <button
                type="button"
                onClick={() => setMenuOpen((o) => !o)}
                aria-expanded={menuOpen}
                aria-controls="mobile-nav"
                className="flex size-11 items-center justify-center rounded-lg border border-gray-200 text-gray-600 md:hidden dark:border-gray-800 dark:text-gray-300"
              >
                <span className="sr-only">{menuOpen ? t("closeMenu") : t("menu")}</span>
                <svg width="18" height="14" viewBox="0 0 16 12" fill="none" aria-hidden="true">
                  <path d="M1 1h14M1 6h14M1 11h14" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
                </svg>
              </button>
            </>
          ) : (
            <>
              <Link
                href="/signin"
                className="inline-flex rounded-lg px-1 py-2.5 text-sm font-medium whitespace-nowrap text-gray-700 hover:bg-gray-100 sm:px-4 dark:text-gray-300 dark:hover:bg-white/5"
              >
                {t("signIn")}
              </Link>
              <Link
                href="/register"
                className="inline-flex rounded-lg bg-brand-500 px-3 py-2.5 text-sm font-medium whitespace-nowrap text-white shadow-theme-xs hover:bg-brand-600 sm:px-4"
              >
                {t("createAccount")}
              </Link>
            </>
          )}
        </div>
      </div>

      {signedIn && menuOpen && (
        <nav id="mobile-nav" aria-label={tApp("name")} className="border-t border-gray-200 px-4 py-3 md:hidden dark:border-gray-800">
          <ul className="flex flex-col gap-1">
            {[...NAV, { key: "notifications", href: "/notifications" } as const].map((item) => (
              <li key={item.key}>
                <Link
                  href={item.href}
                  aria-current={pathname.startsWith(item.href) ? "page" : undefined}
                  className="flex items-center rounded-lg px-3 py-2.5 text-sm font-medium text-gray-700 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-white/5"
                >
                  {"step" in item && <StepNumber n={item.step} active={pathname.startsWith(item.href)} />}
                  {t(item.key)}
                </Link>
              </li>
            ))}
            <li className="flex items-center justify-between px-3 py-1.5 text-sm font-medium text-gray-700 sm:hidden dark:text-gray-300">
              {t("toggleTheme")}
              <ThemeToggleButton />
            </li>
          </ul>
        </nav>
      )}
    </header>
  );
}

function NotificationsLink() {
  const t = useTranslations("notifications");
  const { data } = useNotifications();
  const unread = num(data?.unreadCount);
  return (
    <Link
      href="/notifications"
      aria-label={unread ? `${t("open")} — ${t("unread", { count: unread })}` : t("open")}
      className="relative hidden size-11 items-center justify-center rounded-lg border border-gray-200 bg-white text-gray-500 hover:bg-gray-100 sm:flex dark:border-gray-800 dark:bg-gray-900 dark:text-gray-400 dark:hover:bg-gray-800"
    >
      {unread > 0 && (
        <span className="absolute -top-0.5 -right-0.5 flex min-w-4.5 items-center justify-center rounded-md bg-accent px-1 font-mono text-[10px] font-medium text-brand-950">
          {unread > 9 ? "9+" : unread}
        </span>
      )}
      <BellIcon aria-hidden="true" />
    </Link>
  );
}

function AccountMenu() {
  const t = useTranslations("nav");
  const { user, signOut } = useAuth();
  const [open, setOpen] = useState(false);
  if (!user) return null;
  return (
    <div className="relative">
      <button
        type="button"
        onClick={() => setOpen((o) => !o)}
        aria-expanded={open}
        aria-haspopup="menu"
        className="dropdown-toggle flex items-center gap-2 text-gray-700 dark:text-gray-300"
      >
        <span
          aria-hidden="true"
          className="flex size-11 items-center justify-center rounded-lg bg-brand-950 font-mono text-sm font-medium text-accent dark:bg-white/10"
        >
          {initials(user.displayName)}
        </span>
        <span className="sr-only">{user.displayName}</span>
        <ChevronDownIcon aria-hidden="true" className={cn("hidden size-5 text-gray-500 transition-transform sm:block", open && "rotate-180")} />
      </button>
      <Dropdown
        isOpen={open}
        onClose={() => setOpen(false)}
        className="absolute mt-3 w-64 rounded-2xl border border-gray-200 bg-white p-3 shadow-theme-lg ltr:right-0 rtl:left-0 dark:border-gray-800 dark:bg-gray-dark"
      >
        <div className="border-b border-gray-200 px-1 pb-3 dark:border-gray-800">
          <span className="block text-theme-sm font-medium text-gray-800 dark:text-gray-200">{user.displayName}</span>
          <span className="mt-0.5 block truncate text-theme-xs text-gray-500 dark:text-gray-400">{user.email}</span>
        </div>
        <button
          type="button"
          onClick={() => {
            setOpen(false);
            void signOut();
          }}
          className="mt-3 flex w-full items-center justify-center rounded-lg border border-gray-200 px-3 py-2 text-theme-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-800 dark:text-gray-300 dark:hover:bg-white/5"
        >
          {t("signOut")}
        </button>
      </Dropdown>
    </div>
  );
}
