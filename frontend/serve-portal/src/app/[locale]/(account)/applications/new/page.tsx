"use client";

import { Card, PageHeader } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { TextField } from "@/components/form/Field";
import { BusinessTypeChoice } from "@/components/portal/BusinessTypeChoice";
import Button from "@/components/ui/button/Button";
import { useRouter } from "@/i18n/navigation";
import { useStartApplication } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

export default function StartApplicationPage() {
  const t = useTranslations("start");
  const tApps = useTranslations("applications");
  const toast = useToast();
  const router = useRouter();
  const start = useStartApplication();
  const [legalName, setLegalName] = useState("");
  const [businessType, setBusinessType] = useState("");

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const created = await start.mutateAsync({ legalName: legalName.trim(), businessType });
      toast.success(t("created"));
      router.push(`/applications/${created.id}`);
    } catch (err) {
      toast.error(err);
    }
  };

  return (
    <>
      <PageHeader title={t("title")} description={t("lead")} back={{ href: "/applications", label: tApps("title") }} />
      <Card className="max-w-2xl">
        <form onSubmit={submit} className="space-y-6">
          <TextField
            label={t("name")}
            hint={t("nameHint")}
            maxLength={200}
            required
            value={legalName}
            onChange={setLegalName}
          />
          <BusinessTypeChoice value={businessType} onChange={setBusinessType} legend={t("type")} note={t("typeNote")} />
          <Button type="submit" loading={start.isPending} disabled={!legalName.trim() || !businessType}>
            {t("submit")}
          </Button>
        </form>
      </Card>
    </>
  );
}
