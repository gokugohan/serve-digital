"use client";

import { Card, Dialog } from "@/components/common/Page";
import { useToast } from "@/components/common/Toast";
import { ChoiceGroup, SelectField, TextAreaField, TextField } from "@/components/form/Field";
import Button from "@/components/ui/button/Button";
import { Link } from "@/i18n/navigation";
import { num, type Schemas } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { formatDate } from "@/lib/format";
import {
  useApplicationActions,
  useDocumentChecklist,
  useDocuments,
  useFeeSchedule,
  useIssueCertificate,
  useIssueFeeReceipt,
  useUserDirectory,
} from "@/lib/queries";
import { useTranslations } from "next-intl";
import { useState } from "react";

type Application = Schemas["CaseDetailDto"];

const FINAL = ["Approved", "Rejected", "Closed"];
/** Changes SERVE records as an averbamento (mirrors IssueCertificateHandler). */
const ENDORSED_CASE_TYPES = ["Amendment", "ActivityAddition", "Renewal", "RegisterChange"];

/**
 * The workflow steps available for an application. Each step appears only in the
 * statuses where the backend accepts it, and only for roles allowed to perform it.
 */
export default function ActionPanel({ application }: { application: Application }) {
  const t = useTranslations("application");
  const { can, user } = useAuth();
  const s = application.status;

  // Separation of duties (mirrors RegistrationCase.RecordDecision): whoever reviewed the
  // application, or started it, cannot also decide it
  const ownWork =
    !!user &&
    (application.reviews.some((r) => r.reviewerUserId === user.userId) ||
      application.applicantId === user.userId);

  const canSubmit = can("manageApplications") && (s === "Draft" || s === "ReturnedForCorrection");
  const canAssign = can("assignApplications") && !FINAL.includes(s);
  const canCompleteness = can("manageApplications") && (s === "Submitted" || s === "CompletenessCheck");
  const canReview = can("manageApplications") && s === "InReview";
  const canCorrect = can("manageApplications") && ["Submitted", "CompletenessCheck", "InReview"].includes(s);
  const canDecide = can("recordDecisions") && s === "AwaitingDecision" && !ownWork;
  const canCertificate = can("manageApplications") && s !== "Draft";
  const approved = s === "Approved" || (s === "Closed" && application.decisions.some((d) => d.outcome === "Approved"));
  // Approved changes are endorsed on the registration; a new registration's certificate is issued from the business
  const canEndorse =
    can("manageApplications") && approved && ENDORSED_CASE_TYPES.includes(application.caseType) && !!application.businessRecordId;
  const registrationIssued = approved && application.caseType === "NewRegistration" && !!application.businessRecordId;

  const canReceipt = can("manageApplications") && s !== "Draft";
  const roleBlocked = s === "AwaitingDecision" && !can("recordDecisions");
  const dutyBlocked = s === "AwaitingDecision" && can("recordDecisions") && ownWork;
  const nothing =
    !canSubmit && !canAssign && !canCompleteness && !canReview && !canCorrect && !canDecide && !canEndorse && !registrationIssued && !canReceipt;

  return (
    <div className="space-y-6">
      {nothing && (
        <p className="rounded-xl border border-dashed border-gray-300 p-5 text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
          {dutyBlocked ? t("noActionsOwnWork") : roleBlocked ? t("noActionsRole") : t("noActions")}
        </p>
      )}
      {!nothing && dutyBlocked && (
        <p className="rounded-xl border border-dashed border-gray-300 p-5 text-sm text-gray-500 dark:border-gray-700 dark:text-gray-400">
          {t("noActionsOwnWork")}
        </p>
      )}
      {canSubmit && <SubmitStep application={application} />}
      {canCompleteness && <CompletenessStep application={application} />}
      {canReview && <ReviewStep application={application} />}
      {canDecide && <DecisionStep application={application} />}
      {canCorrect && <CorrectionStep application={application} />}
      {canAssign && <AssignStep application={application} />}
      {canEndorse && <EndorsementStep application={application} />}
      {registrationIssued && <RegistrationCertificateStep businessRecordId={application.businessRecordId!} />}
      {canReceipt && <FeeReceiptStep application={application} />}
      {canCertificate && <CertificateStep application={application} />}
    </div>
  );
}

