"use client";

import { Card, ErrorState, LoadingBlock } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import Button from "@/components/ui/button/Button";
import { formatDateTime } from "@/lib/format";
import { documentDownloadUrl, useDocuments, useIssueCertificate } from "@/lib/queries";
import { useTranslations } from "next-intl";

const downloadClass =
  "inline-flex h-9 items-center rounded-lg px-3 text-theme-sm font-medium text-gray-600 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3";

/**
 * SERVE's certificates for a business: issue a registration certificate or an activity authorization
 * from the register as it stands, and download what was issued. Endorsements are issued from each
 * approved change application and listed here.
 */
export default function CertificatesPanel({
  recordId,
  issuable,
  canIssue,
}: {
  recordId: string;
  /** The business has a number and is pending collection (Draft) or Active. */
  issuable: boolean;
  canIssue: boolean;
}) {
  const t = useTranslations("record.certificates");
  const issue = useIssueCertificate();

  return (
    <div className="space-y-4">
      <p className="text-theme-sm text-gray-500 dark:text-gray-400">{issuable ? t("help") : t("unavailable")}</p>
      <IssuableCertificate
        recordId={recordId}
        documentType="RegistrationCertificate"
        kind="registration"
        mutation={issue.registration}
        canIssue={canIssue && issuable}
      />
      <IssuableCertificate
        recordId={recordId}
        documentType="ActivityAuthorization"
        kind="authorization"
        mutation={issue.authorization}
        canIssue={canIssue && issuable}
      />
      <Endorsements recordId={recordId} />
    </div>
  );
}

function IssuableCertificate({
  recordId,
  documentType,
  kind,
  mutation,
  canIssue,
}: {
  recordId: string;
  documentType: string;
  kind: "registration" | "authorization";
  mutation: ReturnType<typeof useIssueCertificate>["registration"];
  canIssue: boolean;
}) {
  const t = useTranslations("record.certificates");
  const toast = useToast();
  const { data, isLoading, error, refetch } = useDocuments({ businessRecordId: recordId, documentType, pageSize: 1 });
  const latest = data?.items[0];

  const issueCopy = async () => {
    try {
      await mutation.mutateAsync(recordId);
      toast.success(t(`${kind}.done`));
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Card title={t(`${kind}.title`)}>
      <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t(`${kind}.body`)}</p>
      <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
        {isLoading ? (
          <LoadingBlock rows={1} />
        ) : error ? (
          <ErrorState error={error} onRetry={() => refetch()} />
        ) : (
          <p className="text-sm text-gray-700 dark:text-gray-300">
            {latest ? t("latest", { date: formatDateTime(latest.createdAtUtc) }) : t("none")}
          </p>
        )}
        <div className="flex flex-wrap gap-2">
          {latest && (
            <a href={documentDownloadUrl(latest.id)} className={downloadClass}>
              {t("download")}
            </a>
          )}
          {canIssue && (
            <Button size="sm" onClick={issueCopy} loading={mutation.isPending}>
              {t(`${kind}.issue`)}
            </Button>
          )}
        </div>
      </div>
    </Card>
  );
}

function Endorsements({ recordId }: { recordId: string }) {
  const t = useTranslations("record.certificates");
  const { data, isLoading, error, refetch } = useDocuments({ businessRecordId: recordId, documentType: "Endorsement", pageSize: 50 });
  const items = data?.items ?? [];

  return (
    <Card title={t("endorsements.title")}>
      <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t("endorsements.body")}</p>
      <div className="mt-4">
        {isLoading ? (
          <LoadingBlock rows={2} />
        ) : error ? (
          <ErrorState error={error} onRetry={() => refetch()} />
        ) : items.length === 0 ? (
          <p className="text-sm text-gray-700 dark:text-gray-300">{t("noEndorsements")}</p>
        ) : (
          <ul className="divide-y divide-gray-100 dark:divide-gray-800">
            {items.map((d) => (
              <li key={d.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0">
                <div>
                  <p className="text-sm font-medium text-gray-800 dark:text-white/90">{d.title}</p>
                  <p className="text-theme-xs text-gray-500">{formatDateTime(d.createdAtUtc)}</p>
                </div>
                <a href={documentDownloadUrl(d.id)} className={downloadClass} aria-label={`${t("download")}: ${d.title}`}>
                  {t("download")}
                </a>
              </li>
            ))}
          </ul>
        )}
      </div>
    </Card>
  );
}
