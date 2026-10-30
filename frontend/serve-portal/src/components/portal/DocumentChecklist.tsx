"use client";

import { LoadingBlock } from "@/components/common/Page";
import Badge from "@/components/ui/badge/Badge";
import { num } from "@/lib/api/client";
import { useDocumentChecklist } from "@/lib/queries";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";

/** The documents SERVE needs for the applicant's type of business, ticked off as they are uploaded. */
export function DocumentChecklist({ caseId, businessType }: { caseId: string; businessType: string }) {
  const t = useTranslations("application.checklist");
  const tType = useTranslations("documentType");
  const { data, isLoading } = useDocumentChecklist(caseId, businessType);

  if (isLoading) return <LoadingBlock rows={3} />;
  if (!data?.applies) return null;

  return (
    <div>
      <p className="mb-3 text-sm text-gray-600 dark:text-gray-300">
        {data.missingRequired.length === 0 ? t("complete") : t("missing", { count: data.missingRequired.length })}
      </p>
      <ul className="divide-y divide-gray-100 dark:divide-gray-800">
        {data.items.map((item) => {
          const onFile = num(item.provided) > 0;
          const required = item.level === "Required";
          return (
            <li key={item.documentType} className="flex flex-wrap items-center justify-between gap-2 py-2.5">
              <span className="flex items-center gap-2.5 text-sm text-gray-800 dark:text-white/90">
                <span
                  aria-hidden="true"
                  className={cn(
                    "flex size-5 shrink-0 items-center justify-center rounded-full text-theme-xs font-semibold",
                    onFile
                      ? "bg-success-500 text-white"
                      : required
                        ? "border-2 border-warning-500 text-warning-600"
                        : "border border-gray-300 dark:border-gray-700",
                  )}
                >
                  {onFile ? "✓" : ""}
                </span>
                {tType.has(item.documentType) ? tType(item.documentType) : item.documentType}
                <span className="sr-only">{onFile ? t("onFile") : t("notOnFile")}</span>
              </span>
              <Badge size="sm" color={required ? "primary" : "light"}>
                {required ? t("required") : t("ifApplicable")}
              </Badge>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
