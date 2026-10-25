"use client";

import { DataTable, type Column } from "@/components/common/DataTable";
import { Dialog, EmptyState, ErrorState, LoadingBlock, Pagination, UserName } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { FieldShell, SelectField, TextAreaField, TextField } from "@/components/form/Field";
import Button from "@/components/ui/button/Button";
import { num, type Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { DOCUMENT_TYPES, UPLOADABLE_DOCUMENT_TYPES } from "@/lib/domain";
import { formatBytes, formatDate, formatDateTime } from "@/lib/format";
import { documentDownloadUrl, useDocument, useDocuments, useUploadDocument } from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

const MAX_BYTES = 10 * 1024 * 1024;
const ACCEPT = ".pdf,.png,.jpg,.jpeg,.docx,.txt,.csv";

type Props = {
  caseId?: string;
  businessRecordId?: string;
  /** Show the type filter and the free "attach to" field (the Documents page). */
  standalone?: boolean;
  pageSize?: number;
};

export default function DocumentsPanel({ caseId, businessRecordId, standalone = false, pageSize = 10 }: Props) {
  const t = useTranslations("documents");
  const tType = useTranslations("documentType");
  const tCommon = useTranslations("common");
  const { can } = useAuth();
  const [page, setPage] = useState(1);
  const [documentType, setDocumentType] = useState("");
  const [uploading, setUploading] = useState(false);
  const [detailId, setDetailId] = useState<string | null>(null);

  const { data, isLoading, error, refetch } = useDocuments({
    caseId,
    businessRecordId,
    documentType: documentType || undefined,
    page,
    pageSize,
  });
  const rows = data?.items ?? [];

  const columns: Column<Schemas["DocumentSummaryDto"]>[] = [
    {
      key: "title",
      header: t("col.title"),
      cell: (d) => (
        <button
          type="button"
          onClick={() => setDetailId(d.id)}
          className="text-start font-medium text-brand-600 hover:underline dark:text-brand-400"
        >
          {d.title}
          <span className="block text-theme-xs font-normal text-gray-500">{d.latestFileName ?? "—"}</span>
        </button>
      ),
    },
    { key: "type", header: t("col.type"), cell: (d) => (tType.has(d.documentType) ? tType(d.documentType) : d.documentType) },
    {
      key: "version",
      header: t("col.version"),
      hideBelow: "md",
      cell: (d) => t("version", { n: num(d.latestVersionNumber) }),
    },
    { key: "size", header: t("col.size"), hideBelow: "md", cell: (d) => formatBytes(d.latestFileSizeBytes) },
    { key: "added", header: t("col.added"), hideBelow: "sm", cell: (d) => formatDate(d.createdAtUtc) },
    {
      key: "download",
      header: <span className="sr-only">{tCommon("download")}</span>,
      className: "text-end",
      cell: (d) => (
        <a
          href={documentDownloadUrl(d.id)}
          className="inline-flex h-9 items-center rounded-lg px-3 text-theme-sm font-medium text-gray-600 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3"
          aria-label={`${tCommon("download")}: ${d.title}`}
        >
          ↓
        </a>
      ),
    },
  ];

  return (
    <div>
      <div className="flex flex-wrap items-end justify-between gap-3 px-5 pt-5">
        {standalone ? (
          <SelectField
            label={t("type")}
            className="w-full sm:w-72"
            value={documentType}
            onChange={(v) => {
              setDocumentType(v);
              setPage(1);
            }}
            placeholder={t("anyType")}
            options={DOCUMENT_TYPES.map((d) => ({ value: d, label: tType(d) }))}
          />
        ) : (
          <span />
        )}
        {can("manageApplications") && <Button onClick={() => setUploading(true)}>{t("upload")}</Button>}
      </div>

      <div className="mt-4">
        {isLoading ? (
          <div className="p-5">
            <LoadingBlock rows={3} />
          </div>
        ) : error ? (
          <ErrorState error={error} onRetry={() => refetch()} />
        ) : rows.length === 0 ? (
          <EmptyState message={t("empty")} />
        ) : (
          <DataTable caption={t("title")} columns={columns} rows={rows} rowKey={(d) => d.id} />
        )}
      </div>

      {data && <Pagination page={page} pageSize={pageSize} total={num(data.totalCount)} onPageChange={setPage} />}

      <UploadDialog
        open={uploading}
        onClose={() => setUploading(false)}
        caseId={caseId}
        businessRecordId={businessRecordId}
        allowAttach={standalone}
      />
      <DocumentDetails id={detailId} onClose={() => setDetailId(null)} />
    </div>
  );
}

function UploadDialog({
  open,
  onClose,
  caseId,
  businessRecordId,
  allowAttach,
}: {
  open: boolean;
  onClose: () => void;
  caseId?: string;
  businessRecordId?: string;
  allowAttach: boolean;
}) {
  const t = useTranslations("documents");
  const tType = useTranslations("documentType");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const upload = useUploadDocument();
  const [file, setFile] = useState<File | null>(null);
  const [title, setTitle] = useState("");
  const [documentType, setDocumentType] = useState<string>(UPLOADABLE_DOCUMENT_TYPES[0]);
  const [attachTo, setAttachTo] = useState("");
  const [description, setDescription] = useState("");

  const tooBig = !!file && file.size > MAX_BYTES;
  const attachId = attachTo.trim();
  const attachInvalid = !!attachId && !/^[0-9a-f-]{36}$/i.test(attachId);

  const reset = () => {
    setFile(null);
    setTitle("");
    setAttachTo("");
    setDescription("");
  };

  const submit = async () => {
    if (!file) return;
    try {
      await upload.mutateAsync({
        file,
        title: title.trim() || file.name,
        documentType,
        caseId: caseId ?? (attachId || undefined),
        businessRecordId,
        description: description.trim() || undefined,
      });
      toast.success(t("uploaded"));
      reset();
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
          <Button onClick={submit} loading={upload.isPending} disabled={!file || tooBig || attachInvalid}>
            {t("submit")}
          </Button>
        </>
      }
    >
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
      <SelectField
        label={t("type")}
        value={documentType}
        onChange={setDocumentType}
        options={UPLOADABLE_DOCUMENT_TYPES.map((d) => ({ value: d, label: tType(d) }))}
      />
      {allowAttach && (
        <TextField
          label={t("attachTo")}
          optional
          placeholder={t("attachToPlaceholder")}
          value={attachTo}
          onChange={setAttachTo}
          error={attachInvalid ? t("attachToInvalid") : null}
        />
      )}
      <TextAreaField
        label={t("description")}
        optional
        rows={2}
        maxLength={1000}
        value={description}
        onChange={setDescription}
      />
    </Dialog>
  );
}

function DocumentDetails({ id, onClose }: { id: string | null; onClose: () => void }) {
  const t = useTranslations("documents");
  const tType = useTranslations("documentType");
  const tCommon = useTranslations("common");
  const { data, isLoading } = useDocument(id);
  const [copied, setCopied] = useState<string | null>(null);

  const copy = async (value: string) => {
    await navigator.clipboard.writeText(value);
    setCopied(value);
    setTimeout(() => setCopied(null), 2000);
  };

  return (
    <Dialog
      open={!!id}
      onClose={onClose}
      title={data?.title ?? t("details")}
      description={data ? (tType.has(data.documentType) ? tType(data.documentType) : data.documentType) : undefined}
      footer={
        <Button variant="outline" onClick={onClose}>
          {tCommon("close")}
        </Button>
      }
    >
      {isLoading || !data ? (
        <LoadingBlock rows={2} />
      ) : (
        <>
          {data.description && <p className="text-sm text-gray-600 dark:text-gray-300">{data.description}</p>}
          <h3 className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("versions")}</h3>
          <ol className="space-y-3">
            {[...data.versions]
              .sort((a, b) => num(b.versionNumber) - num(a.versionNumber))
              .map((v) => (
                <li key={v.id} className="rounded-xl border border-gray-200 p-3 dark:border-gray-800">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <span className="text-sm font-medium text-gray-800 dark:text-white/90">
                      {t("version", { n: num(v.versionNumber) })} · {v.fileName}
                    </span>
                    <span className="text-theme-xs text-gray-500">{formatBytes(v.fileSizeBytes)}</span>
                  </div>
                  <p className="mt-1 text-theme-xs text-gray-500">
                    {t("uploadedAt", { date: formatDateTime(v.uploadedAtUtc) })} <UserName id={v.uploadedByUserId} />
                  </p>
                  <div className="mt-2 flex items-center gap-2">
                    <code className="min-w-0 flex-1 truncate rounded bg-gray-50 px-2 py-1 font-mono text-theme-xs text-gray-600 dark:bg-white/5 dark:text-gray-400" title={v.sha256Checksum}>
                      {v.sha256Checksum}
                    </code>
                    <Button size="sm" variant="ghost" onClick={() => copy(v.sha256Checksum)} aria-label={t("fingerprint")}>
                      {copied === v.sha256Checksum ? t("copied") : t("copy")}
                    </Button>
                  </div>
                </li>
              ))}
          </ol>
        </>
      )}
    </Dialog>
  );
}
