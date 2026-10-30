"use client";

import { Dialog } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { TextField } from "@/components/form/Field";
import Badge from "@/components/ui/badge/Badge";
import Button from "@/components/ui/button/Button";
import { NAME_STATE_COLOR } from "@/lib/domain";
import { useNameActions, useNameCheck } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

export function NameStateBadge({ state }: { state: string }) {
  const t = useTranslations("names.state");
  return (
    <Badge size="sm" color={NAME_STATE_COLOR[state] ?? "light"}>
      {t.has(state) ? t(state) : state}
    </Badge>
  );
}

/** Live public name check: whether the name is free and which existing names resemble it. */
export function NameAvailability({ name }: { name: string }) {
  const t = useTranslations("names.check");
  const tKind = useTranslations("names.kind");
  const { data, isFetching } = useNameCheck(name);
  if (name.trim().length < 3 || (!data && isFetching) || !data) return null;

  return (
    <div role="status" className="mt-2 text-theme-xs">
      <p className={data.available ? "text-success-600 dark:text-success-500" : "text-error-600 dark:text-error-400"}>
        {data.available ? t("available") : t("taken")}
      </p>
      {data.matches.length > 0 && (
        <ul className="mt-1 space-y-0.5 text-gray-500 dark:text-gray-400">
          {data.matches.slice(0, 5).map((m) => (
            <li key={`${m.kind}-${m.name}`}>
              {m.name} · {tKind.has(m.kind) ? tKind(m.kind) : m.kind}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

/** Officer at the counter checks the name and issues the certificate in one step. */
export function IssueNameDialog({
  open,
  onClose,
  initialName = "",
  initialHolder = "",
}: {
  open: boolean;
  onClose: () => void;
  initialName?: string;
  initialHolder?: string;
}) {
  const t = useTranslations("names.issue");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { request } = useNameActions();
  const [name, setName] = useState(initialName);
  const [holder, setHolder] = useState(initialHolder);

  const issue = async () => {
    try {
      const issued = await request.mutateAsync({ name: name.trim(), holderName: holder.trim() || null, approveNow: true });
      toast.success(t("issued", { number: issued.certificateNumber ?? "" }));
      onClose();
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title={t("title")}
      description={t("help")}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={issue} loading={request.isPending} disabled={name.trim().length < 2}>
            {t("submit")}
          </Button>
        </>
      }
    >
      <div>
        <TextField label={t("name")} maxLength={200} value={name} onChange={setName} />
        <NameAvailability name={name} />
      </div>
      <TextField label={t("holder")} hint={t("holderHint")} optional maxLength={200} value={holder} onChange={setHolder} />
    </Dialog>
  );
}
