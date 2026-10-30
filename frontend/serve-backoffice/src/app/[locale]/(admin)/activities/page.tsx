"use client";

import { DataTable, type Column } from "@/components/common/DataTable";
import { Card, Dialog, EmptyState, ErrorState, LoadingBlock, PageHeader } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { TextField } from "@/components/form/Field";
import Badge from "@/components/ui/badge/Badge";
import Button from "@/components/ui/button/Button";
import { useAuth } from "@/lib/auth";
import { useActivities, useActivityActions, type Activity } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

export default function ActivitiesPage() {
  const t = useTranslations("activities");
  const tCommon = useTranslations("common");
  const { can } = useAuth();
  const toast = useToast();
  const actions = useActivityActions();

  const [showRetired, setShowRetired] = useState(false);
  const { data, isLoading, error, refetch } = useActivities(showRetired);
  const [editing, setEditing] = useState<Activity | "new" | null>(null);
  const [retiring, setRetiring] = useState<Activity | null>(null);

  if (!can("manageActivities")) {
    return (
      <Card>
        <EmptyState message={tCommon("noPermission")} />
      </Card>
    );
  }

  const rows = data ?? [];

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

  const columns: Column<Activity>[] = [
    {
      key: "code",
      header: t("col.code"),
      cell: (a) => <span className="font-mono text-theme-xs text-gray-500">{a.code}</span>,
    },
    { key: "name", header: t("col.name"), cell: (a) => a.name },
    {
      key: "status",
      header: t("col.status"),
      cell: (a) => (
        <Badge size="sm" color={a.isActive ? "success" : "light"}>
          {a.isActive ? t("statusActive") : t("statusRetired")}
        </Badge>
      ),
    },
    {
      key: "actions",
      header: <span className="sr-only">{tCommon("actions")}</span>,
      className: "text-end",
      cell: (a) => (
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="outline" onClick={() => setEditing(a)}>
            {tCommon("edit")}
          </Button>
          <Button size="sm" variant="ghost" onClick={() => setRetiring(a)}>
            {a.isActive ? t("retire") : t("reactivate")}
          </Button>
        </div>
      ),
    },
  ];

  return (
    <>
      <PageHeader
        title={t("title")}
        description={t("subtitle")}
        actions={<Button onClick={() => setEditing("new")}>{t("add")}</Button>}
      />
      <Card bodyClassName="p-0">
        <div className="flex items-center justify-between gap-3 border-b border-gray-100 p-4 dark:border-gray-800">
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
          <div className="p-5">
            <LoadingBlock rows={5} />
          </div>
        ) : error ? (
          <ErrorState error={error} onRetry={() => refetch()} />
        ) : rows.length === 0 ? (
          <EmptyState message={t("empty")} />
        ) : (
          <DataTable caption={t("title")} columns={columns} rows={rows} rowKey={(a) => a.id} />
        )}
      </Card>

      {editing && (
        <ActivityDialog
          activity={editing === "new" ? null : editing}
          onClose={() => setEditing(null)}
          onSaved={() => setEditing(null)}
        />
      )}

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

function ActivityDialog({
  activity,
  onClose,
  onSaved,
}: {
  activity: Activity | null;
  onClose: () => void;
  onSaved: () => void;
}) {
  const t = useTranslations("activities");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const actions = useActivityActions();
  const [code, setCode] = useState(activity?.code ?? "");
  const [name, setName] = useState(activity?.name ?? "");

  const save = async () => {
    try {
      if (activity) {
        await actions.update.mutateAsync({ id: activity.id, body: { code: code.trim(), name: name.trim() } });
        toast.success(t("updated"));
      } else {
        await actions.create.mutateAsync({ code: code.trim(), name: name.trim() });
        toast.success(t("created"));
      }
      onSaved();
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={activity ? t("dialog.editTitle") : t("dialog.addTitle")}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={save} loading={actions.create.isPending || actions.update.isPending} disabled={!code.trim() || !name.trim()}>
            {t("dialog.save")}
          </Button>
        </>
      }
    >
      <TextField label={t("dialog.code")} hint={t("dialog.codeHint")} maxLength={20} value={code} onChange={setCode} />
      <TextField
        label={t("dialog.name")}
        placeholder={t("dialog.namePlaceholder")}
        maxLength={500}
        value={name}
        onChange={setName}
      />
    </Dialog>
  );
}
