"use client";

import PortalShell from "@/components/layout/PortalShell";
import Alert from "@/components/ui/alert/Alert";
import Button from "@/components/ui/button/Button";
import { usePathname, useRouter } from "@/i18n/navigation";
import { useAuth } from "@/lib/auth";
import { useTranslations } from "next-intl";
import { useEffect } from "react";

/** Signed-in applicant area. Visitors are sent to sign in and brought back afterwards. */
export default function AccountLayout({ children }: { children: React.ReactNode }) {
  const { user, isLoading, isStaff, signOut } = useAuth();
  const router = useRouter();
  const pathname = usePathname();
  const t = useTranslations("auth");
  const tNav = useTranslations("nav");

  useEffect(() => {
    if (!isLoading && !user) router.replace(`/signin?next=${encodeURIComponent(pathname)}`);
  }, [isLoading, user, pathname, router]);

  if (isLoading || !user) {
    return (
      <div role="status" className="flex min-h-screen items-center justify-center gap-3 text-sm text-gray-500">
        <span className="size-5 animate-spin rounded-full border-2 border-brand-500 border-t-transparent" />
        {t("restoring")}
      </div>
    );
  }

  return (
    <PortalShell>
      {isStaff ? (
        <div className="mx-auto max-w-md space-y-4">
          <Alert variant="info" title={t("staffTitle")} message={t("staffMessage")} />
          <Button variant="outline" onClick={signOut}>
            {tNav("signOut")}
          </Button>
        </div>
      ) : (
        children
      )}
    </PortalShell>
  );
}
