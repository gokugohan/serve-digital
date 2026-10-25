"use client";

import { Dialog, EmptyState, ErrorState, LoadingBlock } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { FieldShell, SelectField, TextField } from "@/components/form/Field";
import Button from "@/components/ui/button/Button";
import { APPLICANT_DOCUMENT_TYPES } from "@/lib/domain";
import { formatBytes, formatDate } from "@/lib/format";
import { documentDownloadUrl, useApplicationDocuments, useUploadDocument } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

const MAX_BYTES = 10 * 1024 * 1024;
const ACCEPT = ".pdf,.png,.jpg,.jpeg,.docx,.txt,.csv";

export function ApplicationDocuments({ caseId, editable }: { caseId: string; editable: boolean }) {
  const t = useTranslations("application");
  const tType = useTranslations("documentType");
  const tCommon = useTranslations("common");
  const { data, isLoading, error, refetch } = useApplicationDocuments(caseId);
  const [uploading, setUploading] = useState(false);
  const docs = data?.items ?? [];

  return (
    <div>
      {isLoading ? (
        <div className="p-5">
          <LoadingBlock rows={2} />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={() => refetch()} />
      ) : docs.length === 0 ? (
        <EmptyState message={t("noDocuments")} />
      ) : (
        <ul className="divide-y divide-gray-100 dark:divide-gray-800">
          {docs.map((d) => (
            <li key={d.id} className="flex flex-wrap items-center justify-between gap-3 px-5 py-3.5">
              <div className="min-w-0">
                <p className="truncate text-sm font-medium text-gray-800 dark:text-white/90">{d.title}</p>
                <p className="text-theme-xs text-gray-500 dark:text-gray-400">
                  {tType.has(d.documentType) ? tType(d.documentType) : d.documentType} · {formatBytes(d.latestFileSizeBytes)} ·{" "}
                  {formatDate(d.createdAtUtc)}
                </p>
              </div>
              <a
                href={documentDownloadUrl(d.id)}
                aria-label={`${tCommon("download")}: ${d.title}`}
                className="inline-flex h-9 items-center rounded-lg px-3 text-theme-sm font-medium text-gray-600 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3"
              >
                {tCommon("download")}
              </a>
            </li>
          ))}
        </ul>
      )}

      {editable && (
        <div className="border-t border-gray-100 px-5 py-4 dark:border-gray-800">
          <Button variant="outline" onClick={() => setUploading(true)}>
            {t("upload")}
          </Button>
        </div>
      )}

      <UploadDialog caseId={caseId} open={uploading} onClose={() => setUploading(false)} />
    </div>
  );
}

function UploadDialog({
  caseId,
  open,
  onClose,
}: {
  caseId: string;
  open: boolean;
  onClose: () => void;
}) {
  const t = useTranslations("application");
  const tType = useTranslations("documentType");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const upload = useUploadDocument();
  const [file, setFile] = useState<File | null>(null);
  const [title, setTitle] = useState("");
  const [documentType, setDocumentType] = useState<string>(APPLICANT_DOCUMENT_TYPES[0]);
  const tooBig = !!file && file.size > MAX_BYTES;

  const submit = async () => {
    if (!file) return;
    try {
      await upload.mutateAsync({ caseId, file, title: title.trim() || file.name, documentType });
      toast.success(t("uploaded"));
      setFile(null);
      setTitle("");
      onClose();
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title={t("uploadTitle")}
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            {tCommon("cancel")}
          </Button>
          <Button onClick={submit} loading={upload.isPending} disabled={!file || tooBig}>
            {t("upload")}
          </Button>
        </>
      }
    >
      <SelectField
        label={t("docType")}
        value={documentType}
        onChange={setDocumentType}
        options={APPLICANT_DOCUMENT_TYPES.map((d) => ({ value: d, label: tType(d) }))}
      />
      <FieldShell label={t("file")} hint={t("fileHint")} error={tooBig ? t("fileTooBig") : null}>
        {({ id, describedBy }) => (
          <input
            id={id}
            type="file"
            accept={ACCEPT}
            aria-describedby={describedBy}
            onChange={(e) => setFile(e.target.files?.[0] ?? null)}
            className="block w-full cursor-pointer rounded-lg border border-gray-300 text-sm text-gray-600 file:me-4 file:cursor-pointer file:border-0 file:bg-gray-50 file:px-4 file:py-3 file:text-sm file:font-medium file:text-gray-700 dark:border-gray-700 dark:text-gray-400 dark:file:bg-white/5 dark:file:text-gray-300"
          />
        )}
      </FieldShell>
      <TextField
        label={t("docTitle")}
        optional
        maxLength={200}
        placeholder={t("docTitlePlaceholder")}
        value={title}
        onChange={setTitle}
      />
    </Dialog>
  );
}
