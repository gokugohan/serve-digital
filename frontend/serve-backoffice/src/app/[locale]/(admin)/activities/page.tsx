"use client";

import { ClassificationTree, classesOf } from "@/components/classification/ClassificationTree";
import { Card, Dialog, EmptyState, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { SelectField, TextField } from "@/components/form/Field";
import Badge from "@/components/ui/badge/Badge";
import Button from "@/components/ui/button/Button";
import { useAuth } from "@/lib/auth";
import { useActivityActions, useClassification, type Activity } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

/** Mirrors ActivityRiskLevel (Ministry of Commerce and Industry risk classes; provisional). */
const RISK_LEVELS = ["Unclassified", "Low", "Medium", "High"] as const;

/**
 * The Classificação das Atividades Económicas de Timor-Leste (Decree-Law 83/2022), browsed the way the
 * decree lists it. Codes and names belong to the decree; administrators add licensing guidance or retire a class.
 */
export default function ActivitiesPage() {
  const t = useTranslations("activities");
  const tCommon = useTranslations("common");
  const { can } = useAuth();
  const toast = useToast();
  const actions = useActivityActions();

  const [showRetired, setShowRetired] = useState(false);
  const { data, isLoading, error, refetch } = useClassification(showRetired);
  const [editing, setEditing] = useState<Activity | null>(null);
  const [retiring, setRetiring] = useState<Activity | null>(null);

  if (!can("manageActivities")) {
    return (
      <Card>
        <EmptyState message={tCommon("noPermission")} />
      </Card>
    );
  }

  const sections = data ?? [];
  const divisions = sections.flatMap((s) => s.divisions);

  const setStatus = async (activity: Activity) => {
    try {
      if (activity.isActive) {
        await actions.retire.mutateAsync(activity.id);
        toast.success(t("retired"));
      } else {
        await actions.reactivate.mutateAsync(activity.id);
        toast.success(t("reactivated"));
      }
    } catch (e) {
      toast.error(e);
    }
  };

  const classActions = (a: Activity) => (
    <>
      {a.requiresSectorLicence && (
        <Badge size="sm" color="warning">
          {a.licensingAuthority ?? t("licenceRequired")}
        </Badge>
      )}
      {a.riskLevel !== "Unclassified" && (
        <Badge size="sm" color="light">
          {t(`risk.${a.riskLevel}`)}
        </Badge>
      )}
      {!a.isActive && (
        <Badge size="sm" color="light">
          {t("statusRetired")}
        </Badge>
      )}
      <Button size="sm" variant="outline" onClick={() => setEditing(a)}>
        {t("editLicensing")}
      </Button>
      <Button size="sm" variant="ghost" onClick={() => setRetiring(a)}>
        {a.isActive ? t("retire") : t("reactivate")}
      </Button>
    </>
  );

  return (
    <>
      <PageHeader title={t("title")} description={t("subtitle")} />
      <Card>
        <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
          <p className="text-theme-xs text-gray-500">
            {t("summary", {
              sections: sections.length,
              divisions: divisions.length,
              groups: divisions.reduce((n, d) => n + d.groups.length, 0),
              classes: classesOf(sections).length,
            })}
          </p>
          <label className="flex items-center gap-2 text-sm text-gray-700 dark:text-gray-300">
            <input
              type="checkbox"
              checked={showRetired}
              onChange={(e) => setShowRetired(e.target.checked)}
              className="size-4 rounded accent-brand-500"
            />
            {t("showRetired")}
          </label>
        </div>

        {isLoading ? (
          <LoadingBlock rows={6} />
        ) : error ? (
          <ErrorState error={error} onRetry={() => refetch()} />
        ) : (
          <ClassificationTree sections={sections} renderActions={classActions} />
        )}
      </Card>

      {editing && <LicensingDialog activity={editing} onClose={() => setEditing(null)} />}

      {retiring && (
        <Dialog
          open
          onClose={() => setRetiring(null)}
          title={retiring.isActive ? t("retireConfirmTitle") : t("reactivateConfirmTitle")}
          description={retiring.isActive ? t("retireConfirmBody", { name: retiring.name }) : undefined}
          footer={
            <>
              <Button variant="outline" onClick={() => setRetiring(null)}>
                {tCommon("cancel")}
              </Button>
              <Button
                onClick={async () => {
                  await setStatus(retiring);
                  setRetiring(null);
                }}
                loading={actions.retire.isPending || actions.reactivate.isPending}
              >
                {retiring.isActive ? t("retire") : t("reactivate")}
              </Button>
            </>
          }
        />
      )}
    </>
  );
}

function LicensingDialog({ activity, onClose }: { activity: Activity; onClose: () => void }) {
  const t = useTranslations("activities");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const actions = useActivityActions();
  const [licence, setLicence] = useState(activity.requiresSectorLicence);
  const [authority, setAuthority] = useState(activity.licensingAuthority ?? "");
  const [risk, setRisk] = useState(activity.riskLevel);

  const save = async () => {
    try {
      await actions.update.mutateAsync({
        id: activity.id,
        body: {
          requiresSectorLicence: licence,
          licensingAuthority: licence ? authority.trim() || null : null,
          riskLevel: risk,
        },
      });
      toast.success(t("updated"));
      onClose();
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={t("dialog.editTitle")}
      description={`${activity.code} — ${activity.name}`}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={save} loading={actions.update.isPending}>
            {t("dialog.save")}
          </Button>
        </>
      }
    >
      <label className="flex items-center gap-2 text-sm text-gray-700 dark:text-gray-300">
        <input type="checkbox" checked={licence} onChange={(e) => setLicence(e.target.checked)} className="size-4 accent-brand-500" />
        {t("dialog.licence")}
      </label>
      {licence && (
        <TextField
          label={t("dialog.authority")}
          placeholder={t("dialog.authorityPlaceholder")}
          optional
          maxLength={200}
          value={authority}
          onChange={setAuthority}
        />
      )}
      <SelectField
        label={t("dialog.risk")}
        hint={t("dialog.riskHint")}
        value={risk}
        onChange={setRisk}
        options={RISK_LEVELS.map((r) => ({ value: r, label: r === "Unclassified" ? t("risk.unclassified") : t(`risk.${r}`) }))}
      />
    </Dialog>
  );
}