function StepCard({ title, help, children }: { title: string; help: string; children: React.ReactNode }) {
  return (
    <Card title={title} description={help}>
      <div className="space-y-4">{children}</div>
    </Card>
  );
}

function SubmitStep({ application }: { application: Application }) {
  const t = useTranslations("application.submit");
  const tDetails = useTranslations("application.details");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const tType = useTranslations("documentType");
  const { submit } = useApplicationActions(application.id);
  const { data: documents } = useDocuments({ caseId: application.id, pageSize: 1 });
  const { data: checklist } = useDocumentChecklist(application.id);
  const [confirming, setConfirming] = useState(false);
  const missing = application.application.missing;
  const docCount = num(documents?.totalCount);
  const missingDocs = checklist?.applies ? checklist.missingRequired : [];
  // Mirrors SubmitCaseHandler: a new registration needs SERVE's required documents on file, anything else at least one
  const docsBlock = !checklist || (checklist.applies ? missingDocs.length > 0 : docCount === 0);
  // Mirrors SubmitCaseHandler: a new registration, or a change of name, needs a valid name certificate (CAF)
  const certificate = application.nameCertificate;
  const needsCertificate = application.nameCertificateRequired && !certificate;
  const resubmit = application.status === "ReturnedForCorrection";

  const run = async () => {
    try {
      await submit.mutateAsync();
      toast.success(t("done"));
      setConfirming(false);
    } catch (e) {
      setConfirming(false);
      toast.error(e);
    }
  };

  return (
    <StepCard title={t("title")} help={resubmit ? t("helpResubmit") : t("help")}>
      <ul className="space-y-2 text-sm">
        {(application.nameCertificateRequired || certificate) && (
          <li className={certificate ? "text-success-700 dark:text-success-500" : "text-error-600 dark:text-error-400"}>
            {certificate ? (
              <>
                <span aria-hidden="true">✓</span>{" "}
                {t("certificate", {
                  number: certificate.certificateNumber,
                  date: certificate.expiresAtUtc ? formatDate(certificate.expiresAtUtc) : "",
                })}
              </>
            ) : (
              <>
                <span aria-hidden="true">✕</span> {t("noCertificate")}{" "}
                <Link href="/names" className="font-medium underline">
                  {t("reserveName")}
                </Link>
              </>
            )}
          </li>
        )}
        <li className={missing.length ? "text-error-600 dark:text-error-400" : "text-success-700 dark:text-success-500"}>
          {missing.length ? (
            <>
              <span aria-hidden="true">✕</span> {tDetails("incompleteHelp", { items: missing.join(", ") })}
            </>
          ) : (
            <>
              <span aria-hidden="true">✓</span> {tDetails("title")}
            </>
          )}
        </li>
        {checklist?.applies ? (
          <li className={missingDocs.length ? "text-error-600 dark:text-error-400" : "text-success-700 dark:text-success-500"}>
            {missingDocs.length ? (
              <>
                <span aria-hidden="true">✕</span>{" "}
                {t("missingDocuments", {
                  items: missingDocs.map((d) => (tType.has(d) ? tType(d) : d)).join(", "),
                })}
              </>
            ) : (
              <>
                <span aria-hidden="true">✓</span> {t("requiredDocumentsOnFile")}
              </>
            )}
          </li>
        ) : (
          <li className={docCount ? "text-success-700 dark:text-success-500" : "text-error-600 dark:text-error-400"}>
            <span aria-hidden="true">{docCount ? "✓" : "✕"}</span> {t("documents", { count: docCount })}
          </li>
        )}
      </ul>
      <div className="flex flex-wrap gap-2">
        <Button onClick={() => setConfirming(true)} disabled={missing.length > 0 || docsBlock || needsCertificate}>
          {resubmit ? t("resubmit") : t("submit")}
        </Button>
        {application.caseType === "NewRegistration" && (
          <Link
            href={`/applications/${application.id}/edit`}
            className="inline-flex h-11 items-center rounded-lg px-5 text-sm font-medium text-gray-700 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3"
          >
            {tDetails("edit")}
          </Link>
        )}
      </div>
      <Dialog
        open={confirming}
        onClose={() => setConfirming(false)}
        title={t("confirmTitle")}
        description={t("confirmBody")}
        footer={
          <>
            <Button variant="outline" onClick={() => setConfirming(false)}>
              {tCommon("cancel")}
            </Button>
            <Button onClick={run} loading={submit.isPending}>
              {resubmit ? t("resubmit") : t("submit")}
            </Button>
          </>
        }
      />
    </StepCard>
  );
}

