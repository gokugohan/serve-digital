"use client";

import { UserName } from "@/components/common/Page";
import type { Schemas } from "@/lib/api/client";
import { formatDateTime } from "@/lib/format";
import { useTranslations } from "next-intl";
import type { ReactNode } from "react";

type Application = Schemas["CaseDetailDto"];
type Entry = { id: string; at: string; actorId: string | null; title: ReactNode; body?: ReactNode };

/** One chronological timeline built from every record attached to an application. */
export default function History({ application }: { application: Application }) {
  const t = useTranslations("application.history");
  const tStatus = useTranslations("applicationStatus");
  const tOutcome = useTranslations("application");
  const status = (s: string) => (s ? (tStatus.has(s) ? tStatus(s) : s) : "—");

  const entries: Entry[] = [
    ...application.statusHistory.map((h) => ({
      id: h.id,
      at: h.changedAtUtc,
      actorId: h.changedByUserId,
      title: h.fromStatus ? t("statusChange", { from: status(h.fromStatus), to: status(h.toStatus) }) : t("created"),
      body: h.reason,
    })),
    ...application.assignments.map((a) => ({
      id: a.id,
      at: a.assignedAtUtc,
      actorId: a.assignedByUserId,
      title: (
        <>
          {t("assignment")} <UserName id={a.assignedToUserId} />
        </>
      ),
      body: a.notes,
    })),
    ...application.completenessReviews.map((r) => ({
      id: r.id,
      at: r.reviewedAtUtc,
      actorId: r.reviewerUserId,
      title: t("completeness", { outcome: tOutcome(`completenessOutcome.${r.outcome}`) }),
      body: r.notes,
    })),
    ...application.correctionRequests.map((c) => ({
      id: c.id,
      at: c.requestedAtUtc,
      actorId: c.requestedByUserId,
      title: t("correction"),
      body: (
        <>
          <p>{c.instructions}</p>
          <ul className="mt-1 list-disc ps-5">
            {c.items.map((i) => (
              <li key={i.id}>
                <span className="font-medium">{i.fieldOrDocument}:</span> {i.description}
              </li>
            ))}
          </ul>
        </>
      ),
    })),
    ...application.reviews.map((r) => ({
      id: r.id,
      at: r.reviewedAtUtc,
      actorId: r.reviewerUserId,
      title: t("review"),
      body: (
        <>
          <p className="whitespace-pre-line">{r.findings}</p>
          {r.recommendation && <p className="mt-1 italic">{r.recommendation}</p>}
        </>
      ),
    })),
    ...application.decisions.map((d) => ({
      id: d.id,
      at: d.decidedAtUtc,
      actorId: d.decisionMakerUserId,
      title: t("decision", { outcome: tOutcome(`decisionOutcome.${d.outcome}`) }),
      body: d.reasons,
    })),
  ].sort((a, b) => b.at.localeCompare(a.at));

  if (entries.length === 0) return <p className="text-sm text-gray-500">{t("empty")}</p>;

  return (
    <ol className="relative space-y-6 border-s border-gray-200 ps-6 dark:border-gray-800">
      {entries.map((e) => (
        <li key={e.id} className="relative">
          <span
            aria-hidden="true"
            className="absolute -start-[1.95rem] top-1 size-3 rounded-full border-2 border-white bg-brand-500 dark:border-gray-900"
          />
          <p className="text-sm font-medium text-gray-800 dark:text-white/90">{e.title}</p>
          <p className="mt-0.5 text-theme-xs text-gray-500 dark:text-gray-400">
            <UserName id={e.actorId} /> · <time dateTime={e.at}>{formatDateTime(e.at)}</time>
          </p>
          {e.body && <div className="mt-2 text-theme-sm text-gray-600 dark:text-gray-300">{e.body}</div>}
        </li>
      ))}
    </ol>
  );
}
