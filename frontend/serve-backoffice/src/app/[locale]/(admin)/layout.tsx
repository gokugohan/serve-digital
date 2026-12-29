"use client";

import SignInScreen from "@/components/auth/SignInScreen";
import { useSidebar } from "@/context/SidebarContext";
import { WorkspaceProvider } from "@/context/WorkspaceContext";
import AppHeader from "@/layout/AppHeader";
import AppSidebar from "@/layout/AppSidebar";
import TabStrip from "@/layout/TabStrip";
import WorkspacePages from "@/layout/WorkspacePages";
import Backdrop from "@/layout/Backdrop";
import { useAuth } from "@/lib/auth";
import { useTranslations } from "next-intl";
import type React from "react";

export default function AdminLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  const { user, isLoading, isStaff } = useAuth();
  const { isExpanded, isHovered, isMobileOpen } = useSidebar();
  const t = useTranslations("auth");
  const tNav = useTranslations("nav");

  if (isLoading) {
    return (
      <div
        role="status"
        className="flex min-h-screen items-center justify-center gap-3 text-sm text-gray-500"
      >
        <span className="size-5 animate-spin rounded-full border-2 border-brand-500 border-t-transparent" />
        {t("restoring")}
      </div>
    );
  }

  // Signed out, or signed in as an applicant: the back office is staff-only
  if (!user || !isStaff)
    return <SignInScreen applicantSignedIn={!!user && !isStaff} />;

  const mainContentMargin = isMobileOpen
    ? "ml-0"
    : isExpanded || isHovered
      ? "xl:ms-72.5"
      : "xl:ms-22.5";

  return (
    <WorkspaceProvider>
      <div className="min-h-screen xl:flex">
        <a
          href="#main"
          className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-999999 focus:rounded-lg focus:bg-white focus:px-4 focus:py-2 focus:shadow-theme-lg"
        >
          {tNav("skipToContent")}
        </a>
        <AppSidebar />
        <Backdrop />
        <div
          className={`min-w-0 flex-1 transition-all duration-300 ease-in-out ${mainContentMargin}`}
        >
          <div className="sticky top-0 z-9999">
            <AppHeader />
            <TabStrip />
          </div>
          <main
            id="main"
            className="mx-auto max-w-(--breakpoint-2xl) p-4 md:p-6"
          >
            <WorkspacePages>{children}</WorkspacePages>
          </main>
        </div>
      </div>
    </WorkspaceProvider>
  );
}