function CompletenessStep({ application }: { application: Application }) {
  const t = useTranslations("application.completeness");
  const toast = useToast();
  const tSubmit = useTranslations("application.submit");
  const tType = useTranslations("documentType");
  const tDetails = useTranslations("application.details");
  const { completeness } = useApplicationActions(application.id);
  const { data: documents } = useDocuments({ caseId: application.id, pageSize: 1 });
  const { data: checklist } = useDocumentChecklist(application.id);
  const missingDocs = checklist?.applies ? checklist.missingRequired : [];
  // Mirrors ReviewCompletenessHandler: no "complete" while documents are missing
  const docsMissing = !checklist || (checklist.applies ? missingDocs.length > 0 : num(documents?.totalCount) === 0);
  const [choice, setOutcome] = useState<"Complete" | "Incomplete">("Complete");
  const missingDetails = application.application.missing;
  const cannotComplete = docsMissing || missingDetails.length > 0;
  const outcome = cannotComplete ? "Incomplete" : choice;
  const [notes, setNotes] = useState("");

  const submit = async () => {
    try {
      await completeness.mutateAsync({ outcome, notes: notes.trim() || null });
      toast.success(outcome === "Complete" ? t("doneComplete") : t("doneIncomplete"));
      setNotes("");
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <StepCard title={t("title")} help={t("help")}>
      {checklist && docsMissing && (
        <p className="text-sm text-error-600 dark:text-error-400">
          <span aria-hidden="true">✕</span>{" "}
          {missingDocs.length
            ? tSubmit("missingDocuments", { items: missingDocs.map((d) => (tType.has(d) ? tType(d) : d)).join(", ") })
            : t("noDocuments")}
        </p>
      )}
      {missingDetails.length > 0 && (
        <p className="text-sm text-error-600 dark:text-error-400">
          <span aria-hidden="true">✕</span> {tDetails("incompleteHelp", { items: missingDetails.join(", ") })}
        </p>
      )}
      <ChoiceGroup
        name="completeness"
        legend={<span className="sr-only">{t("title")}</span>}
        value={outcome}
        onChange={setOutcome}
        options={[
          { value: "Complete", label: t("complete"), disabled: cannotComplete },
          { value: "Incomplete", label: t("incomplete"), tone: "danger" },
        ]}
      />
      <TextAreaField
        label={outcome === "Incomplete" ? t("whatIsMissing") : t("notes")}
        hint={outcome === "Incomplete" ? t("whatIsMissingHint") : undefined}
        optional={outcome === "Complete"}
        rows={outcome === "Incomplete" ? 3 : 2}
        maxLength={1000}
        value={notes}
        onChange={setNotes}
      />
      <Button
        onClick={submit}
        loading={completeness.isPending}
        disabled={outcome === "Incomplete" && !notes.trim()}
        variant={outcome === "Incomplete" ? "danger" : "primary"}>
        {t("submit")}
      </Button>
    </StepCard>
  );
}

function ReviewStep({ application }: { application: Application }) {
  const t = useTranslations("application.review");
  const toast = useToast();
  const { review } = useApplicationActions(application.id);
  const [findings, setFindings] = useState("");
  const [recommendation, setRecommendation] = useState("");

  const submit = async () => {
    try {
      await review.mutateAsync({ findings: findings.trim(), recommendation: recommendation.trim() || null });
      toast.success(t("done"));
      setFindings("");
      setRecommendation("");
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <StepCard title={t("title")} help={t("help")}>
      <TextAreaField label={t("findings")} rows={4} maxLength={4000} required value={findings} onChange={setFindings} />
      <TextField
        label={t("recommendation")}
        optional
        maxLength={1000}
        placeholder={t("recommendationPlaceholder")}
        value={recommendation}
        onChange={setRecommendation}
      />
      <Button onClick={submit} loading={review.isPending} disabled={!findings.trim()}>
        {t("submit")}
      </Button>
    </StepCard>
  );
}

function DecisionStep({ application }: { application: Application }) {
  const t = useTranslations("application.decision");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { decision } = useApplicationActions(application.id);
  const [outcome, setOutcome] = useState<"Approved" | "Rejected">("Approved");
  const [reasons, setReasons] = useState("");
  const [confirming, setConfirming] = useState(false);
  const latestReview = application.reviews.at(-1);
  // Mirrors RecordDecisionHandler: a new name cannot be approved without its certificate
  const noCertificate =
    application.caseType === "Amendment" && application.nameCertificateRequired && !application.nameCertificate;

  const submit = async () => {
    try {
      await decision.mutateAsync({ outcome, reasons: reasons.trim() });
      toast.success(outcome === "Approved" ? t("doneApproved") : t("doneRejected"));
      setConfirming(false);
      setReasons("");
    } catch (e) {
      setConfirming(false);
      toast.error(e);
    }
  };

  return (
    <StepCard title={t("title")} help={t("help")}>
      {latestReview && (
        <div className="rounded-xl bg-gray-50 p-4 text-sm dark:bg-white/3">
          <p className="text-theme-xs font-medium text-gray-500 uppercase dark:text-gray-400">{t("reviewerFindings")}</p>
          <p className="mt-1 whitespace-pre-line text-gray-800 dark:text-white/90">{latestReview.findings}</p>
          {latestReview.recommendation && (
            <p className="mt-2 text-gray-600 dark:text-gray-300">
              {t("reviewerRecommendation", { value: latestReview.recommendation })}
            </p>
          )}
        </div>
      )}
      {noCertificate && (
        <p className="text-sm text-error-600 dark:text-error-400">
          <span aria-hidden="true">✕</span> {t("noCertificate")}
        </p>
      )}
      <ChoiceGroup
        name="decision"
        legend={<span className="sr-only">{t("title")}</span>}
        value={outcome}
        onChange={setOutcome}
        options={[
          { value: "Approved", label: t("approve") },
          { value: "Rejected", label: t("reject"), tone: "danger" },
        ]}
      />
      <TextAreaField
        label={t("reasons")}
        hint={t("reasonsHelp")}
        rows={3}
        maxLength={2000}
        required
        value={reasons}
        onChange={setReasons}
      />
      <Button
        onClick={() => setConfirming(true)}
        disabled={!reasons.trim() || (noCertificate && outcome === "Approved")}
        variant={outcome === "Rejected" ? "danger" : "primary"}
      >
        {t("submit")}
      </Button>

      <Dialog
        open={confirming}
        onClose={() => setConfirming(false)}
        title={t("confirmTitle")}
        description={
          outcome === "Approved"
            ? t("confirmApprove", { name: application.legalName })
            : t("confirmReject", { name: application.legalName })
        }
        footer={
          <>
            <Button variant="outline" onClick={() => setConfirming(false)}>
              {tCommon("cancel")}
            </Button>
            <Button
              variant={outcome === "Rejected" ? "danger" : "primary"}
              loading={decision.isPending}
              onClick={submit}
            >
              {outcome === "Approved" ? t("approve") : t("reject")}
            </Button>
          </>
        }
      />
    </StepCard>
  );
}

type CorrectionItem = { fieldOrDocument: string; description: string };

function CorrectionStep({ application }: { application: Application }) {
  const t = useTranslations("application.correction");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { correction } = useApplicationActions(application.id);
  const [open, setOpen] = useState(false);
  const [items, setItems] = useState<CorrectionItem[]>([{ fieldOrDocument: "", description: "" }]);
  const [instructions, setInstructions] = useState("");

  const valid =
    instructions.trim() && items.length > 0 && items.every((i) => i.fieldOrDocument.trim() && i.description.trim());

  const update = (index: number, patch: Partial<CorrectionItem>) =>
    setItems((list) => list.map((item, i) => (i === index ? { ...item, ...patch } : item)));

  const submit = async () => {
    try {
      await correction.mutateAsync({
        instructions: instructions.trim(),
        items: items.map((i) => ({ fieldOrDocument: i.fieldOrDocument.trim(), description: i.description.trim() })),
      });
      toast.success(t("done"));
      setOpen(false);
      setItems([{ fieldOrDocument: "", description: "" }]);
      setInstructions("");
    } catch (e) {
      toast.error(e);
    }
  };

  if (!open) {
    return (
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-gray-200 bg-white px-5 py-4 dark:border-gray-800 dark:bg-white/3">
        <div>
          <p className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("title")}</p>
          <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t("help")}</p>
        </div>
        <Button variant="outline" onClick={() => setOpen(true)}>
          {t("open")}
        </Button>
      </div>
    );
  }

  return (
    <StepCard title={t("title")} help={t("help")}>
      {items.map((item, i) => (
        <fieldset key={i} className="rounded-xl border border-gray-200 p-4 dark:border-gray-800">
          <legend className="px-1 text-theme-xs font-medium text-gray-500">{t("item", { n: i + 1 })}</legend>
          <div className="grid gap-4 sm:grid-cols-2">
            <TextField
              label={t("field")}
              maxLength={200}
              placeholder={t("fieldPlaceholder")}
              value={item.fieldOrDocument}
              onChange={(v) => update(i, { fieldOrDocument: v })}
            />
            <TextField
              label={t("description")}
              maxLength={1000}
              placeholder={t("descriptionPlaceholder")}
              value={item.description}
              onChange={(v) => update(i, { description: v })}
            />
          </div>
          {items.length > 1 && (
            <Button
              size="sm"
              variant="ghost"
              className="mt-2"
              onClick={() => setItems((list) => list.filter((_, j) => j !== i))}
            >
              {t("removeItem")}
            </Button>
          )}
        </fieldset>
      ))}
      <Button
        size="sm"
        variant="outline"
        onClick={() => setItems((list) => [...list, { fieldOrDocument: "", description: "" }])}
      >
        {t("addItem")}
      </Button>
      <TextAreaField label={t("instructions")} rows={3} maxLength={2000} value={instructions} onChange={setInstructions} />
      <div className="flex flex-wrap gap-2">
        <Button variant="danger" onClick={submit} loading={correction.isPending} disabled={!valid}>
          {t("submit")}
        </Button>
        <Button variant="ghost" onClick={() => setOpen(false)}>
          {tCommon("cancel")}
        </Button>
      </div>
    </StepCard>
  );
}

