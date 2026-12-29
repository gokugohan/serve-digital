"use client";

import { Card, DetailList, Dialog, EmptyState, ErrorState, LoadingBlock, PageHeader, RecordStatusBadge } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { ActivityPicker } from "@/components/form/ActivityPicker";
import { TextAreaField, TextField } from "@/components/form/Field";
import { BusinessTypeChoice } from "@/components/portal/BusinessTypeChoice";
import Button from "@/components/ui/button/Button";
import { Link, useRouter } from "@/i18n/navigation";
import type { Schemas } from "@/lib/api/client";
import { CHANGEABLE_RECORD_STATUSES } from "@/lib/domain";
import { formatDate } from "@/lib/format";
import { useActivityCatalog, useBusinessChanges, useMyBusinesses, useMyNames, useProcessSettings } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

type Business = Schemas["MyBusinessDto"];

export default function MyBusinessesPage() {
  const t = useTranslations("businesses");
  const { data, isLoading, error, refetch } = useMyBusinesses();
  const [renewing, setRenewing] = useState<Business | null>(null);
  const [amending, setAmending] = useState<Business | null>(null);
  const [adding, setAdding] = useState<Business | null>(null);

  return (
    <>
      <PageHeader title={t("title")} description={t("lead")} />
      {isLoading ? (
        <LoadingBlock rows={3} />
      ) : error ? (
        <Card>
          <ErrorState error={error} onRetry={() => refetch()} />
        </Card>
      ) : !data?.length ? (
        <Card>
          <EmptyState message={t("empty")} />
        </Card>
      ) : (
        <ul className="grid gap-4">
          {data.map((b) => (
            <li key={b.id}>
              <BusinessCard
                business={b}
                onRenew={() => setRenewing(b)}
                onAmend={() => setAmending(b)}
                onAddActivity={() => setAdding(b)}
              />
            </li>
          ))}
        </ul>
      )}
      {renewing && <RenewDialog business={renewing} onClose={() => setRenewing(null)} />}
      {amending && <AmendDialog business={amending} onClose={() => setAmending(null)} />}
      {adding && <AddActivityDialog business={adding} onClose={() => setAdding(null)} />}
    </>
  );
}

function BusinessCard({
  business: b,
  onRenew,
  onAmend,
  onAddActivity,
}: {
  business: Business;
  onRenew: () => void;
  onAmend: () => void;
  onAddActivity: () => void;
}) {
  const t = useTranslations("businesses");
  const tBiz = useTranslations("businessType");
  const changeable = CHANGEABLE_RECORD_STATUSES.includes(b.status);

  return (
    <Card
      title={
        <span className="flex flex-wrap items-center gap-3">
          {b.legalName}
          <RecordStatusBadge status={b.status} />
        </span>
      }
    >
      <DetailList
        items={[
          { label: t("number"), value: b.businessNumber ?? t("numberPending") },
          { label: t("type"), value: tBiz.has(b.businessType) ? tBiz(b.businessType) : b.businessType },
          { label: t("registered"), value: formatDate(b.createdAtUtc) },
          { label: t("expires"), value: b.expirationDateUtc ? formatDate(b.expirationDateUtc) : t("noExpiry") },
        ]}
      />
      <div className="mt-5 border-t border-gray-100 pt-4 dark:border-gray-800">
        {b.hasOpenApplication ? (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t("openApplication")}</p>
        ) : changeable ? (
          <div className="flex flex-wrap gap-2">
            <Button variant="outline" onClick={onRenew}>
              {t("renew")}
            </Button>
            <Button variant="outline" onClick={onAmend}>
              {t("amend")}
            </Button>
            <Button variant="outline" onClick={onAddActivity}>
              {t("addActivity")}
            </Button>
          </div>
        ) : b.status === "Draft" ? (
          <p className="text-sm text-gray-700 dark:text-gray-300">{t("collectCertificate")}</p>
        ) : (
          <p className="text-sm text-gray-500 dark:text-gray-400">{t("notChangeable")}</p>
        )}
      </div>
    </Card>
  );
}

function RenewDialog({ business, onClose }: { business: Business; onClose: () => void }) {
  const t = useTranslations("businesses");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const router = useRouter();
  const { renew } = useBusinessChanges();
  const [notes, setNotes] = useState("");

  const submit = async () => {
    try {
      const created = await renew.mutateAsync({ businessRecordId: business.id, notes: notes.trim() || null });
      toast.success(t("created"));
      router.push(`/applications/${created.id}`);
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={t("renewTitle")}
      description={t("renewBody", { name: business.legalName })}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={submit} loading={renew.isPending}>
            {tCommon("continue")}
          </Button>
        </>
      }
    >
      <TextAreaField label={t("renewNotes")} optional rows={3} maxLength={1000} value={notes} onChange={setNotes} />
    </Dialog>
  );
}

