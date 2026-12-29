"use client";

import { Dialog } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { ActivityPicker } from "@/components/form/ActivityPicker";
import { TextAreaField } from "@/components/form/Field";
import { emptyForm, PeopleSection, toRequest, type Errors } from "@/components/intake/ApplicationForm";
import Button from "@/components/ui/button/Button";
import { useRouter } from "@/i18n/navigation";
import { useRecordActivities, useRecordRepresentatives, useRequestRegisterChange } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

/**
 * Requests a change to a registered business's activities, owners or representatives. It creates an
 * application, so the register only changes once a second officer approves it.
 */
export default function RegisterChangeDialog({
  recordId,
  businessType,
  onClose,
}: {
  recordId: string;
  businessType: string;
  onClose: () => void;
}) {
  const t = useTranslations("record.change");
  const tPeople = useTranslations("personRole");
  const tErrors = useTranslations("intake.errors");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const router = useRouter();
  const { data: activities } = useRecordActivities(recordId);
  const { data: people } = useRecordRepresentatives(recordId);
  const request = useRequestRegisterChange();
  const [ending, setEnding] = useState<string[]>([]);
  const [removing, setRemoving] = useState<string[]>([]);
  const [adding, setAdding] = useState<{ id: string; primary: boolean }[]>([]);
  // Reuses the counter form's people fields; only `people` of this state is sent
  const [form, setForm] = useState(() => ({ ...emptyForm(), businessType }));
  const [reason, setReason] = useState("");
  const [errors, setErrors] = useState<Errors>({});

  const current = (activities ?? []).filter((a) => a.isActive);
  const currentPeople = (people ?? []).filter((p) => p.isActive);
  const newActivities = adding.filter((a) => a.id);
  const newPeople = toRequest(form).people;
  const nothing = ending.length + removing.length + newActivities.length + newPeople.length === 0;
  // Mirrors CreateRegisterChangeCaseHandler
  const noActivityLeft = ending.length > 0 && current.length - ending.length + newActivities.length === 0;
  const nobodyLeft = removing.length > 0 && currentPeople.length - removing.length + newPeople.length === 0;

  const submit = async () => {
    const found: Errors = {};
    form.people.forEach((p, i) => {
      if (!p.fullName.trim()) found[`people.${i}.fullName`] = tErrors("required");
      if (!p.identificationNumber.trim()) found[`people.${i}.identificationNumber`] = tErrors("required");
    });
    newPeople.forEach((p, i) => {
      if (p.capitalContribution != null && !(Number(p.capitalContribution) > 0))
        found[`people.${i}.capitalContribution`] = tErrors("amount");
    });
    setErrors(found);
    if (Object.keys(found).length > 0) return;
    try {
      const created = await request.mutateAsync({
        businessRecordId: recordId,
        changeReason: reason.trim(),
        addActivities: newActivities.map((a) => ({ economicActivityId: a.id, isPrimary: a.primary })),
        endActivityIds: ending,
        addPeople: newPeople,
        removeRepresentativeIds: removing,
      });
      toast.success(t("created"));
      onClose();
      router.push(`/applications/${created.id}`);
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={t("title")}
      description={t("help")}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button
            onClick={submit}
            loading={request.isPending}
            disabled={nothing || noActivityLeft || nobodyLeft || !reason.trim()}
          >
            {t("submit")}
          </Button>
        </>
      }
    >
      <TickList
        legend={t("endActivities")}
        empty={t("noActivities")}
        items={current.map((a) => ({ id: a.id, label: `${a.activityCode} ${a.description}` }))}
        selected={ending}
        onChange={setEnding}
      />
      {noActivityLeft && <Problem>{t("keepActivity")}</Problem>}
      {adding.map((a, i) => (
        <div key={i} className="space-y-2">
          <ActivityPicker
            label={t("newActivity")}
            placeholder={t("chooseActivity")}
            value={a.id}
            onChange={(id) => setAdding(adding.map((x, j) => (j === i ? { ...x, id } : x)))}
          />
          <div className="flex flex-wrap items-center justify-between gap-2">
            <label className="flex items-center gap-2 text-sm text-gray-700 dark:text-gray-300">
              <input
                type="checkbox"
                checked={a.primary}
                // Only one activity can be the primary one
                onChange={(e) => setAdding(adding.map((x, j) => ({ ...x, primary: j === i && e.target.checked })))}
                className="size-4 accent-brand-500"
              />
              {t("primary")}
            </label>
            <Button size="sm" variant="ghost" onClick={() => setAdding(adding.filter((_, j) => j !== i))}>
              {t("drop")}
            </Button>
          </div>
        </div>
      ))}
      <Button size="sm" variant="outline" onClick={() => setAdding([...adding, { id: "", primary: false }])}>
        {t("addActivity")}
      </Button>

      <TickList
        legend={t("removePeople")}
        empty={t("noPeople")}
        items={currentPeople.map((p) => ({
          id: p.id,
          label: `${p.fullName} · ${tPeople.has(p.role) ? tPeople(p.role) : p.role}`,
        }))}
        selected={removing}
        onChange={setRemoving}
      />
      {nobodyLeft && <Problem>{t("keepPerson")}</Problem>}
      <PeopleSection value={form} onChange={setForm} errors={errors} />

      <TextAreaField label={t("reason")} rows={3} maxLength={2000} value={reason} onChange={setReason} />
    </Dialog>
  );
}

function Problem({ children }: { children: React.ReactNode }) {
  return (
    <p role="alert" className="text-sm text-error-600 dark:text-error-400">
      {children}
    </p>
  );
}

function TickList({
  legend,
  empty,
  items,
  selected,
  onChange,
}: {
  legend: string;
  empty: string;
  items: { id: string; label: string }[];
  selected: string[];
  onChange: (ids: string[]) => void;
}) {
  return (
    <fieldset>
      <legend className="mb-1.5 text-sm font-medium text-gray-700 dark:text-gray-400">{legend}</legend>
      {items.length === 0 ? (
        <p className="text-sm text-gray-500 dark:text-gray-400">{empty}</p>
      ) : (
        <ul className="space-y-2">
          {items.map((item) => (
            <li key={item.id}>
              <label className="flex items-start gap-2 text-sm text-gray-800 dark:text-white/90">
                <input
                  type="checkbox"
                  checked={selected.includes(item.id)}
                  onChange={(e) =>
                    onChange(e.target.checked ? [...selected, item.id] : selected.filter((id) => id !== item.id))
                  }
                  className="mt-0.5 size-4 shrink-0 accent-brand-500"
                />
                {item.label}
              </label>
            </li>
          ))}
        </ul>
      )}
    </fieldset>
  );
}
