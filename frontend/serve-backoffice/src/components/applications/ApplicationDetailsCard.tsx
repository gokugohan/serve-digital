"use client";

import { Card, EmptyState } from "@/components/common/Page";
import { ApplicationSummary, type ApplicationSummaryValue } from "@/components/intake/ApplicationForm";
import Alert from "@/components/ui/alert/Alert";
import Badge from "@/components/ui/badge/Badge";
import { Link, useRouter } from "@/i18n/navigation";
import type { Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { applicationFormUrl } from "@/lib/queries";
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

  if (app.caseType === "ActivityAddition") {
    return (
      <Card title={t("requestedActivities")}>
        <ul className="space-y-1 text-sm text-gray-800 dark:text-white/90">
          {d.activities.map((a) => (
            <li key={a.id}>
              <span className="font-mono text-theme-xs text-gray-500">{a.activityCode}</span> {a.description}
              {a.isPrimary && <span className="ms-2 text-theme-xs font-medium text-brand-600 dark:text-brand-400">{t("primary")}</span>}
            </li>
          ))}
        </ul>
      </Card>
    );
  }

  // Shape the stored application like a request so the wizard's summary can render it
  const value: ApplicationSummaryValue = {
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
    shareCapital: d.shareCapital,
    business: d.business,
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
          {can("manageApplications") && app.caseType === "NewRegistration" && (
            <a
              href={applicationFormUrl(app.id)}
              target="_blank"
              rel="noopener"
              className="inline-flex h-9 items-center rounded-lg px-3.5 text-theme-sm font-medium text-gray-700 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3"
            >
              {t("printForm")}
            </a>
          )}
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
