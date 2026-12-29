"use client";

import { Card, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
import { StepTitle } from "@/components/common/StepTitle";
import { useToast } from "@/components/common/Toast";
import {
  ActivitiesSection,
  ApplicantSection,
  BusinessSection,
  fromApplication,
  PeopleSection,
  toRequest,
  validate,
  type ApplicationFormState,
  type Errors,
} from "@/components/portal/ApplicationForm";
import Button from "@/components/ui/button/Button";
import { useRouter } from "@/i18n/navigation";
import { ApiError, type Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { APPLICANT_EDITABLE } from "@/lib/domain";
import { useApplication, useApplicationActions } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { use, useEffect, useRef, useState } from "react";

const SECTIONS = ["applicant", "business", "activities", "people"] as const;

export default function ApplicationDetailsPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations("intake");
  const tCommon = useTranslations("common");
  const { data: app, isLoading, error, refetch } = useApplication(id);
  const back = { href: `/applications/${id}`, label: t("back") };

  if (isLoading) return <LoadingBlock rows={6} />;
  if (error || !app) {
    const missing = error instanceof ApiError && (error.status === 404 || error.status === 403);
    return (
      <>
        <PageHeader title={missing ? tCommon("notFound") : tCommon("errorTitle")} back={{ ...back, href: "/applications" }} />
        {!missing && (
          <Card>
            <ErrorState error={error} onRetry={() => refetch()} />
          </Card>
        )}
      </>
    );
  }
  if (app.caseType !== "NewRegistration" || !APPLICANT_EDITABLE.includes(app.status)) {
    return <PageHeader title={app.legalName} description={t("locked")} back={back} />;
  }
  return <DetailsForm key={app.id} app={app} />;
}

function DetailsForm({ app }: { app: Schemas["CaseDetailDto"] }) {
  const t = useTranslations("intake");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const router = useRouter();
  const { user } = useAuth();
  const { updateApplication } = useApplicationActions(app.id);
  const [form, setForm] = useState<ApplicationFormState>(() => {
    const loaded = fromApplication(app);
    // First time: start from the account, which is usually the person applying
    return app.application.applicant
      ? loaded
      : { ...loaded, applicant: { ...loaded.applicant, fullName: user?.displayName ?? "", email: user?.email ?? "" } };
  });
  const [errors, setErrors] = useState<Errors>({});
  const [changed, setChanged] = useState(false);
  const top = useRef<HTMLDivElement>(null);
  const back = `/applications/${app.id}`;

  // A long form: warn before the browser throws it away
  useEffect(() => {
    if (!changed) return;
    const warn = (e: BeforeUnloadEvent) => e.preventDefault();
    window.addEventListener("beforeunload", warn);
    return () => window.removeEventListener("beforeunload", warn);
  }, [changed]);

  const save = async () => {
    const all = SECTIONS.reduce<Errors>(
      (acc, s) => ({ ...acc, ...validate(s, form, (k, v) => t(`errors.${k}`, v)) }),
      {},
    );
    setErrors(all);
    if (Object.keys(all).length > 0) {
      top.current?.scrollIntoView({ behavior: "smooth", block: "start" });
      return;
    }
    try {
      await updateApplication.mutateAsync(toRequest(form));
      toast.success(t("saved"));
      setChanged(false);
      router.push(back);
    } catch (e) {
      toast.error(e);
    }
  };

  const props = {
    value: form,
    onChange: (next: ApplicationFormState) => {
      setChanged(true);
      setForm(next);
    },
    errors,
  };
  const failing = SECTIONS.filter((s) => Object.keys(validate(s, form, (k) => k)).length > 0);

  return (
    <div ref={top} className="scroll-mt-32">
      <PageHeader
        title={t("title")}
        description={`${app.legalName} · ${app.caseReference}`}
        back={{ href: back, label: t("back") }}
      />
      {Object.keys(errors).length > 0 && failing.length > 0 && (
        <p role="alert" className="mb-6 border-s-4 border-error-500 bg-error-50 px-4 py-3 text-sm text-gray-800 dark:bg-error-500/10 dark:text-white/90">
          {t("fix", { sections: failing.map((s) => t(`${s}.title`)).join(", ") })}
        </p>
      )}
      <div className="space-y-6">
        <Card title={<StepTitle step={1}>{t("applicant.title")}</StepTitle>} description={t("applicant.help")}>
          <ApplicantSection {...props} />
        </Card>
        <Card title={<StepTitle step={2}>{t("business.title")}</StepTitle>}>
          <BusinessSection {...props} />
        </Card>
        <Card title={<StepTitle step={3}>{t("activities.title")}</StepTitle>} description={t("activities.help")}>
          <ActivitiesSection {...props} />
        </Card>
        <Card title={<StepTitle step={4}>{t("people.title")}</StepTitle>} description={t("people.help")}>
          <PeopleSection {...props} />
        </Card>
        <div className="flex flex-wrap justify-end gap-2">
          <Button variant="outline" onClick={() => router.push(back)}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={save} loading={updateApplication.isPending}>
            {t("save")}
          </Button>
        </div>
      </div>
    </div>
  );
}
