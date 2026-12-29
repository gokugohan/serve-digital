"use client";

import { Card, EmptyState, LoadingBlock, PageHeader } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { SelectField } from "@/components/form/Field";
import { BusinessTypeChoice } from "@/components/portal/BusinessTypeChoice";
import Button from "@/components/ui/button/Button";
import { Link, useRouter } from "@/i18n/navigation";
import { formatDate } from "@/lib/format";
import { useMyNames, useStartApplication } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useSearchParams } from "next/navigation";
import { Suspense, useState } from "react";

export default function StartApplicationPage() {
  return (
    <Suspense>
      <StartApplication />
    </Suspense>
  );
}

/** A registration starts from a business name SERVE has approved (a valid name certificate). */
function StartApplication() {
  const t = useTranslations("start");
  const tApps = useTranslations("applications");
  const toast = useToast();
  const router = useRouter();
  const start = useStartApplication();
  const { data: names, isLoading } = useMyNames();
  const certificates = (names?.items ?? []).filter((r) => r.state === "Valid");
  const requested = useSearchParams().get("name") ?? "";
  const [legalName, setLegalName] = useState(requested);
  const [businessType, setBusinessType] = useState("");
  const chosen = certificates.some((c) => c.name === legalName) ? legalName : (certificates[0]?.name ?? "");

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const created = await start.mutateAsync({ legalName: chosen, businessType });
      toast.success(t("created"));
      router.push(`/applications/${created.id}/edit`);
    } catch (err) {
      toast.error(err);
    }
  };

  const header = <PageHeader title={t("title")} description={t("lead")} back={{ href: "/applications", label: tApps("title") }} />;

  if (isLoading) {
    return (
      <>
        {header}
        <LoadingBlock rows={3} />
      </>
    );
  }

  if (certificates.length === 0) {
    return (
      <>
        {header}
        <Card className="max-w-2xl">
          <EmptyState
            message={t("needName")}
            action={
              <Link
                href="/names"
                className="inline-flex h-11 items-center rounded-lg bg-brand-500 px-5 text-sm font-medium text-white hover:bg-brand-600"
              >
                {t("reserveName")}
              </Link>
            }
          />
        </Card>
      </>
    );
  }

  return (
    <>
      {header}
      <Card className="max-w-2xl">
        <form onSubmit={submit} className="space-y-6">
          <SelectField
            label={t("name")}
            hint={t("nameHint")}
            value={chosen}
            onChange={setLegalName}
            options={certificates.map((c) => ({
              value: c.name,
              label: `${c.name} · ${c.certificateNumber} · ${t("validUntil", { date: c.expiresAtUtc ? formatDate(c.expiresAtUtc) : "" })}`,
            }))}
          />
          <BusinessTypeChoice value={businessType} onChange={setBusinessType} legend={t("type")} note={t("typeNote")} />
          <Button type="submit" loading={start.isPending} disabled={!chosen || !businessType}>
            {t("submit")}
          </Button>
        </form>
      </Card>
    </>
  );
}