function AssignStep({ application }: { application: Application }) {
  const t = useTranslations("application.assign");
  const toast = useToast();
  const { assign } = useApplicationActions(application.id);
  const { data: users } = useUserDirectory();
  const [officerId, setOfficerId] = useState(application.assignedToUserId ?? "");
  const [notes, setNotes] = useState("");

  const officers = (users ?? []).filter((u) => u.isActive && u.roles.includes("RegistrationOfficer"));

  const submit = async () => {
    try {
      await assign.mutateAsync({ officerUserId: officerId, notes: notes.trim() || null });
      toast.success(t("done"));
      setNotes("");
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <StepCard title={t("title")} help={t("help")}>
      <div className="grid gap-4 sm:grid-cols-2">
        <SelectField
          label={t("officer")}
          value={officerId}
          onChange={setOfficerId}
          placeholder={t("choose")}
          options={officers.map((o) => ({ value: o.id, label: o.displayName }))}
        />
        <TextField label={t("notes")} optional maxLength={1000} value={notes} onChange={setNotes} />
      </div>
      <Button
        variant="outline"
        onClick={submit}
        loading={assign.isPending}
        disabled={!officerId || officerId === application.assignedToUserId}
      >
        {t("submit")}
      </Button>
    </StepCard>
  );
}

function EndorsementStep({ application }: { application: Application }) {
  const t = useTranslations("application.endorsement");
  const toast = useToast();
  const { endorsement } = useIssueCertificate();

  const submit = async () => {
    try {
      await endorsement.mutateAsync(application.id);
      toast.success(t("done"));
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-gray-200 bg-white px-5 py-4 dark:border-gray-800 dark:bg-white/3">
      <div>
        <p className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("title")}</p>
        <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t("help")}</p>
      </div>
      <Button onClick={submit} loading={endorsement.isPending}>
        {t("submit")}
      </Button>
    </div>
  );
}

