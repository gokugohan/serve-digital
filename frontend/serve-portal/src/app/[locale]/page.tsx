"use client";

import PortalShell from "@/components/layout/PortalShell";
import { NameCheck } from "@/components/portal/NameCheck";
import { Link, useRouter } from "@/i18n/navigation";
import { useAuth } from "@/lib/auth";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import { useEffect, useState } from "react";

const STEPS = ["one", "two", "three", "four"] as const;

/** Drafting-style corner marks around the framed name check. */
const FRAME_CORNERS = [
  "-top-1.5 -left-1.5 border-t-2 border-l-2",
  "-top-1.5 -right-1.5 border-t-2 border-r-2",
  "-bottom-1.5 -left-1.5 border-b-2 border-l-2",
  "-right-1.5 -bottom-1.5 border-r-2 border-b-2",
];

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
    <PortalShell
      hero={
        <section className="border-b border-gray-200 bg-plan dark:border-gray-800 dark:[--plan-line:rgba(255,255,255,0.04)]">
          <div className="mx-auto grid max-w-6xl items-center gap-10 px-4 py-12 sm:px-6 lg:grid-cols-2 lg:gap-16 lg:py-20">
            <div>
              <h1 className="max-w-[14ch] text-title-md font-semibold tracking-[-0.035em] text-gray-800 sm:text-title-lg lg:text-title-xl dark:text-white/90">
                {t("title")}
              </h1>
              <p className="mt-5 max-w-[46ch] text-lg text-gray-600 dark:text-gray-300">{t("lead")}</p>
              <div className="mt-8 flex flex-col gap-3 sm:flex-row">
                <Link
                  href="/register"
                  className="inline-flex h-12 items-center justify-center rounded-lg bg-accent px-6 text-sm font-semibold text-brand-950 transition-colors hover:bg-accent-hover"
                >
                  {t("start")}
                </Link>
                <Link
                  href="/signin"
                  className="inline-flex h-12 items-center justify-center rounded-lg px-6 text-sm font-semibold text-gray-800 ring-1 ring-gray-800 transition-colors ring-inset hover:bg-brand-950 hover:text-white dark:text-white/90 dark:ring-gray-400"
                >
                  {t("signIn")}
                </Link>
              </div>
            </div>

            {/* The name check is the first thing most visitors need, so it holds the framed spot */}
            <div className="relative border border-gray-200 bg-white p-6 sm:p-8 dark:border-gray-800 dark:bg-gray-dark">
              {FRAME_CORNERS.map((c) => (
                <i key={c} aria-hidden="true" className={cn("absolute size-3.5 border-gray-800 dark:border-gray-400", c)} />
              ))}
              <h2 id="name-check" className="text-xl font-semibold tracking-tight text-gray-800 dark:text-white/90">
                {t("nameCheckTitle")}
              </h2>
              <p className="mt-1 mb-5 text-sm text-gray-500 dark:text-gray-400">{t("nameCheckBody")}</p>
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
          </div>
        </section>
      }
    >
      <section aria-labelledby="how-it-works" className="mt-6">
        <h2
          id="how-it-works"
          className="border-b border-gray-800 pb-4 text-title-sm font-semibold tracking-tight text-gray-800 dark:border-gray-700 dark:text-white/90"
        >
          {t("stepsTitle")}
        </h2>
        <ol className="mt-8 grid gap-px border border-gray-200 bg-gray-200 sm:grid-cols-2 lg:grid-cols-4 dark:border-gray-800 dark:bg-gray-800">
          {STEPS.map((s, i) => (
            <li
              key={s}
              className="relative bg-white p-6 before:absolute before:-top-px before:-left-px before:h-[3px] before:w-9 before:bg-accent dark:bg-gray-900"
            >
              <span
                aria-hidden="true"
                className="flex size-9 items-center justify-center bg-brand-950 font-mono text-sm font-medium text-accent dark:bg-white/10"
              >
                {i + 1}
              </span>
              <h3 className="mt-5 text-base font-semibold text-gray-800 dark:text-white/90">{t(`steps.${s}.title`)}</h3>
              <p className="mt-1 text-sm text-gray-600 dark:text-gray-400">{t(`steps.${s}.body`)}</p>
            </li>
          ))}
        </ol>
      </section>

      <div className="mt-12 grid gap-6 md:grid-cols-2">
        {(
          [
            ["verifyTitle", "verifyBody", "verifyAction", "/verify"],
            ["alsoTitle", "alsoBody", "alsoAction", "/signin"],
          ] as const
        ).map(([title, body, action, href]) => (
          <section key={title} className="border-s-3 border-accent ps-6">
            <h2 className="text-xl font-semibold tracking-tight text-gray-800 dark:text-white/90">{t(title)}</h2>
            <p className="mt-2 text-sm text-gray-600 dark:text-gray-400">{t(body)}</p>
            <Link href={href} className="mt-3 inline-flex text-sm font-medium text-brand-600 hover:underline dark:text-brand-400">
              {t(action)} →
            </Link>
          </section>
        ))}
      </div>
    </PortalShell>
  );
}
