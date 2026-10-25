"use client";

import { Card, EmptyState } from "@/components/common/Page";
import { ApplicationSummary } from "@/components/intake/ApplicationForm";
import Alert from "@/components/ui/alert/Alert";
import Badge from "@/components/ui/badge/Badge";
import { Link, useRouter } from "@/i18n/navigation";
import type { Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import type { ApplicationInput } from "@/lib/queries";
import { useTranslations } from "next-intl";

/** The captured application: applicant, business, address, activities and people. */
export default function ApplicationDetailsCard({ application: app }: { application: Schemas["CaseDetailDto"] }) {
  const t = useTranslations("application.details");
  const { can } = useAuth();
  const router = useRouter();
  const d = app.application;
  const editable =
    can("manageApplications") &&
    app.caseType === "NewRegistration" &&
    (app.status === "Draft" || app.status === "ReturnedForCorrection");
  const captured = !!d.applicant || d.activities.length > 0 || d.people.length > 0 || !!d.address;

  // Shape the stored application like a request so the wizard's summary can render it
  const value: ApplicationInput = {
    legalName: app.legalName,
    businessType: app.businessType,
    applicant: d.applicant ?? {
      fullName: "",
      identificationType: "",
      identificationNumber: "",
      phoneNumber: null,
      email: null,
      capacity: "",
    },
    address: d.address ?? { municipality: "", administrativePost: null, suco: null, streetAddress: "" },
    activities: d.activities,
    people: d.people,
  };

  return (
    <Card
      title={t("title")}
      actions={
        <div className="flex flex-wrap items-center gap-2">
          <Badge size="sm" color={app.intakeChannel === "Counter" ? "primary" : "light"}>
            {app.intakeChannel === "Counter" ? t("channelCounter") : t("channelOnline")}
          </Badge>
          {editable && (
            <Link
              href={`/applications/${app.id}/edit`}
              className="inline-flex h-9 items-center rounded-lg px-3.5 text-theme-sm font-medium text-gray-700 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3"
            >
              {t("edit")}
            </Link>
          )}
        </div>
      }
    >
      {d.missing.length > 0 && (
        <div className="mb-5">
          <Alert variant="warning" title={t("incomplete")} message={t("incompleteHelp", { items: d.missing.join(", ") })} />
        </div>
      )}
      {captured ? (
        <ApplicationSummary value={value} onEdit={editable ? () => router.push(`/applications/${app.id}/edit`) : undefined} />
      ) : (
        <EmptyState message={t("none")} />
      )}
    </Card>
  );
}