function RegistrationCertificateStep({ businessRecordId }: { businessRecordId: string }) {
  const t = useTranslations("application.registrationCertificate");
  return (
    <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-gray-200 bg-white px-5 py-4 dark:border-gray-800 dark:bg-white/3">
      <div>
        <p className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("title")}</p>
        <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t("help")}</p>
      </div>
      <Link
        href={`/register/${businessRecordId}`}
        className="inline-flex h-10 items-center rounded-lg px-4 text-sm font-medium text-gray-700 ring-1 ring-gray-300 ring-inset hover:bg-gray-50 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3"
      >
        {t("action")}
      </Link>
    </div>
  );
}

const PAYMENT_METHODS = ["Cash", "BankTransfer", "BankDeposit", "Check"] as const;

type FeeLine = { description: string; amount: string };

function FeeReceiptStep({ application }: { application: Application }) {
  const t = useTranslations("application.feeReceipt");
  const tCommon = useTranslations("common");
  const toast = useToast();
  const { data: schedule } = useFeeSchedule();
  const issue = useIssueFeeReceipt();
  const [open, setOpen] = useState(false);
  const [payerName, setPayerName] = useState("");
  const [method, setMethod] = useState<string>("Cash");
  const [lines, setLines] = useState<FeeLine[]>([{ description: "", amount: "" }]);
  const [confirming, setConfirming] = useState(false);

  const parsedTotal = lines.reduce((sum, l) => sum + (parseFloat(l.amount) || 0), 0);
  const valid =
    payerName.trim() &&
    lines.length > 0 &&
    lines.every((l) => l.description.trim() && parseFloat(l.amount) > 0) &&
    parsedTotal > 0;

  const updateLine = (i: number, patch: Partial<FeeLine>) =>
    setLines((list) => list.map((l, j) => (j === i ? { ...l, ...patch } : l)));

  const addFromSchedule = (idx: number) => {
    if (!schedule) return;
    const item = schedule[idx];
    if (!item) return;
    setLines((list) => [...list, { description: item.descriptionEn, amount: item.amount.toString() }]);
  };

  const run = async () => {
    try {
      const result = await issue.mutateAsync({
        caseId: application.id,
        body: {
          payerName: payerName.trim(),
          paymentMethod: method,
          lines: lines.map((l) => ({ description: l.description.trim(), amount: parseFloat(l.amount) })),
        },
      });
      toast.success(t("done", { number: result.receiptNumber }));
      setConfirming(false);
      setOpen(false);
      setPayerName("");
      setLines([{ description: "", amount: "" }]);
    } catch (e) {
      setConfirming(false);
      toast.error(e);
    }
  };

  if (!open) {
    return (
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-gray-200 bg-white px-5 py-4 dark:border-gray-800 dark:bg-white/3">
        <div>
          <p className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("title")}</p>
          <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t("help")}</p>
        </div>
        <Button variant="outline" onClick={() => setOpen(true)}>
          {t("open")}
        </Button>
      </div>
    );
  }

  return (
    <StepCard title={t("title")} help={t("help")}>
      <TextField label={t("payerName")} maxLength={200} value={payerName} onChange={setPayerName} />

      {lines.map((line, i) => (
        <div key={i} className="flex gap-3 items-end">
          <div className="flex-1">
            <TextField
              label={i === 0 ? t("description") : undefined}
              maxLength={300}
              value={line.description}
              onChange={(v) => updateLine(i, { description: v })}
            />
          </div>
          <div className="w-32">
            <TextField
              label={i === 0 ? t("amount") : undefined}
              maxLength={12}
              value={line.amount}
              onChange={(v) => updateLine(i, { amount: v })}
            />
          </div>
          {lines.length > 1 && (
            <Button
              size="sm"
              variant="ghost"
              className="mb-1"
              onClick={() => setLines((list) => list.filter((_, j) => j !== i))}
            >
              {t("removeLine")}
            </Button>
          )}
        </div>
      ))}

      <div className="flex flex-wrap gap-2">
        <Button size="sm" variant="outline" onClick={() => setLines((list) => [...list, { description: "", amount: "" }])}>
          {t("addLine")}
        </Button>
        {schedule && (
          <SelectField
            label=""
            className="min-w-[200px]"
            placeholder="Add from fee schedule…"
            value=""
            onChange={(v) => {
              if (v) addFromSchedule(Number(v));
            }}
            options={schedule.map((s, i) => ({ value: String(i), label: `${s.descriptionEn} — $${s.amount}` }))}
          />
        )}
      </div>

      <div className="flex items-center gap-4 border-t border-gray-200 pt-4 dark:border-gray-700">
        <span className="text-sm font-semibold">{t("total")}: ${parsedTotal.toFixed(2)}</span>
      </div>

      <SelectField
        label={t("paymentMethod")}
        value={method}
        onChange={setMethod}
        options={PAYMENT_METHODS.map((m) => ({ value: m, label: t(`paymentMethods.${m}`) }))}
      />

      <div className="flex flex-wrap gap-2">
        <Button onClick={() => setConfirming(true)} disabled={!valid}>
          {t("submit")}
        </Button>
        <Button variant="ghost" onClick={() => setOpen(false)}>
          {tCommon("cancel")}
        </Button>
      </div>

      <Dialog
        open={confirming}
        onClose={() => setConfirming(false)}
        title={t("confirmTitle")}
        description={t("confirmBody", { total: parsedTotal.toFixed(2) })}
        footer={
          <>
            <Button variant="outline" onClick={() => setConfirming(false)}>
              {tCommon("cancel")}
            </Button>
            <Button onClick={run} loading={issue.isPending}>
              {t("submit")}
            </Button>
          </>
        }
      />
    </StepCard>
  );
}

function CertificateStep({ application }: { application: Application }) {
  const t = useTranslations("application.certificate");
  const toast = useToast();
  const { certificate } = useApplicationActions(application.id);

  const submit = async () => {
    try {
      await certificate.mutateAsync();
      toast.success(t("done"));
    } catch (e) {
      toast.error(e);
    }
  };

  return (
    <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-gray-200 bg-white px-5 py-4 dark:border-gray-800 dark:bg-white/3">
      <div>
        <p className="text-sm font-semibold text-gray-800 dark:text-white/90">{t("title")}</p>
        <p className="text-theme-sm text-gray-500 dark:text-gray-400">{t("help")}</p>
      </div>
      <Button variant="outline" onClick={submit} loading={certificate.isPending}>
        {t("submit")}
      </Button>
    </div>
  );
}
