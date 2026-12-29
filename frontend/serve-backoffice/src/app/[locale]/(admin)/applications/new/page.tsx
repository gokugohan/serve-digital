"use client";

import { Card, EmptyState, PageHeader } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import {
  ActivitiesSection,
  ApplicantSection,
  ApplicationSummary,
  BusinessSection,
  emptyForm,
  PeopleSection,
  toRequest,
  validate,
  type ApplicationFormState,
  type Errors,
  type Section,
} from "@/components/intake/ApplicationForm";
import Button from "@/components/ui/button/Button";
import { useWorkspace } from "@/context/WorkspaceContext";
import { useAuth } from "@/lib/auth";
import { useCaptureApplication } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import { useState } from "react";

const STEPS = ["applicant", "business", "activities", "people", "review"] as const;
type Step = (typeof STEPS)[number];

export default function NewRegistrationPage() {
  const t = useTranslations("intake");
  const tCommon = useTranslations("common");
  const { can } = useAuth();
  const { leaveTab } = useWorkspace();
  const toast = useToast();
  const capture = useCaptureApplication();
  const [form, setForm] = useState<ApplicationFormState>(emptyForm);
  const [step, setStep] = useState<Step>("applicant");
  const [errors, setErrors] = useState<Errors>({});
  const index = STEPS.indexOf(step);

  if (!can("manageApplications")) {
    return (
      <Card>
        <EmptyState message={tCommon("noPermission")} />
      </Card>
    );
  }

  const go = (next: Step) => {
    setErrors({});
    setStep(next);
    window.scrollTo({ top: 0 });
  };

  const goNext = () => {
    if (step !== "review") {
      const e = validate(step as Section, form, (k, v) => t(`errors.${k}`, v));
      setErrors(e);
      if (Object.keys(e).length > 0) return;
    }
    go(STEPS[index + 1]!);
  };

  const create = async () => {
    // Re-check every section in case the officer jumped back and changed something
    for (const s of ["applicant", "business", "activities", "people"] as const) {
      const e = validate(s, form, (k, v) => t(`errors.${k}`, v));
      if (Object.keys(e).length > 0) {
        setStep(s);
        setErrors(e);
        return;
      }
    }
    try {
      const created = await capture.mutateAsync(toRequest(form));
      toast.success(t("created"));
      // The form is finished with: closing its tab stops the same application being created twice
      leaveTab(`/applications/${created.id}`);
    } catch (err) {
      toast.error(err);
    }
  };

  const sectionProps = { value: form, onChange: setForm, errors };

  return (
    <>
      <PageHeader title={t("title")} description={t("subtitle")} back={{ href: "/applications", label: t("back") }} />

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-[14rem_minmax(0,1fr)]">
        <nav aria-label={t("title")} className="min-w-0">
          <ol className="flex gap-2 overflow-x-auto lg:flex-col">
            {STEPS.map((s, i) => {
              const done = i < index;
              const current = i === index;
              return (
                <li key={s} className="shrink-0">
                  <button
                    type="button"
                    disabled={i > index}
                    onClick={() => go(s)}
                    aria-current={current ? "step" : undefined}
                    className={cn(
                      "flex w-full items-center gap-3 rounded-lg px-3 py-2 text-start text-theme-sm transition disabled:cursor-default",
                      current
                        ? "bg-brand-50 font-semibold text-brand-600 dark:bg-brand-500/15 dark:text-brand-400"
                        : done
                          ? "text-gray-700 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-white/5"
                          : "text-gray-400",
                    )}
                  >
                    <span
                      aria-hidden="true"
                      className={cn(
                        "flex size-6 shrink-0 items-center justify-center rounded-md font-mono text-theme-xs font-semibold",
                        done ? "bg-brand-500 text-white" : current ? "border-2 border-brand-500" : "border border-gray-300 dark:border-gray-700",
                      )}
                    >
                      {done ? "✓" : i + 1}
                    </span>
                    {t(`steps.${s}`)}
                  </button>
                </li>
              );
            })}
          </ol>
        </nav>

        <Card
          title={step === "review" ? t("review.title") : t(`${step}.title`)}
          description={
            step === "review"
              ? t("review.help")
              : step === "applicant"
                ? t("applicant.help")
                : step === "activities"
                  ? t("activities.help")
                  : step === "people"
                    ? t("people.help")
                    : undefined
          }
          actions={<span className="text-theme-xs text-gray-400">{t("stepOf", { n: index + 1, total: STEPS.length })}</span>}
        >
          {step === "applicant" && <ApplicantSection {...sectionProps} />}
          {step === "business" && <BusinessSection {...sectionProps} />}
          {step === "activities" && <ActivitiesSection {...sectionProps} />}
          {step === "people" && <PeopleSection {...sectionProps} />}
          {step === "review" && (
            <ApplicationSummary
              value={{ ...toRequest(form), activities: form.activities.filter((a) => a.economicActivityId) }}
              onEdit={(s) => go(s)}
            />
          )}

          <div className="mt-8 flex flex-wrap justify-between gap-3 border-t border-gray-100 pt-5 dark:border-gray-800">
            <Button variant="outline" onClick={() => go(STEPS[index - 1]!)} disabled={index === 0}>
              {t("previous")}
            </Button>
            {step === "review" ? (
              <Button onClick={create} loading={capture.isPending}>
                {t("create")}
              </Button>
            ) : (
              <Button onClick={goNext}>{t("next")}</Button>
            )}
          </div>
        </Card>
      </div>
    </>
  );
}
