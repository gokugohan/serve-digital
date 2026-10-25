"use client";

import { Card, PageHeader } from "@/components/common/Page";
import DocumentsPanel from "@/components/documents/DocumentsPanel";
import { useTranslations } from "next-intl";

export default function DocumentsPage() {
  const t = useTranslations("documents");
  return (
    <>
      <PageHeader title={t("title")} description={t("subtitle")} />
      <Card bodyClassName="p-0">
        <DocumentsPanel standalone pageSize={20} />
      </Card>
    </>
  );
}
