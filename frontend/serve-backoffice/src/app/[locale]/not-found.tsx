"use client";

import GridShape from "@/components/common/GridShape";
import { Link } from "@/i18n/navigation";
import { useTranslations } from "next-intl";
import Image from "next/image";

export default function NotFound() {
  const t = useTranslations("notFound");

  return (
    <main className="relative z-1 flex min-h-screen flex-col items-center justify-center overflow-hidden p-6">
      <GridShape />
      <div className="mx-auto w-full max-w-60.5 text-center sm:max-w-118">
        <h1 className="mb-8 text-title-md font-bold text-gray-800 dark:text-white/90">{t("title")}</h1>
        <Image src="/images/error/404.svg" alt="" className="dark:hidden" width={472} height={152} />
        <Image src="/images/error/404-dark.svg" alt="" className="hidden dark:block" width={472} height={152} />
        <p className="mt-10 mb-6 text-base text-gray-700 sm:text-lg dark:text-gray-400">{t("message")}</p>
        <Link
          href="/"
          className="inline-flex items-center justify-center rounded-lg border border-gray-300 bg-white px-5 py-3.5 text-sm font-medium text-gray-700 shadow-theme-xs hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-400 dark:hover:bg-white/3"
        >
          {t("home")}
        </Link>
      </div>
    </main>
  );
}
