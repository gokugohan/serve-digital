"use client";

import { Card, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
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
} from "@/components/intake/ApplicationForm";
import Button from "@/components/ui/button/Button";
import { useRouter } from "@/i18n/navigation";
import type { Schemas } from "@/lib/api/client";
import { useApplication, useApplicationActions } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { use, useState } from "react";

export default function EditApplicationPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const tCommon = useTranslations("common");
  const { data: app, isLoading, error, refetch } = useApplication(id);

  if (isLoading) return <LoadingBlock rows={6} />;
  if (error || !app) {
    return (
      <Card>
        <ErrorState error={error ?? tCommon("notFound")} onRetry={() => refetch()} />
      </Card>
    );
  }
  // Keyed so the form re-initialises if the application changes underneath
  return <EditForm key={app.updatedAtUtc} app={app} />;
}

function EditForm({ app }: { app: Schemas["CaseDetailDto"] }) {
  const t = useTranslations("intake");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const router = useRouter();
  const { updateApplication } = useApplicationActions(app.id);
  const [form, setForm] = useState<ApplicationFormState>(() => fromApplication(app));
  const [errors, setErrors] = useState<Errors>({});
  const back = `/applications/${app.id}`;

  const save = async () => {
    const all = (["applicant", "business", "activities", "people"] as const).reduce<Errors>(
      (acc, s) => ({ ...acc, ...validate(s, form, (k, v) => t(`errors.${k}`, v)) }),
      {},
    );
    setErrors(all);
    if (Object.keys(all).length > 0) {
      window.scrollTo({ top: 0, behavior: "smooth" });
      return;
    }
    try {
      await updateApplication.mutateAsync(toRequest(form));
      toast.success(t("edit.saved"));
      router.push(back);
    } catch (e) {
      toast.error(e);
    }
  };

  const props = { value: form, onChange: setForm, errors };

  return (
    <>
      <PageHeader
        title={t("edit.title")}
        description={`${app.legalName} · ${app.caseReference}`}
        back={{ href: back, label: app.caseReference }}
      />
      <div className="space-y-6">
        <Card title={t("applicant.title")} description={t("applicant.help")}>
          <ApplicantSection {...props} />
        </Card>
        <Card title={t("business.title")}>
          <BusinessSection {...props} />
        </Card>
        <Card title={t("activities.title")} description={t("activities.help")}>
          <ActivitiesSection {...props} />
        </Card>
        <Card title={t("people.title")} description={t("people.help")}>
          <PeopleSection {...props} />
        </Card>
        <div className="flex flex-wrap justify-end gap-2">
          <Button variant="outline" onClick={() => router.push(back)}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={save} loading={updateApplication.isPending}>
            {t("edit.save")}
          </Button>
        </div>
      </div>
    </>
  );
}
