"use client";

import GridShape from "@/components/common/GridShape";
import ThemeTogglerTwo from "@/components/common/ThemeTogglerTwo";
import { Link, useRouter } from "@/i18n/navigation";
import { useAuth } from "@/lib/auth";
import { useTranslations } from "next-intl";
import Image from "next/image";
import { useEffect } from "react";

const HIGHLIGHTS = ["two", "three", "four"] as const;

/** Two-panel sign-in / create-account layout: form on one side, SERVE brand panel on the other. */
export default function AuthLayout({ children }: { children: React.ReactNode }) {
  const { user, isStaff } = useAuth();
  const router = useRouter();
  const t = useTranslations("app");
  const tHome = useTranslations("home");
  const tNav = useTranslations("nav");

  // Already signed in as an applicant: nothing to do here
  useEffect(() => {
    if (user && !isStaff) router.replace("/applications");
  }, [user, isStaff, router]);

  return (
    <div className="relative z-1 bg-white dark:bg-gray-900">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-999999 focus:rounded-lg focus:bg-white focus:px-4 focus:py-2 focus:shadow-theme-lg"
      >
        {tNav("skipToContent")}
      </a>
      <div className="flex min-h-screen w-full flex-col lg:flex-row">
        {/* Form side */}
        <div className="flex w-full flex-1 flex-col px-6 py-8 lg:w-1/2">
          <Link href="/" aria-label={t("name")} className="w-fit">
            <Image src="/images/logo/logo.svg" alt="" width={170} height={40} className="dark:hidden" priority />
            <Image src="/images/logo/logo-dark.svg" alt="" width={170} height={40} className="hidden dark:block" priority />
          </Link>
          <main id="main" className="flex flex-1 items-center justify-center py-10">
            {children}
          </main>
        </div>

        {/* Brand side (hidden on small screens) */}
        <div className="hidden w-full items-center bg-brand-950 lg:grid lg:w-1/2 dark:bg-white/5">
          <div className="relative z-1 flex items-center justify-center">
            <GridShape />
            <div className="flex max-w-sm flex-col items-center text-center">
              <Image src="/images/logo/auth-logo.svg" alt="" width={231} height={48} className="mb-4 h-auto" />
              <p className="text-gray-300 dark:text-white/70">{t("tagline")}</p>
              <ul className="mt-10 space-y-4 text-start">
                {HIGHLIGHTS.map((step) => (
                  <li key={step} className="flex gap-3">
                    <span
                      aria-hidden="true"
                      className="mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-full bg-white/10 text-theme-xs text-white"
                    >
                      ✓
                    </span>
                    <span>
                      <span className="block text-sm font-medium text-white">{tHome(`steps.${step}.title`)}</span>
                      <span className="block text-theme-sm text-gray-400">{tHome(`steps.${step}.body`)}</span>
                    </span>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        </div>
      </div>

      <div className="fixed end-6 bottom-6 z-50 hidden sm:block">
        <ThemeTogglerTwo />
      </div>
    </div>
  );
}