function AmendDialog({ business, onClose }: { business: Business; onClose: () => void }) {
  const t = useTranslations("businesses");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const router = useRouter();
  const { amend } = useBusinessChanges();
  const [legalName, setLegalName] = useState(business.legalName);
  const [businessType, setBusinessType] = useState(business.businessType);
  const [changeReason, setChangeReason] = useState("");
  const { data: rules } = useProcessSettings();
  const { data: names } = useMyNames();
  const certificates = (names?.items ?? []).filter((r) => r.state === "Valid");

  const submit = async () => {
    try {
      const created = await amend.mutateAsync({
        businessRecordId: business.id,
        legalName: legalName.trim(),
        businessType,
        changeReason: changeReason.trim(),
      });
      toast.success(t("created"));
      router.push(`/applications/${created.id}`);
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={t("amendTitle")}
      description={t("amendBody", { name: business.legalName })}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={submit} loading={amend.isPending} disabled={!legalName.trim() || !changeReason.trim()}>
            {tCommon("continue")}
          </Button>
        </>
      }
    >
      <TextField label={t("newName")} maxLength={200} value={legalName} onChange={setLegalName} />
      {rules?.requireNameCertificateForNameChange && (
        <div className="space-y-2 text-sm text-gray-600 dark:text-gray-300">
          <p>
            {t("nameNeedsCertificate")}{" "}
            <Link href="/names" className="font-medium text-brand-600 hover:underline dark:text-brand-400">
              {t("reserveName")}
            </Link>
          </p>
          {certificates.length > 0 && (
            <div className="flex flex-wrap gap-2">
              {certificates.map((c) => (
                <Button key={c.id} size="sm" variant="outline" onClick={() => setLegalName(c.name)}>
                  {t("useName", { name: c.name })}
                </Button>
              ))}
            </div>
          )}
        </div>
      )}
      <BusinessTypeChoice value={businessType} onChange={setBusinessType} legend={t("newType")} />
      <TextAreaField label={t("reason")} rows={3} maxLength={2000} value={changeReason} onChange={setChangeReason} />
    </Dialog>
  );
}

function AddActivityDialog({ business, onClose }: { business: Business; onClose: () => void }) {
  const t = useTranslations("businesses");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const router = useRouter();
  const { addActivities } = useBusinessChanges();
  const { data: catalog } = useActivityCatalog();
  const [selected, setSelected] = useState<string[]>([""]);
  const [notes, setNotes] = useState("");
  const chosen = selected.filter(Boolean);
  const byId = new Map((catalog ?? []).map((a) => [a.id, a]));

  const submit = async () => {
    try {
      const created = await addActivities.mutateAsync({
        businessRecordId: business.id,
        activities: [...new Set(chosen)].map((economicActivityId) => ({ economicActivityId, isPrimary: false })),
        notes: notes.trim() || null,
      });
      toast.success(t("created"));
      router.push(`/applications/${created.id}`);
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title={t("addActivityTitle")}
      description={t("addActivityBody", { name: business.legalName })}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={submit} loading={addActivities.isPending} disabled={chosen.length === 0}>
            {tCommon("continue")}
          </Button>
        </>
      }
    >
      {selected.map((value, i) => {
        const entry = byId.get(value);
        return (
          <div key={i}>
            <ActivityPicker
              label={t("activity", { n: i + 1 })}
              placeholder={t("chooseActivity")}
              value={value}
              onChange={(v) => setSelected(selected.map((s, j) => (j === i ? v : s)))}
            />
            {entry?.requiresSectorLicence && (
              <p className="mt-2 rounded-lg bg-warning-50 px-3 py-2 text-theme-xs text-warning-700 dark:bg-warning-500/10 dark:text-warning-500">
                {entry.licensingAuthority ? t("licence", { authority: entry.licensingAuthority }) : t("licenceUnknown")}
              </p>
            )}
          </div>
        );
      })}
      {selected.length < 5 && (
        <Button size="sm" variant="outline" onClick={() => setSelected([...selected, ""])}>
          {t("anotherActivity")}
        </Button>
      )}
      <TextAreaField label={t("activityNotes")} optional rows={2} maxLength={2000} value={notes} onChange={setNotes} />
    </Dialog>
  );
}
