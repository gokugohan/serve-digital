"use client";

import { ErrorState, LoadingBlock } from "@/components/common/Page";
import Button from "@/components/ui/button/Button";
import { formatDate, formatDateTime } from "@/lib/format";
import { useApplication, useDocuments } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { use } from "react";

/** Printable receipt SERVE hands the applicant for a complete submission. Rendered without the app shell. */
export default function ReceiptPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations("receipt");
  const tApp = useTranslations("app");
  const tType = useTranslations("applicationType");
  const tBiz = useTranslations("businessType");
  const tDoc = useTranslations("documentType");
  const { data: app, isLoading, error, refetch } = useApplication(id);
  const { data: documents } = useDocuments({ caseId: id, pageSize: 100 });

  if (isLoading) return <main className="mx-auto max-w-2xl p-8"><LoadingBlock rows={6} /></main>;
  if (error || !app) return <main className="mx-auto max-w-2xl p-8"><ErrorState error={error} onRetry={() => refetch()} /></main>;
  if (!app.receiptNumber) return <main className="mx-auto max-w-2xl p-8 text-sm text-gray-600">{t("notIssued")}</main>;

  const applicant = app.application.applicant?.fullName;
  const rows: [string, string][] = [
    [t("receiptNumber"), app.receiptNumber],
    [t("reference"), app.caseReference],
    [t("type"), tType.has(app.caseType) ? tType(app.caseType) : app.caseType],
    [t("business"), app.legalName],
    [t("legalForm"), tBiz.has(app.businessType) ? tBiz(app.businessType) : app.businessType],
    ...(applicant ? [[t("applicant"), applicant] as [string, string]] : []),
    ...(app.nameCertificate ? [[t("nameCertificate"), app.nameCertificate.certificateNumber] as [string, string]] : []),
    [t("submitted"), formatDateTime(app.submittedAtUtc)],
    [t("collection"), formatDate(app.collectionDueAtUtc)],
  ];

  return (
    <main className="mx-auto max-w-2xl bg-white p-8 text-gray-900 print:p-0">
      <div className="mb-6 flex justify-end print:hidden">
        <Button onClick={() => window.print()}>{t("print")}</Button>
      </div>
      <header className="border-b border-gray-300 pb-4">
        <p className="text-sm font-semibold uppercase tracking-wide">{tApp("org")}</p>
        <h1 className="mt-2 text-2xl font-bold">{t("title")}</h1>
      </header>
      <dl className="mt-6 grid grid-cols-[12rem_1fr] gap-x-4 gap-y-2 text-sm">
        {rows.map(([label, value]) => (
          <div key={label} className="contents">
            <dt className="text-gray-500">{label}</dt>
            <dd className="font-medium">{value}</dd>
          </div>
        ))}
      </dl>
      {(documents?.items.length ?? 0) > 0 && (
        <section className="mt-6">
          <h2 className="text-sm font-semibold">{t("documents")}</h2>
          <ul className="mt-2 list-disc ps-5 text-sm">
            {documents!.items.map((d) => (
              <li key={d.id}>
                {tDoc.has(d.documentType) ? tDoc(d.documentType) : d.documentType} — {d.title}
              </li>
            ))}
          </ul>
        </section>
      )}
      <p className="mt-8 rounded-lg border border-gray-300 p-4 text-sm">{t("instructions")}</p>
    </main>
  );
}
