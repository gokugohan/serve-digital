"use client";

import PortalShell from "@/components/layout/PortalShell";
import { NameCheck } from "@/components/portal/NameCheck";
import { Link, useRouter } from "@/i18n/navigation";
import { useAuth } from "@/lib/auth";
import { useTranslations } from "next-intl";
import { useEffect, useState } from "react";

const STEPS = ["one", "two", "three", "four"] as const;

export default function HomePage() {
  const t = useTranslations("home");
  const { user, isStaff } = useAuth();
  const router = useRouter();
  const [name, setName] = useState("");

  // Signed-in applicants go straight to their applications
  useEffect(() => {
    if (user && !isStaff) router.replace("/applications");
  }, [user, isStaff, router]);

  return (
    <PortalShell>
      <section className="rounded-3xl bg-brand-950 px-6 py-12 text-white sm:px-12 sm:py-16 dark:bg-white/5">
        <h1 className="max-w-2xl text-title-sm font-bold sm:text-title-md">{t("title")}</h1>
        <p className="mt-4 max-w-2xl text-base text-white/80 sm:text-lg">{t("lead")}</p>
        <div className="mt-8 flex flex-col gap-3 sm:flex-row">
          <Link
            href="/register"
            className="inline-flex h-12 items-center justify-center rounded-lg bg-white px-6 text-sm font-semibold text-brand-700 hover:bg-brand-50"
          >
            {t("start")}
          </Link>
          <Link
            href="/signin"
            className="inline-flex h-12 items-center justify-center rounded-lg px-6 text-sm font-semibold text-white ring-1 ring-white/40 ring-inset hover:bg-white/10"
          >
            {t("signIn")}
          </Link>
        </div>
      </section>

      <section
        aria-labelledby="name-check"
        className="mt-12 rounded-2xl border border-gray-200 bg-white p-6 sm:p-8 dark:border-gray-800 dark:bg-white/3"
      >
        <h2 id="name-check" className="text-xl font-semibold text-gray-800 dark:text-white/90">
          {t("nameCheckTitle")}
        </h2>
        <p className="mt-1 mb-5 max-w-2xl text-sm text-gray-500 dark:text-gray-400">{t("nameCheckBody")}</p>
        <div className="max-w-xl">
          <NameCheck
            value={name}
            onChange={setName}
            action={() => (
              <Link href="/register" className="text-sm font-medium text-brand-600 hover:underline dark:text-brand-400">
                {t("nameCheckAction")} →
              </Link>
            )}
          />
        </div>
      </section>

      <section className="mt-6 flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-gray-200 bg-white px-6 py-5 dark:border-gray-800 dark:bg-white/3">
        <div>
          <h2 className="text-base font-semibold text-gray-800 dark:text-white/90">{t("verifyTitle")}</h2>
          <p className="mt-1 text-sm text-gray-500 dark:text-gray-400">{t("verifyBody")}</p>
        </div>
        <Link href="/verify" className="text-sm font-medium text-brand-600 hover:underline dark:text-brand-400">
          {t("verifyAction")} →
        </Link>
      </section>

      <section aria-labelledby="how-it-works" className="mt-12">
        <h2 id="how-it-works" className="text-xl font-semibold text-gray-800 dark:text-white/90">
          {t("stepsTitle")}
        </h2>
        <ol className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {STEPS.map((s, i) => (
            <li key={s} className="rounded-2xl border border-gray-200 bg-white p-5 dark:border-gray-800 dark:bg-white/3">
              <span
                aria-hidden="true"
                className="flex size-8 items-center justify-center rounded-full bg-brand-50 text-sm font-semibold text-brand-600 dark:bg-brand-500/15 dark:text-brand-400"
              >
                {i + 1}
              </span>
              <h3 className="mt-4 text-sm font-semibold text-gray-800 dark:text-white/90">{t(`steps.${s}.title`)}</h3>
              <p className="mt-1 text-sm text-gray-500 dark:text-gray-400">{t(`steps.${s}.body`)}</p>
            </li>
          ))}
        </ol>
      </section>

      <section className="mt-12 rounded-2xl border border-gray-200 bg-white p-6 dark:border-gray-800 dark:bg-white/3">
        <h2 className="text-base font-semibold text-gray-800 dark:text-white/90">{t("alsoTitle")}</h2>
        <p className="mt-1 text-sm text-gray-500 dark:text-gray-400">{t("alsoBody")}</p>
        <Link href="/signin" className="mt-3 inline-flex text-sm font-medium text-brand-600 hover:underline dark:text-brand-400">
          {t("alsoAction")} →
        </Link>
      </section>
    </PortalShell>
  );
}
