"use client";

import { useEffect, useState, useCallback, useMemo } from "react";
import {
  LayoutDashboard,
  FolderKanban,
  Building2,
  PlusCircle,
  FileCheck,
  FileSpreadsheet,
  ShieldAlert,
  Search,
  ArrowUpRight,
  CheckCircle2,
  Clock,
  AlertTriangle,
  FileText,
  ChevronRight,
  Download,
  RefreshCw,
  Shield,
  Lock,
  Building,
  UploadCloud,
  Check,
  Copy,
  LogOut,
  Activity,
  ArrowRight,
  FileCode2,
  Server,
  Database,
  X,
} from "lucide-react";
import SignInScreen from "@/components/auth/SignInScreen";

// --- Types & Interfaces ---
interface UserSession {
  userId: string;
  email: string;
  displayName: string;
  roles: string[];
}

interface DashboardMetrics {
  totalCases: number;
  casesByStatus: Record<string, number>;
  totalBusinessRecords: number;
  businessRecordsByStatus: Record<string, number>;
  totalDocs: number;
  recentEvents: Array<{
    id: string;
    actionType: string;
    targetEntityType: string;
    targetEntityId: string;
    outcome: string;
    actorUserId: string;
    occurredAtUtc: string;
  }>;
  generatedAtUtc: string;
}

interface RegistrationCase {
  id: string;
  caseReference: string;
  caseType: string;
  status: string;
  legalName: string;
  businessType: string;
  applicantId: string;
  assignedToUserId?: string | null;
  businessRecordId?: string | null;
  createdAtUtc: string;
  submittedAtUtc?: string | null;
}

interface CaseDetail extends RegistrationCase {
  changeReason?: string | null;
  statusHistory: Array<{
    id: string;
    fromStatus: string;
    toStatus: string;
    changedAtUtc: string;
    reason?: string | null;
    changedByUserId: string;
  }>;
  // Mirrors CaseDetailDto (GET /api/v1/registration-cases/{id})
  completenessReviews: Array<{
    id: string;
    reviewerUserId: string;
    reviewedAtUtc: string;
    outcome: "Complete" | "Incomplete";
    notes: string | null;
  }>;
  correctionRequests: Array<{
    id: string;
    requestedByUserId: string;
    requestedAtUtc: string;
    instructions: string;
    items: Array<{
      id: string;
      fieldOrDocument: string;
      description: string;
      status: string;
    }>;
  }>;
  reviews: Array<{
    id: string;
    reviewerUserId: string;
    reviewedAtUtc: string;
    findings: string;
    recommendation: string | null;
  }>;
  decisions: Array<{
    id: string;
    decisionMakerUserId: string;
    decidedAtUtc: string;
    outcome: "Approved" | "Rejected";
    reasons: string;
  }>;
}

interface BusinessRecord {
  id: string;
  legalName: string;
  businessType: string;
  businessNumber: string;
  status: string;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
  expirationDateUtc?: string | null;
}

interface BusinessRecordDetail extends BusinessRecord {
  history: Array<{
    id: string;
    fieldName: string;
    oldValue?: string | null;
    newValue?: string | null;
    changedByUserId: string;
    changedAtUtc: string;
    changeReason?: string | null;
  }>;
}

interface BusinessActivity {
  id: string;
  businessRecordId: string;
  activityCode: string;
  description: string;
  isPrimary: boolean;
  addedAtUtc: string;
}

interface BusinessRepresentative {
  id: string;
  businessRecordId: string;
  fullName: string;
  role: string;
  identificationNumber: string;
  appointedAtUtc: string;
  isRevoked: boolean;
}

// Mirrors DocumentSummaryDto (GET /api/v1/documents)
interface DocumentItem {
  id: string;
  title: string;
  documentType: string;
  description: string | null;
  caseId: string | null;
  businessRecordId: string | null;
  latestVersionNumber: number;
  latestFileName: string | null;
  latestFileSizeBytes: number | null;
  latestSha256Checksum: string | null;
  createdAtUtc: string;
}

const DOCUMENT_TYPES = [
  { value: "ArticlesOfIncorporation", label: "Statutes / Articles of Incorporation" },
  { value: "Identification", label: "National Identity Card / Passport" },
  { value: "ProofOfAddress", label: "Proof of Commercial Address" },
  { value: "PowerOfAttorney", label: "Power of Attorney" },
  { value: "SupportingDocument", label: "Supporting Document" },
  { value: "Other", label: "Other" },
] as const;

// A "case" is one application to SERVE (new registration, amendment or renewal) moving through
// the review workflow. Mirrors ServeDigital.Domain.CaseManagement.CaseStatus.
const CASE_STATUSES = [
  {
    key: "Draft",
    label: "Draft",
    help: "Being prepared by the applicant. Not yet sent to SERVE.",
    next: "Applicant submits the application.",
    bar: "bg-slate-500",
  },
  {
    key: "Submitted",
    label: "Submitted",
    help: "Received by SERVE and waiting for an officer to check it.",
    next: "Officer checks that all required documents are present.",
    bar: "bg-blue-500",
  },
  {
    key: "CompletenessCheck",
    label: "Completeness check",
    help: "An officer is checking that all required documents are present.",
    next: "Officer marks it complete, or returns it for correction.",
    bar: "bg-sky-500",
  },
  {
    key: "ReturnedForCorrection",
    label: "Returned for correction",
    help: "Sent back to the applicant to fix missing or incorrect items.",
    next: "Applicant corrects the items and resubmits.",
    bar: "bg-rose-500",
  },
  {
    key: "InReview",
    label: "In review",
    help: "Complete. An officer is examining the content against legal requirements.",
    next: "Officer records review findings and a recommendation.",
    bar: "bg-amber-500",
  },
  {
    key: "AwaitingDecision",
    label: "Awaiting decision",
    help: "Review finished. Waiting for the formal approve / reject decision.",
    next: "Authorised officer approves or rejects, with reasons.",
    bar: "bg-violet-500",
  },
  {
    key: "Approved",
    label: "Approved",
    help: "Approved. The business is now on the commercial register.",
    next: "None — the case can be closed.",
    bar: "bg-emerald-500",
  },
  {
    key: "Rejected",
    label: "Rejected",
    help: "Rejected. The reasons are recorded on the case.",
    next: "None — the case can be closed.",
    bar: "bg-red-600",
  },
  {
    key: "Closed",
    label: "Closed",
    help: "Finished and archived.",
    next: "None.",
    bar: "bg-slate-600",
  },
] as const;

const caseStatusInfo = (status: string) => CASE_STATUSES.find((s) => s.key === status);

type Workspace =
  | "dashboard"
  | "cases"
  | "new-registration"
  | "registry"
  | "documents"
  | "reports"
  | "security";

// Back-office links (Hangfire, OpenAPI) are served by the API host, not proxied by Next.js
const API_ORIGIN = process.env.NEXT_PUBLIC_API_ORIGIN ?? "http://localhost:5000";

export default function EnterpriseApp() {
  // Navigation & Workspace
  const [activeWorkspace, setActiveWorkspace] = useState<Workspace>("dashboard");

  // User Authentication
  const [user, setUser] = useState<UserSession | null>(null);
  const [authLoading, setAuthLoading] = useState<boolean>(true);
  const [authError, setAuthError] = useState<string | null>(null);

  // Operational Telemetry
  const [latencyMs, setLatencyMs] = useState<number | null>(null);

  // Executive Dashboard
  const [dashboard, setDashboard] = useState<DashboardMetrics | null>(null);
  const [dashLoading, setDashLoading] = useState(false);

  // Case Management
  const [cases, setCases] = useState<RegistrationCase[]>([]);
  const [casesLoading, setCasesLoading] = useState(false);
  const [caseFilterStatus, setCaseFilterStatus] = useState<string>("All");
  const [caseSearchQuery, setCaseSearchQuery] = useState("");
  const [selectedCase, setSelectedCase] = useState<CaseDetail | null>(null);
  const [activeDossierTab, setActiveDossierTab] = useState<"actions" | "history" | "documents">("actions");

  // Case Actions Inside Dossier
  const [reviewNotes, setReviewNotes] = useState("");
  const [reviewComplete, setReviewComplete] = useState(true);
  const [reviewFindings, setReviewFindings] = useState("");
  const [reviewRecommendation, setReviewRecommendation] = useState("");
  const [correctionField, setCorrectionField] = useState("");
  const [correctionDesc, setCorrectionDesc] = useState("");
  const [correctionInstructions, setCorrectionInstructions] = useState("");
  const [decisionChoice, setDecisionChoice] = useState<"Approved" | "Rejected">("Approved");
  const [decisionJustification, setDecisionJustification] = useState("");
  const [actionSuccess, setActionSuccess] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [actionLoading, setActionLoading] = useState(false);

  // New Registration Intake Wizard
  const [newLegalName, setNewLegalName] = useState("");
  const [newBusinessType, setNewBusinessType] = useState("LimitedLiabilityCompany");
  const [duplicateMatches, setDuplicateMatches] = useState<string[]>([]);
  const [dupChecking, setDupChecking] = useState(false);
  const [caseSubmitting, setCaseSubmitting] = useState(false);
  const [caseSubmitMsg, setCaseSubmitMsg] = useState<{ type: "success" | "error"; text: string } | null>(null);

  // Commercial Registry
  const [records, setRecords] = useState<BusinessRecord[]>([]);
  const [recordsLoading, setRecordsLoading] = useState(false);
  const [recordSearch, setRecordSearch] = useState("");
  const [selectedRecord, setSelectedRecord] = useState<BusinessRecordDetail | null>(null);
  const [activities, setActivities] = useState<BusinessActivity[]>([]);
  const [reps, setReps] = useState<BusinessRepresentative[]>([]);

  // Document Vault
  const [documents, setDocuments] = useState<DocumentItem[]>([]);
  const [docLoading, setDocLoading] = useState(false);
  const [uploadTitle, setUploadTitle] = useState("");
  const [uploadCaseId, setUploadCaseId] = useState("");
  const [uploadDocType, setUploadDocType] = useState<string>(DOCUMENT_TYPES[0].value);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [docMessage, setDocMessage] = useState<{ type: "success" | "error"; text: string } | null>(null);
  const [copiedChecksum, setCopiedChecksum] = useState<string | null>(null);

  // API Client with Cookies
  const apiFetch = async (url: string, options: RequestInit = {}) => {
    const start = performance.now();
    try {
      const res = await fetch(url, {
        ...options,
        credentials: "include",
        headers: {
          Accept: "application/json",
          ...(options.headers || {}),
        },
      });
      setLatencyMs(Math.round(performance.now() - start));
      return res;
    } catch (err) {
      setLatencyMs(Math.round(performance.now() - start));
      throw err;
    }
  };

  // ── Authentication Handlers ──
  const handleLogin = async (email: string, pass: string) => {
    setAuthError(null);
    try {
      const res = await apiFetch("/api/v1/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email, password: pass }),
      });
      if (!res.ok) {
        const err = await res.json().catch(() => ({}));
        throw new Error(err.error || `HTTP ${res.status}: Authentication failed`);
      }
      const data = await res.json();
      setUser(data);
      setActiveWorkspace("dashboard");
      loadDashboard();
      loadCases();
    } catch (e: unknown) {
      if (e instanceof Error) setAuthError(e.message);
      else setAuthError("Failed to authenticate with SERVE Identity.");
    }
  };

  const handleLogout = async () => {
    await apiFetch("/api/v1/auth/logout", { method: "POST" });
    setUser(null);
    setSelectedCase(null);
    setSelectedRecord(null);
  };

  // ── Data Loaders ──
  const loadDashboard = useCallback(async () => {
    setDashLoading(true);
    try {
      const res = await apiFetch("/api/v1/dashboard/summary");
      if (res.ok) {
        setDashboard(await res.json());
      }
    } catch {
      // ignore
    } finally {
      setDashLoading(false);
    }
  }, []);

  const loadCases = useCallback(async () => {
    setCasesLoading(true);
    try {
      let url = "/api/v1/registration-cases?pageSize=100";
      if (caseFilterStatus && caseFilterStatus !== "All") {
        url += `&status=${caseFilterStatus}`;
      }
      const res = await apiFetch(url);
      if (res.ok) {
        const data = await res.json();
        setCases(data.items || []);
      }
    } catch {
      // ignore
    } finally {
      setCasesLoading(false);
    }
  }, [caseFilterStatus]);

  const loadCaseDetail = async (id: string) => {
    setActionSuccess(null);
    setActionError(null);
    const res = await apiFetch(`/api/v1/registration-cases/${id}`);
    if (res.ok) {
      setSelectedCase(await res.json());
    }
  };

  const loadRecords = useCallback(async () => {
    setRecordsLoading(true);
    try {
      let url = "/api/v1/business-records?pageSize=100";
      if (recordSearch) url += `&searchTerm=${encodeURIComponent(recordSearch)}`;
      const res = await apiFetch(url);
      if (res.ok) {
        const data = await res.json();
        setRecords(data.items || []);
      }
    } catch {
      // ignore
    } finally {
      setRecordsLoading(false);
    }
  }, [recordSearch]);

  const loadRecordDetail = async (id: string) => {
    try {
      const [recRes, actRes, repRes] = await Promise.all([
        apiFetch(`/api/v1/business-records/${id}`),
        apiFetch(`/api/v1/business-records/${id}/activities`),
        apiFetch(`/api/v1/business-records/${id}/representatives`),
      ]);
      if (recRes.ok) setSelectedRecord(await recRes.json());
      if (actRes.ok) setActivities(await actRes.json());
      if (repRes.ok) setReps(await repRes.json());
    } catch {
      // ignore
    }
  };

  const loadDocuments = useCallback(async () => {
    setDocLoading(true);
    try {
      const res = await apiFetch("/api/v1/documents?pageSize=100");
      if (res.ok) {
        const data = await res.json();
        setDocuments(data.items || []);
      }
    } catch {
      // ignore
    } finally {
      setDocLoading(false);
    }
  }, []);

  // ── Workflow Action Handlers ──
  // POSTs a workflow action for a case, then refreshes it. Shows the API's own error message
  // (e.g. "A decision can only be recorded when in AwaitingDecision status.") on failure.
  const runCaseAction = async (
    caseId: string,
    action: string,
    body: unknown,
    successMessage: string,
  ) => {
    setActionLoading(true);
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/registration-cases/${caseId}/${action}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: body === undefined ? undefined : JSON.stringify(body),
      });
      if (!res.ok) {
        const err = await res.json().catch(() => ({}));
        throw new Error(err.error || err.title || `Action failed (HTTP ${res.status}).`);
      }
      await loadCaseDetail(caseId);
      setActionSuccess(successMessage);
      loadCases();
      return true;
    } catch (err: unknown) {
      setActionError(err instanceof Error ? err.message : "Action failed.");
      return false;
    } finally {
      setActionLoading(false);
    }
  };

  const handleSubmitCase = (id: string) =>
    runCaseAction(id, "submit", undefined, "Application submitted to SERVE.");

  const handleCompletenessReview = async () => {
    if (!selectedCase) return;
    const ok = await runCaseAction(
      selectedCase.id,
      "completeness-review",
      { outcome: reviewComplete ? "Complete" : "Incomplete", notes: reviewNotes || null },
      reviewComplete
        ? "Marked complete. The case is now in review."
        : "Marked incomplete. The case was returned to the applicant for correction.",
    );
    if (ok) setReviewNotes("");
  };

  const handleRequestCorrection = async () => {
    if (!selectedCase) return;
    const ok = await runCaseAction(
      selectedCase.id,
      "correction-requests",
      {
        instructions: correctionInstructions,
        items: [{ fieldOrDocument: correctionField, description: correctionDesc }],
      },
      "Correction request sent. The case was returned to the applicant.",
    );
    if (ok) {
      setCorrectionField("");
      setCorrectionDesc("");
      setCorrectionInstructions("");
    }
  };

  const handleRecordReview = async () => {
    if (!selectedCase) return;
    const ok = await runCaseAction(
      selectedCase.id,
      "reviews",
      { findings: reviewFindings, recommendation: reviewRecommendation || null },
      "Review recorded. The case is now awaiting a decision.",
    );
    if (ok) {
      setReviewFindings("");
      setReviewRecommendation("");
    }
  };

  const handleRecordDecision = async () => {
    if (!selectedCase) return;
    const ok = await runCaseAction(
      selectedCase.id,
      "decisions",
      { outcome: decisionChoice, reasons: decisionJustification },
      decisionChoice === "Approved"
        ? "Approved. The business has been added to the commercial register."
        : "Rejected. The reasons have been recorded on the case.",
    );
    if (ok) {
      setDecisionJustification("");
      loadRecords();
    }
  };

  const handleGenerateProvisional = async (caseId: string) => {
    setActionLoading(true);
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/documents/cases/${caseId}/generate-provisional`, {
        method: "POST",
      });
      if (!res.ok) throw new Error("Provisional certificate generation failed.");
      setActionSuccess("Provisional Certificate generated with mandatory bilingual institutional disclaimer.");
      loadDocuments();
      if (selectedCase) loadCaseDetail(selectedCase.id);
    } catch (err: unknown) {
      if (err instanceof Error) setActionError(err.message);
    } finally {
      setActionLoading(false);
    }
  };

  // ── Duplicate Check Debounce ──
  const dupCheckEnabled = newLegalName.trim().length >= 3;
  const visibleDuplicates = dupCheckEnabled ? duplicateMatches : [];

  useEffect(() => {
    if (!dupCheckEnabled) return;
    const timer = setTimeout(async () => {
      setDupChecking(true);
      try {
        const res = await apiFetch(
          `/api/v1/business-records/check-duplicate?legalName=${encodeURIComponent(newLegalName)}`
        );
        if (res.ok) {
          const matches = await res.json();
          setDuplicateMatches(matches.map((m: { legalName: string }) => m.legalName));
        }
      } catch {
        // ignore
      } finally {
        setDupChecking(false);
      }
    }, 350);

    return () => clearTimeout(timer);
  }, [newLegalName, dupCheckEnabled]);

  const handleCreateCase = async (e: React.FormEvent) => {
    e.preventDefault();
    setCaseSubmitMsg(null);
    setCaseSubmitting(true);
    try {
      const res = await apiFetch("/api/v1/registration-cases", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ legalName: newLegalName, businessType: newBusinessType }),
      });
      if (!res.ok) {
        const err = await res.json().catch(() => ({}));
        throw new Error(err.error || `Failed to create case dossier.`);
      }
      const data = await res.json();
      setCaseSubmitMsg({
        type: "success",
        text: `Case dossier #${data.caseReference} successfully opened in National Registry.`,
      });
      setNewLegalName("");
      loadCases();
      // Jump to cases view
      setTimeout(() => {
        navigate("cases");
      }, 1200);
    } catch (err: unknown) {
      if (err instanceof Error) {
        setCaseSubmitMsg({ type: "error", text: err.message });
      }
    } finally {
      setCaseSubmitting(false);
    }
  };

  const handleUploadDocument = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedFile) return;
    setDocMessage(null);
    try {
      const formData = new FormData();
      formData.append("file", selectedFile);
      formData.append("title", uploadTitle.trim() || selectedFile.name);
      formData.append("documentType", uploadDocType);
      if (uploadCaseId.trim()) formData.append("caseId", uploadCaseId.trim());

      const res = await fetch("/api/v1/documents", {
        method: "POST",
        credentials: "include",
        body: formData,
      });

      if (!res.ok) {
        const err = await res.json().catch(() => ({}));
        throw new Error(err.error || `Upload rejected by validation pipeline.`);
      }
      setDocMessage({
        type: "success",
        text: `Statutory file successfully ingested and verified with cryptographic SHA256 checksum.`,
      });
      setSelectedFile(null);
      setUploadTitle("");
      loadDocuments();
    } catch (err: unknown) {
      if (err instanceof Error) setDocMessage({ type: "error", text: err.message });
    }
  };

  const copyToClipboard = (text: string, id: string) => {
    navigator.clipboard.writeText(text);
    setCopiedChecksum(id);
    setTimeout(() => setCopiedChecksum(null), 2000);
  };

  // Filtered Cases
  const filteredCases = useMemo(() => {
    let result = cases;
    if (caseFilterStatus !== "All") {
      result = result.filter((c) => c.status === caseFilterStatus);
    }
    if (caseSearchQuery.trim()) {
      const q = caseSearchQuery.toLowerCase();
      result = result.filter(
        (c) =>
          c.legalName.toLowerCase().includes(q) ||
          c.caseReference.toLowerCase().includes(q) ||
          c.businessType.toLowerCase().includes(q)
      );
    }
    return result;
  }, [cases, caseFilterStatus, caseSearchQuery]);

  // Initial Startup — restores an existing session only; signing in always goes through SignInScreen
  useEffect(() => {
    let cancelled = false;
    fetch("/api/v1/auth/me", { credentials: "include", headers: { Accept: "application/json" } })
      .then((res) => (res.ok ? (res.json() as Promise<UserSession>) : null))
      .catch(() => null)
      .then((currentUser) => {
        if (cancelled) return;
        setUser(currentUser);
        setAuthLoading(false);
        if (currentUser) {
          loadDashboard();
          loadCases();
        }
      });
    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- run once on mount
  }, []);

  // Workspace navigation — loads the target workspace's data on entry
  const navigate = (workspace: Workspace) => {
    setActiveWorkspace(workspace);
    if (workspace === "dashboard") loadDashboard();
    if (workspace === "cases") loadCases();
    if (workspace === "registry") loadRecords();
    if (workspace === "documents") loadDocuments();
  };

  // Registry search re-queries the API (debounced); the case status filter is applied client-side
  useEffect(() => {
    if (!user || activeWorkspace !== "registry") return;
    const timer = setTimeout(loadRecords, 350);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- re-run only when the search term changes
  }, [recordSearch]);

  // Enterprise Status Badges
  const renderStatusBadge = (status: string) => {
    const config: Record<
      string,
      { bg: string; text: string; border: string; dot: string; label: string }
    > = {
      Draft: {
        bg: "bg-slate-800/80",
        text: "text-slate-300",
        border: "border-slate-700",
        dot: "bg-slate-400",
        label: "Draft",
      },
      Submitted: {
        bg: "bg-blue-500/10",
        text: "text-blue-400",
        border: "border-blue-500/20",
        dot: "bg-blue-400",
        label: "Submitted",
      },
      CompletenessCheck: {
        bg: "bg-sky-500/10",
        text: "text-sky-400",
        border: "border-sky-500/20",
        dot: "bg-sky-400",
        label: "Completeness check",
      },
      ReturnedForCorrection: {
        bg: "bg-rose-500/10",
        text: "text-rose-400",
        border: "border-rose-500/20",
        dot: "bg-rose-400",
        label: "Returned for correction",
      },
      InReview: {
        bg: "bg-amber-500/10",
        text: "text-amber-400",
        border: "border-amber-500/20",
        dot: "bg-amber-400 animate-pulse",
        label: "In review",
      },
      AwaitingDecision: {
        bg: "bg-violet-500/10",
        text: "text-violet-400",
        border: "border-violet-500/20",
        dot: "bg-violet-400",
        label: "Awaiting decision",
      },
      Approved: {
        bg: "bg-emerald-500/10",
        text: "text-emerald-400",
        border: "border-emerald-500/20",
        dot: "bg-emerald-400",
        label: "Approved",
      },
      Rejected: {
        bg: "bg-red-500/10",
        text: "text-red-400",
        border: "border-red-500/20",
        dot: "bg-red-400",
        label: "Rejected",
      },
      Closed: {
        bg: "bg-slate-800/80",
        text: "text-slate-400",
        border: "border-slate-700",
        dot: "bg-slate-500",
        label: "Closed",
      },
      Active: {
        bg: "bg-emerald-500/10",
        text: "text-emerald-400",
        border: "border-emerald-500/20",
        dot: "bg-emerald-400",
        label: "Active Registry",
      },
      Suspended: {
        bg: "bg-amber-500/10",
        text: "text-amber-400",
        border: "border-amber-500/20",
        dot: "bg-amber-400",
        label: "Suspended",
      },
      Revoked: {
        bg: "bg-red-500/10",
        text: "text-red-400",
        border: "border-red-500/20",
        dot: "bg-red-400",
        label: "Revoked",
      },
    };

    const c = config[status] || {
      bg: "bg-slate-800",
      text: "text-slate-300",
      border: "border-slate-700",
      dot: "bg-slate-400",
      label: status,
    };

    return (
      <span
        className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-medium border ${c.bg} ${c.text} ${c.border}`}
      >
        <span className={`w-1.5 h-1.5 rounded-full ${c.dot}`} />
        {c.label}
      </span>
    );
  };

  if (authLoading) {
    return (
      <div
        role="status"
        className="min-h-screen bg-[#070b12] text-slate-400 flex items-center justify-center text-xs gap-2"
      >
        <RefreshCw className="w-4 h-4 animate-spin" aria-hidden="true" />
        <span>Restoring session…</span>
      </div>
    );
  }

  if (!user) {
    return <SignInScreen onSignIn={handleLogin} error={authError} />;
  }

  const isAdministrator = user.roles.includes("Administrator");

  // Sum of dashboard case counts for the given statuses; "—" until the dashboard has loaded
  const countCases = (...statuses: string[]) =>
    dashboard ? statuses.reduce((sum, s) => sum + (dashboard.casesByStatus?.[s] ?? 0), 0) : "—";

  return (
    <div className="min-h-screen bg-[#070b12] text-slate-100 font-sans flex antialiased">
      {/* ── High-End Enterprise Sidebar ── */}
      <aside className="w-64 bg-[#0c121e] border-r border-slate-800/80 flex flex-col shrink-0 select-none z-30">
        {/* Institutional Crest & Brand */}
        <div className="h-16 px-5 border-b border-slate-800/80 flex items-center gap-3">
          <div className="w-9 h-9 rounded-xl bg-linear-to-br from-emerald-500 to-teal-700 flex items-center justify-center font-bold text-white shadow-lg shadow-emerald-950/60 ring-1 ring-emerald-400/30">
            <Building2 className="w-5 h-5 text-emerald-100" />
          </div>
          <div className="overflow-hidden">
            <div className="flex items-center gap-1.5">
              <span className="font-semibold text-white tracking-tight text-sm">SERVE Digital</span>
              <span className="px-1.5 py-0.2 text-[9px] font-bold uppercase tracking-wider bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 rounded">
                TLS
              </span>
            </div>
            <p className="text-[10px] text-slate-400 truncate">
              Serviço de Registo Empresarial, I.P.
            </p>
          </div>
        </div>

        {/* Navigation Workspaces */}
        <div className="flex-1 px-3 py-4 space-y-6 overflow-y-auto">
          {/* Group 1: Core Operations */}
          <div>
            <div className="px-3 mb-2 text-[10px] font-bold uppercase tracking-wider text-slate-400">
              Core Operations
            </div>
            <nav className="space-y-1">
              <button
                onClick={() => navigate("dashboard")}
                className={`w-full flex items-center gap-3 px-3 py-2 rounded-lg text-xs font-medium transition-all ${
                  activeWorkspace === "dashboard"
                    ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                    : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                }`}
              >
                <LayoutDashboard className="w-4 h-4 shrink-0" />
                <span>Executive Overview</span>
              </button>

              <button
                onClick={() => navigate("cases")}
                className={`w-full flex items-center justify-between px-3 py-2 rounded-lg text-xs font-medium transition-all ${
                  activeWorkspace === "cases"
                    ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                    : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                }`}
              >
                <div className="flex items-center gap-3">
                  <FolderKanban className="w-4 h-4 shrink-0" />
                  <span>Case Management</span>
                </div>
                {dashboard && dashboard.totalCases > 0 && (
                  <span className="px-1.5 py-0.5 text-[10px] bg-slate-800 text-slate-300 font-mono rounded-full border border-slate-700">
                    {dashboard.totalCases}
                  </span>
                )}
              </button>

              <button
                onClick={() => navigate("new-registration")}
                className={`w-full flex items-center gap-3 px-3 py-2 rounded-lg text-xs font-medium transition-all ${
                  activeWorkspace === "new-registration"
                    ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                    : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                }`}
              >
                <PlusCircle className="w-4 h-4 shrink-0 text-emerald-400" />
                <span>New Registration</span>
              </button>

              <button
                onClick={() => navigate("registry")}
                className={`w-full flex items-center justify-between px-3 py-2 rounded-lg text-xs font-medium transition-all ${
                  activeWorkspace === "registry"
                    ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                    : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                }`}
              >
                <div className="flex items-center gap-3">
                  <Building className="w-4 h-4 shrink-0" />
                  <span>Commercial Register</span>
                </div>
                {dashboard && dashboard.totalBusinessRecords > 0 && (
                  <span className="px-1.5 py-0.5 text-[10px] bg-slate-800 text-slate-300 font-mono rounded-full border border-slate-700">
                    {dashboard.totalBusinessRecords}
                  </span>
                )}
              </button>
            </nav>
          </div>

          {/* Group 2: Governance & Artifacts */}
          <div>
            <div className="px-3 mb-2 text-[10px] font-bold uppercase tracking-wider text-slate-400">
              Institutional Tools
            </div>
            <nav className="space-y-1">
              <button
                onClick={() => navigate("documents")}
                className={`w-full flex items-center gap-3 px-3 py-2 rounded-lg text-xs font-medium transition-all ${
                  activeWorkspace === "documents"
                    ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                    : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                }`}
              >
                <FileCheck className="w-4 h-4 shrink-0" />
                <span>Document Vault</span>
              </button>

              <button
                onClick={() => navigate("reports")}
                className={`w-full flex items-center gap-3 px-3 py-2 rounded-lg text-xs font-medium transition-all ${
                  activeWorkspace === "reports"
                    ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                    : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                }`}
              >
                <FileSpreadsheet className="w-4 h-4 shrink-0" />
                <span>Registry Reports</span>
              </button>

              <button
                onClick={() => navigate("security")}
                className={`w-full flex items-center gap-3 px-3 py-2 rounded-lg text-xs font-medium transition-all ${
                  activeWorkspace === "security"
                    ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                    : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                }`}
              >
                <ShieldAlert className="w-4 h-4 shrink-0" />
                <span>Security & Audit</span>
              </button>
            </nav>
          </div>
        </div>

        {/* User Profile & Role Switcher */}
        <div className="p-3 border-t border-slate-800/80 bg-[#090d16]">
          <div className="flex items-center justify-between p-2 rounded-lg bg-slate-900/80 border border-slate-800">
                <div className="flex items-center gap-2.5 overflow-hidden">
                  <div className="w-7 h-7 rounded-full bg-emerald-600/30 border border-emerald-500/40 text-emerald-300 flex items-center justify-center font-bold text-xs shrink-0">
                    {user.displayName.charAt(0)}
                  </div>
                  <div className="overflow-hidden">
                    <div className="text-xs font-semibold text-white truncate leading-tight">
                      {user.displayName}
                    </div>
                    <div className="text-[10px] text-emerald-400 font-medium truncate">
                      {user.roles?.join(", ")}
                    </div>
                  </div>
                </div>
                <button
                  onClick={handleLogout}
                  title="Sign Out"
                  aria-label="Sign out"
                  className="text-slate-400 hover:text-rose-400 p-1 rounded transition-colors"
                >
                  <LogOut className="w-3.5 h-3.5" aria-hidden="true" />
                </button>
          </div>

          {/* Latency & Telemetry */}
          <div className="mt-3 flex items-center justify-between text-[10px] text-slate-400 px-1 font-mono">
            <span className="flex items-center gap-1">
              <span className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse" />
              {latencyMs !== null ? `${latencyMs}ms` : "Syncing"}
            </span>
            <span>v1.0.0 (M9)</span>
          </div>
        </div>
      </aside>

      {/* ── Main Application Viewport ── */}
      <div className="flex-1 flex flex-col min-w-0 overflow-y-auto">
        {/* Top Institutional Header Bar */}
        <header className="h-16 px-6 bg-[#0c121e]/90 border-b border-slate-800/80 sticky top-0 z-20 backdrop-blur-md flex items-center justify-between gap-4">
          {/* Breadcrumb & Section Title */}
          <div className="flex items-center gap-2 text-xs">
            <span className="text-slate-400 font-medium">SERVE Digital</span>
            <ChevronRight className="w-3.5 h-3.5 text-slate-400" />
            <span className="text-white font-semibold capitalize">
              {activeWorkspace.replace("-", " ")}
            </span>
          </div>

          {/* Institutional Telemetry & Deep-Links */}
          {isAdministrator && (
          <div className="flex items-center gap-3">
            <a
              href={`${API_ORIGIN}/admin/jobs`}
              target="_blank"
              rel="noreferrer"
              className="hidden lg:flex items-center gap-1 px-2.5 py-1 text-[11px] text-slate-300 hover:text-white bg-slate-800/80 hover:bg-slate-700/80 border border-slate-700 rounded-lg transition-colors"
            >
              <Activity className="w-3 h-3 text-emerald-400" />
              <span>Hangfire</span>
              <ArrowUpRight className="w-3 h-3 text-slate-400" />
            </a>

            <a
              href={`${API_ORIGIN}/openapi/v1.json`}
              target="_blank"
              rel="noreferrer"
              className="hidden lg:flex items-center gap-1 px-2.5 py-1 text-[11px] text-slate-300 hover:text-white bg-slate-800/80 hover:bg-slate-700/80 border border-slate-700 rounded-lg transition-colors"
            >
              <FileCode2 className="w-3 h-3 text-emerald-400" />
              <span>OpenAPI</span>
              <ArrowUpRight className="w-3 h-3 text-slate-400" />
            </a>
          </div>
          )}
        </header>

        {/* ── Dynamic Workspace Contents ── */}
        <main className="p-6 max-w-7xl w-full mx-auto space-y-6 flex-1">
          {/* ───────────────────────────────────────────────────────────── */}
          {/* TAB 1: EXECUTIVE DASHBOARD */}
          {/* ───────────────────────────────────────────────────────────── */}
          {activeWorkspace === "dashboard" && (
            <div className="space-y-6">
              {/* Top Banner */}
              <div className="p-6 bg-linear-to-r from-emerald-950/40 via-slate-900 to-slate-900 border border-emerald-500/20 rounded-2xl flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4">
                <div>
                  <h1 className="text-xl font-bold text-white tracking-tight">
                    Executive Registry Dashboard
                  </h1>
                  <p className="text-xs text-slate-400 mt-1">
                    República Democrática de Timor-Leste · Serviço de Registo e Verificação Empresarial, I.P.
                  </p>
                </div>
                <div className="flex items-center gap-2">
                  <button
                    onClick={loadDashboard}
                    className="flex items-center gap-2 px-3 py-1.5 bg-slate-800 hover:bg-slate-700/80 border border-slate-700 rounded-lg text-xs font-medium text-slate-200 transition-colors"
                  >
                    <RefreshCw className={`w-3.5 h-3.5 ${dashLoading ? "animate-spin text-emerald-400" : ""}`} />
                    <span>Synchronize Telemetry</span>
                  </button>
                  <button
                    onClick={() => navigate("new-registration")}
                    className="flex items-center gap-2 px-3 py-1.5 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg text-xs font-semibold transition-colors shadow-sm"
                  >
                    <PlusCircle className="w-3.5 h-3.5" />
                    <span>Initiate Registration</span>
                  </button>
                </div>
              </div>

              {/* KPI Stat Cards */}
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-medium text-slate-400">Total Cases Initiated</span>
                    <div className="w-7 h-7 rounded-lg bg-blue-500/10 text-blue-400 flex items-center justify-center">
                      <FolderKanban className="w-4 h-4" />
                    </div>
                  </div>
                  <div className="text-2xl font-bold text-white">
                    {dashboard ? dashboard.totalCases : "—"}
                  </div>
                </div>

                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-medium text-slate-400">Commercial Entities</span>
                    <div className="w-7 h-7 rounded-lg bg-emerald-500/10 text-emerald-400 flex items-center justify-center">
                      <Building2 className="w-4 h-4" />
                    </div>
                  </div>
                  <div className="text-2xl font-bold text-emerald-400">
                    {dashboard ? dashboard.totalBusinessRecords : "—"}
                  </div>
                  <div className="text-[11px] text-slate-400">
                    Active legal entities in registry
                  </div>
                </div>

                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-medium text-slate-400">In Progress</span>
                    <div className="w-7 h-7 rounded-lg bg-amber-500/10 text-amber-400 flex items-center justify-center">
                      <Clock className="w-4 h-4" />
                    </div>
                  </div>
                  <div className="text-2xl font-bold text-amber-400">
                    {countCases("Submitted", "CompletenessCheck", "InReview", "AwaitingDecision")}
                  </div>
                  <div className="text-[11px] text-slate-400">
                    Submitted, being checked, in review or awaiting decision
                  </div>
                </div>

                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-medium text-slate-400">Returned for Correction</span>
                    <div className="w-7 h-7 rounded-lg bg-rose-500/10 text-rose-400 flex items-center justify-center">
                      <AlertTriangle className="w-4 h-4" />
                    </div>
                  </div>
                  <div className="text-2xl font-bold text-rose-400">
                    {countCases("ReturnedForCorrection")}
                  </div>
                  <div className="text-[11px] text-slate-400">
                    Awaiting applicant document correction
                  </div>
                </div>
              </div>

              {/* Lifecycle Distribution & Audit Stream */}
              <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
                {/* Funnel Distribution */}
                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-4">
                  <div className="flex items-center justify-between">
                    <h3 className="text-xs font-bold uppercase tracking-wider text-slate-300">
                      Case Lifecycle Funnel
                    </h3>
                    <span className="text-[11px] text-slate-400">Cases by status</span>
                  </div>

                  <div className="space-y-3 pt-2">
                    {CASE_STATUSES.map(({ key, label, bar }) => ({ key, label, color: bar })).map((item) => {
                      const count = dashboard?.casesByStatus?.[item.key] || 0;
                      const total = dashboard?.totalCases || 1;
                      const pct = Math.round((count / total) * 100);
                      return (
                        <div key={item.key} className="space-y-1">
                          <div className="flex justify-between text-xs">
                            <span className="text-slate-300 font-medium">{item.label}</span>
                            <span className="text-slate-400 font-mono text-[11px]">
                              {count} ({pct}%)
                            </span>
                          </div>
                          <div className="w-full bg-slate-900 rounded-full h-1.5 overflow-hidden">
                            <div className={`${item.color} h-1.5 rounded-full`} style={{ width: `${pct}%` }} />
                          </div>
                        </div>
                      );
                    })}
                  </div>
                </div>

                {/* Real-time Audit Trail */}
                <div className="lg:col-span-2 p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-4">
                  <div className="flex items-center justify-between">
                    <div>
                      <h3 className="text-xs font-bold uppercase tracking-wider text-slate-300">
                        Governance Audit Stream
                      </h3>
                      <p className="text-[11px] text-slate-400 font-mono">
                        governance.AuditEvents · Immutable SHA-chained
                      </p>
                    </div>
                    <span className="px-2 py-0.5 rounded text-[10px] bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-medium">
                      Live Telemetry
                    </span>
                  </div>

                  <div className="overflow-x-auto">
                    <table className="w-full text-left text-xs">
                      <thead>
                        <tr className="border-b border-slate-800 text-slate-400">
                          <th className="pb-2 font-semibold">Timestamp</th>
                          <th className="pb-2 font-semibold">Action</th>
                          <th className="pb-2 font-semibold">Entity Type</th>
                          <th className="pb-2 font-semibold">Outcome</th>
                          <th className="pb-2 font-semibold text-right">Actor ID</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-800/60 font-mono text-slate-300">
                        {dashboard?.recentEvents?.map((evt) => (
                          <tr key={evt.id} className="hover:bg-slate-800/30">
                            <td className="py-2.5 text-slate-400 text-[11px]">
                              {new Date(evt.occurredAtUtc).toLocaleTimeString()}
                            </td>
                            <td className="py-2.5 font-semibold text-white">{evt.actionType}</td>
                            <td className="py-2.5 text-slate-400">{evt.targetEntityType}</td>
                            <td className="py-2.5">
                              <span className="px-2 py-0.5 rounded text-[10px] bg-emerald-950 text-emerald-300 border border-emerald-800">
                                {evt.outcome}
                              </span>
                            </td>
                            <td className="py-2.5 text-[11px] text-slate-400 text-right">
                              {evt.actorUserId?.slice(0, 8)}...
                            </td>
                          </tr>
                        ))}
                        {!dashboard?.recentEvents?.length && (
                          <tr>
                            <td colSpan={5} className="py-8 text-center text-slate-400 font-sans">
                              Synchronizing governance audit stream...
                            </td>
                          </tr>
                        )}
                      </tbody>
                    </table>
                  </div>
                </div>
              </div>
            </div>
          )}

          {/* ───────────────────────────────────────────────────────────── */}
          {/* TAB 2: CASE MANAGEMENT WORKSPACE */}
          {/* ───────────────────────────────────────────────────────────── */}
          {activeWorkspace === "cases" && (
            <div className="space-y-5">
              {/* Header & Controls */}
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                <div>
                  <h1 className="text-xl font-bold text-white tracking-tight">
                    Case Management Queue
                  </h1>
                  <p className="text-xs text-slate-400 mt-0.5">
                    Statutory business incorporation dossiers undergoing completeness and legal review
                  </p>
                </div>

                <button
                  onClick={() => navigate("new-registration")}
                  className="flex items-center gap-2 px-3.5 py-2 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg text-xs font-semibold shadow-sm transition-colors self-start"
                >
                  <PlusCircle className="w-3.5 h-3.5" />
                  <span>Initiate New Case</span>
                </button>
              </div>

              {/* Filter Tabs & Search Bar */}
              <div className="p-3 bg-[#0c121e] border border-slate-800/80 rounded-xl flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-1 overflow-x-auto text-xs">
                  {["All", ...CASE_STATUSES.map((s) => s.key)].map((st) => (
                    <button
                      key={st}
                      onClick={() => setCaseFilterStatus(st)}
                      title={caseStatusInfo(st)?.help}
                      className={`px-3 py-1.5 rounded-lg font-medium transition-colors whitespace-nowrap ${
                        caseFilterStatus === st
                          ? "bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 font-semibold"
                          : "text-slate-400 hover:text-slate-200 hover:bg-slate-800/50"
                      }`}
                    >
                      {caseStatusInfo(st)?.label ?? st}
                    </button>
                  ))}
                </div>

                <div className="relative w-full sm:w-64">
                  <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-2.5" />
                  <input
                    type="text"
                    placeholder="Filter by name or ref..."
                    value={caseSearchQuery}
                    onChange={(e) => setCaseSearchQuery(e.target.value)}
                    className="w-full bg-[#080d16] border border-slate-800 rounded-lg pl-8 pr-3 py-1.5 text-xs text-slate-200 placeholder-slate-400 focus:outline-none focus:border-emerald-500/60"
                  />
                </div>
              </div>

              {/* Case Data Table */}
              <div className="bg-[#0c121e] border border-slate-800/80 rounded-xl overflow-hidden shadow-sm">
                <table className="w-full text-left text-xs">
                  <thead className="bg-[#090e18] border-b border-slate-800/80 text-slate-400 font-semibold">
                    <tr>
                      <th className="py-3 px-4">Dossier Reference</th>
                      <th className="py-3 px-4">Proposed Legal Name</th>
                      <th className="py-3 px-4">Classification</th>
                      <th className="py-3 px-4">Status</th>
                      <th className="py-3 px-4">Submission Date</th>
                      <th className="py-3 px-4 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800/60">
                    {filteredCases.map((c) => (
                      <tr key={c.id} className="hover:bg-slate-800/30 transition-colors">
                        <td className="py-3 px-4 font-mono font-semibold text-emerald-400">
                          {c.caseReference}
                        </td>
                        <td className="py-3 px-4 font-semibold text-white">{c.legalName}</td>
                        <td className="py-3 px-4 text-slate-400">{c.businessType}</td>
                        <td className="py-3 px-4">{renderStatusBadge(c.status)}</td>
                        <td className="py-3 px-4 text-slate-400">
                          {c.submittedAtUtc ? new Date(c.submittedAtUtc).toLocaleDateString() : "Unsubmitted"}
                        </td>
                        <td className="py-3 px-4 text-right">
                          <button
                            onClick={() => loadCaseDetail(c.id)}
                            className="inline-flex items-center gap-1.5 px-3 py-1 bg-slate-800 hover:bg-slate-700/80 text-slate-200 font-semibold rounded-lg border border-slate-700 text-xs transition-colors"
                          >
                            <span>Inspect Dossier</span>
                            <ArrowRight className="w-3 h-3 text-slate-400" />
                          </button>
                        </td>
                      </tr>
                    ))}
                    {!filteredCases.length && (
                      <tr>
                        <td colSpan={6} className="py-12 text-center text-slate-400 space-y-2">
                          <FolderKanban className="w-8 h-8 mx-auto text-slate-400" />
                          <div className="font-medium text-slate-400">
                            {casesLoading ? "Loading cases from PostgreSQL database..." : "No matching case dossiers found."}
                          </div>
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>

              {/* Case Dossier Inspector Modal */}
              {selectedCase && (
                <div className="fixed inset-0 z-50 bg-black/80 backdrop-blur-sm flex items-center justify-center p-4 overflow-y-auto">
                  <div className="bg-[#0c121e] border border-slate-700/80 rounded-2xl max-w-4xl w-full max-h-[90vh] overflow-y-auto p-6 shadow-2xl space-y-6">
                    {/* Header */}
                    <div className="flex items-start justify-between border-b border-slate-800 pb-4">
                      <div>
                        <div className="flex items-center gap-3">
                          <h2 className="text-xl font-bold text-white tracking-tight">
                            {selectedCase.legalName}
                          </h2>
                          {renderStatusBadge(selectedCase.status)}
                        </div>
                        <div className="flex items-center gap-3 text-xs text-slate-400 font-mono mt-1">
                          <span>Dossier: {selectedCase.caseReference}</span>
                          <span>·</span>
                          <span>Type: {selectedCase.businessType}</span>
                        </div>
                      </div>
                      <button
                        onClick={() => setSelectedCase(null)}
                        className="text-slate-400 hover:text-white p-1 rounded-lg hover:bg-slate-800"
                      >
                        <X className="w-5 h-5" />
                      </button>
                    </div>

                    {/* Action Feedbacks */}
                    {actionSuccess && (
                      <div className="p-3 bg-emerald-500/10 border border-emerald-500/20 rounded-lg text-emerald-400 text-xs flex items-center gap-2">
                        <CheckCircle2 className="w-4 h-4 shrink-0" />
                        <span>{actionSuccess}</span>
                      </div>
                    )}
                    {actionError && (
                      <div className="p-3 bg-rose-500/10 border border-rose-500/20 rounded-lg text-rose-400 text-xs flex items-center gap-2">
                        <AlertTriangle className="w-4 h-4 shrink-0" />
                        <span>{actionError}</span>
                      </div>
                    )}

                    {/* Dossier Tabs */}
                    <div className="flex border-b border-slate-800 text-xs font-medium">
                      <button
                        onClick={() => setActiveDossierTab("actions")}
                        className={`pb-2.5 px-3 border-b-2 transition-colors ${
                          activeDossierTab === "actions"
                            ? "border-emerald-500 text-emerald-400 font-semibold"
                            : "border-transparent text-slate-400 hover:text-slate-200"
                        }`}
                      >
                        Statutory Verification & Actions
                      </button>
                      <button
                        onClick={() => setActiveDossierTab("history")}
                        className={`pb-2.5 px-3 border-b-2 transition-colors ${
                          activeDossierTab === "history"
                            ? "border-emerald-500 text-emerald-400 font-semibold"
                            : "border-transparent text-slate-400 hover:text-slate-200"
                        }`}
                      >
                        Transition Audit Timeline ({selectedCase.statusHistory?.length || 0})
                      </button>
                    </div>

                    {/* TAB: Actions */}
                    {activeDossierTab === "actions" && (
                      <div className="space-y-4">
                        {/* Where the case is now, and what happens next */}
                        {(() => {
                          const info = caseStatusInfo(selectedCase.status);
                          const latestCorrection =
                            selectedCase.correctionRequests?.[selectedCase.correctionRequests.length - 1];
                          return (
                            <div className="p-4 bg-[#090d16] border border-slate-800 rounded-xl space-y-2 text-xs">
                              <div className="flex items-center gap-2">
                                <span className="text-slate-400">Current stage:</span>
                                {renderStatusBadge(selectedCase.status)}
                              </div>
                              {info && (
                                <>
                                  <p className="text-slate-300">{info.help}</p>
                                  <p className="text-slate-400">
                                    <span className="font-semibold text-slate-300">Next step:</span> {info.next}
                                  </p>
                                </>
                              )}
                              {selectedCase.status === "ReturnedForCorrection" && latestCorrection && (
                                <div className="mt-2 p-3 bg-rose-500/5 border border-rose-500/20 rounded-lg space-y-1.5">
                                  <div className="font-semibold text-rose-300">Requested corrections</div>
                                  <p className="text-slate-300">{latestCorrection.instructions}</p>
                                  <ul className="list-disc pl-4 text-slate-400">
                                    {latestCorrection.items.map((i) => (
                                      <li key={i.id}>
                                        <span className="text-slate-200">{i.fieldOrDocument}:</span> {i.description}
                                      </li>
                                    ))}
                                  </ul>
                                </div>
                              )}
                            </div>
                          );
                        })()}

                        {/* Applicant: submit a draft, or resubmit after correction */}
                        {(selectedCase.status === "Draft" || selectedCase.status === "ReturnedForCorrection") && (
                          <div className="p-4 bg-[#090d16] border border-slate-800 rounded-xl flex items-center justify-between gap-4">
                            <div>
                              <div className="text-xs font-semibold text-white">
                                {selectedCase.status === "Draft" ? "Submit application" : "Resubmit after correction"}
                              </div>
                              <div className="text-[11px] text-slate-400">
                                Sends the application to SERVE for checking.
                              </div>
                            </div>
                            <button
                              disabled={actionLoading}
                              onClick={() => handleSubmitCase(selectedCase.id)}
                              className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-50 text-white font-semibold rounded-lg text-xs transition-colors"
                            >
                              {selectedCase.status === "Draft" ? "Submit" : "Resubmit"}
                            </button>
                          </div>
                        )}

                        {/* Officer: completeness check */}
                        {(selectedCase.status === "Submitted" || selectedCase.status === "CompletenessCheck") && (
                          <fieldset className="p-4 bg-[#090d16] border border-slate-800 rounded-xl space-y-3">
                            <legend className="px-1 text-xs font-bold uppercase tracking-wider text-slate-300">
                              Step 1 · Completeness check
                            </legend>
                            <p className="text-[11px] text-slate-400">
                              Are all required documents present? Complete moves the case to review; incomplete
                              returns it to the applicant.
                            </p>
                            <div className="flex items-center gap-6 text-xs">
                              <label className="flex items-center gap-2 cursor-pointer text-slate-200">
                                <input
                                  type="radio"
                                  name="completenessOutcome"
                                  checked={reviewComplete}
                                  onChange={() => setReviewComplete(true)}
                                  className="accent-emerald-500"
                                />
                                <span>Complete</span>
                              </label>
                              <label className="flex items-center gap-2 cursor-pointer text-slate-200">
                                <input
                                  type="radio"
                                  name="completenessOutcome"
                                  checked={!reviewComplete}
                                  onChange={() => setReviewComplete(false)}
                                  className="accent-rose-500"
                                />
                                <span>Incomplete</span>
                              </label>
                            </div>
                            <label htmlFor="completeness-notes" className="sr-only">
                              Completeness notes
                            </label>
                            <input
                              id="completeness-notes"
                              type="text"
                              maxLength={1000}
                              placeholder="Notes (optional)"
                              value={reviewNotes}
                              onChange={(e) => setReviewNotes(e.target.value)}
                              className="w-full bg-[#070a12] border border-slate-800 rounded-lg p-2.5 text-xs text-slate-200 focus:outline-none focus:border-emerald-500/60"
                            />
                            <button
                              disabled={actionLoading}
                              onClick={handleCompletenessReview}
                              className="px-4 py-2 bg-blue-600 hover:bg-blue-500 disabled:opacity-50 text-white rounded-lg text-xs font-semibold transition-colors"
                            >
                              Record completeness result
                            </button>
                          </fieldset>
                        )}

                        {/* Officer: substantive review */}
                        {selectedCase.status === "InReview" && (
                          <fieldset className="p-4 bg-[#090d16] border border-amber-950/40 rounded-xl space-y-3">
                            <legend className="px-1 text-xs font-bold uppercase tracking-wider text-amber-400">
                              Step 2 · Review
                            </legend>
                            <p className="text-[11px] text-slate-400">
                              Record what you found when examining the application, and your recommendation.
                              The case then waits for a decision.
                            </p>
                            <div>
                              <label htmlFor="review-findings" className="text-[11px] text-slate-400 block mb-1">
                                Findings
                              </label>
                              <textarea
                                id="review-findings"
                                rows={3}
                                maxLength={4000}
                                value={reviewFindings}
                                onChange={(e) => setReviewFindings(e.target.value)}
                                className="w-full bg-[#070a12] border border-slate-800 rounded-lg p-2.5 text-xs text-slate-200"
                              />
                            </div>
                            <div>
                              <label
                                htmlFor="review-recommendation"
                                className="text-[11px] text-slate-400 block mb-1"
                              >
                                Recommendation (optional)
                              </label>
                              <input
                                id="review-recommendation"
                                type="text"
                                maxLength={1000}
                                placeholder="e.g. Approve"
                                value={reviewRecommendation}
                                onChange={(e) => setReviewRecommendation(e.target.value)}
                                className="w-full bg-[#070a12] border border-slate-800 rounded-lg p-2.5 text-xs text-slate-200"
                              />
                            </div>
                            <button
                              disabled={actionLoading || !reviewFindings.trim()}
                              onClick={handleRecordReview}
                              className="px-4 py-2 bg-amber-600 hover:bg-amber-500 disabled:opacity-50 text-white rounded-lg text-xs font-semibold transition-colors"
                            >
                              Record review
                            </button>
                          </fieldset>
                        )}

                        {/* Officer: return for correction (allowed until the review is recorded) */}
                        {(selectedCase.status === "Submitted" ||
                          selectedCase.status === "CompletenessCheck" ||
                          selectedCase.status === "InReview") && (
                          <fieldset className="p-4 bg-[#090d16] border border-rose-950/40 rounded-xl space-y-3">
                            <legend className="px-1 text-xs font-bold uppercase tracking-wider text-rose-400">
                              Return for correction
                            </legend>
                            <p className="text-[11px] text-slate-400">
                              Sends the case back to the applicant with a list of what to fix.
                            </p>
                            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
                              <div>
                                <label htmlFor="correction-field" className="text-[11px] text-slate-400 block mb-1">
                                  Field or document
                                </label>
                                <input
                                  id="correction-field"
                                  type="text"
                                  maxLength={200}
                                  placeholder="e.g. Articles of Incorporation"
                                  value={correctionField}
                                  onChange={(e) => setCorrectionField(e.target.value)}
                                  className="w-full bg-[#070a12] border border-slate-800 rounded-lg p-2.5 text-xs text-slate-200"
                                />
                              </div>
                              <div>
                                <label htmlFor="correction-desc" className="text-[11px] text-slate-400 block mb-1">
                                  What is wrong
                                </label>
                                <input
                                  id="correction-desc"
                                  type="text"
                                  maxLength={1000}
                                  placeholder="e.g. Signature page missing"
                                  value={correctionDesc}
                                  onChange={(e) => setCorrectionDesc(e.target.value)}
                                  className="w-full bg-[#070a12] border border-slate-800 rounded-lg p-2.5 text-xs text-slate-200"
                                />
                              </div>
                              <div className="sm:col-span-2">
                                <label
                                  htmlFor="correction-instructions"
                                  className="text-[11px] text-slate-400 block mb-1"
                                >
                                  Instructions to applicant
                                </label>
                                <textarea
                                  id="correction-instructions"
                                  rows={2}
                                  maxLength={2000}
                                  value={correctionInstructions}
                                  onChange={(e) => setCorrectionInstructions(e.target.value)}
                                  className="w-full bg-[#070a12] border border-slate-800 rounded-lg p-2.5 text-xs text-slate-200"
                                />
                              </div>
                            </div>
                            <button
                              disabled={
                                actionLoading ||
                                !correctionField.trim() ||
                                !correctionDesc.trim() ||
                                !correctionInstructions.trim()
                              }
                              onClick={handleRequestCorrection}
                              className="px-4 py-2 bg-rose-700 hover:bg-rose-600 disabled:opacity-50 text-white rounded-lg text-xs font-semibold transition-colors"
                            >
                              Return to applicant
                            </button>
                          </fieldset>
                        )}

                        {/* Decision (CanRecordDecisions policy: Administrator, RegistrationOfficer) */}
                        {selectedCase.status === "AwaitingDecision" &&
                          (user.roles.includes("Administrator") || user.roles.includes("RegistrationOfficer")) && (
                          <fieldset className="p-4 bg-[#090d16] border border-emerald-950/40 rounded-xl space-y-3">
                            <legend className="px-1 text-xs font-bold uppercase tracking-wider text-emerald-400">
                              Step 3 · Decision
                            </legend>
                            {selectedCase.reviews?.length > 0 && (
                              <div className="p-3 bg-[#070a12] border border-slate-800 rounded-lg text-[11px] space-y-1">
                                <div className="text-slate-400">Reviewer findings</div>
                                <p className="text-slate-200 whitespace-pre-line">
                                  {selectedCase.reviews[selectedCase.reviews.length - 1].findings}
                                </p>
                                {selectedCase.reviews[selectedCase.reviews.length - 1].recommendation && (
                                  <p className="text-slate-400">
                                    Recommendation:{" "}
                                    <span className="text-slate-200">
                                      {selectedCase.reviews[selectedCase.reviews.length - 1].recommendation}
                                    </span>
                                  </p>
                                )}
                              </div>
                            )}
                            <div className="flex items-center gap-6 text-xs">
                              <label className="flex items-center gap-2 cursor-pointer text-slate-200">
                                <input
                                  type="radio"
                                  name="decisionChoice"
                                  value="Approved"
                                  checked={decisionChoice === "Approved"}
                                  onChange={(e) => setDecisionChoice(e.target.value as "Approved")}
                                  className="accent-emerald-500"
                                />
                                <span>Approve</span>
                              </label>
                              <label className="flex items-center gap-2 cursor-pointer text-slate-200">
                                <input
                                  type="radio"
                                  name="decisionChoice"
                                  value="Rejected"
                                  checked={decisionChoice === "Rejected"}
                                  onChange={(e) => setDecisionChoice(e.target.value as "Rejected")}
                                  className="accent-rose-500"
                                />
                                <span>Reject</span>
                              </label>
                            </div>
                            <div>
                              <label htmlFor="decision-reasons" className="text-[11px] text-slate-400 block mb-1">
                                Reasons (recorded on the case)
                              </label>
                              <textarea
                                id="decision-reasons"
                                rows={2}
                                maxLength={2000}
                                value={decisionJustification}
                                onChange={(e) => setDecisionJustification(e.target.value)}
                                className="w-full bg-[#070a12] border border-slate-800 rounded-lg p-2.5 text-xs text-slate-200 focus:outline-none focus:border-emerald-500/60"
                              />
                            </div>
                            <button
                              disabled={actionLoading || !decisionJustification.trim()}
                              onClick={handleRecordDecision}
                              className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-50 text-white rounded-lg text-xs font-semibold transition-colors"
                            >
                              Record decision
                            </button>
                          </fieldset>
                        )}

                        {/* 5. Generate Provisional Certificate */}
                        <div className="p-4 bg-[#090d16] border border-slate-800 rounded-xl flex items-center justify-between gap-4">
                          <div>
                            <div className="text-xs font-semibold text-white">
                              Official Provisional Certificate
                            </div>
                            <div className="text-[11px] text-slate-400">
                              Generates provisional summary certificate with bilingual disclaimer (Doc 07 §12).
                            </div>
                          </div>
                          <button
                            disabled={actionLoading}
                            onClick={() => handleGenerateProvisional(selectedCase.id)}
                            className="px-4 py-2 bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold rounded-lg text-xs transition-colors flex items-center gap-1.5"
                          >
                            <FileText className="w-3.5 h-3.5" />
                            <span>Issue Certificate</span>
                          </button>
                        </div>
                      </div>
                    )}

                    {/* TAB: History */}
                    {activeDossierTab === "history" && (
                      <div className="space-y-3">
                        {selectedCase.statusHistory?.map((h) => (
                          <div
                            key={h.id}
                            className="p-3 bg-[#090d16] border border-slate-800 rounded-xl flex items-center justify-between text-xs"
                          >
                            <div className="space-y-1">
                              <div className="flex items-center gap-2">
                                <span className="font-semibold text-slate-400">{h.fromStatus}</span>
                                <ArrowRight className="w-3 h-3 text-slate-400" />
                                <span className="font-bold text-emerald-400">{h.toStatus}</span>
                              </div>
                              {h.reason && (
                                <div className="text-[11px] text-slate-400">Reason: {h.reason}</div>
                              )}
                            </div>
                            <div className="text-right text-[11px] text-slate-400 font-mono">
                              <div>{new Date(h.changedAtUtc).toLocaleString()}</div>
                              <div className="text-[10px]">Actor: {h.changedByUserId?.slice(0, 8) || "System"}...</div>
                            </div>
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                </div>
              )}
            </div>
          )}

          {/* ───────────────────────────────────────────────────────────── */}
          {/* TAB 3: NEW REGISTRATION WIZARD */}
          {/* ───────────────────────────────────────────────────────────── */}
          {activeWorkspace === "new-registration" && (
            <div className="max-w-2xl mx-auto space-y-6">
              <div>
                <h1 className="text-xl font-bold text-white tracking-tight">
                  Initiate New Business Incorporation
                </h1>
                <p className="text-xs text-slate-400 mt-1">
                  National commercial registry intake with real-time statutory name collision validation
                </p>
              </div>

              {caseSubmitMsg && (
                <div
                  className={`p-4 rounded-xl border text-xs flex items-center gap-3 ${
                    caseSubmitMsg.type === "success"
                      ? "bg-emerald-500/10 border-emerald-500/20 text-emerald-400"
                      : "bg-rose-500/10 border-rose-500/20 text-rose-400"
                  }`}
                >
                  {caseSubmitMsg.type === "success" ? (
                    <CheckCircle2 className="w-5 h-5 shrink-0" />
                  ) : (
                    <AlertTriangle className="w-5 h-5 shrink-0" />
                  )}
                  <span>{caseSubmitMsg.text}</span>
                </div>
              )}

              <form
                onSubmit={handleCreateCase}
                className="p-6 bg-[#0c121e] border border-slate-800/80 rounded-2xl space-y-5"
              >
                {/* Legal Name Field */}
                <div>
                  <label className="text-xs font-semibold text-slate-300 block mb-1.5">
                    Proposed Commercial Firm Name (Firma Comercial) *
                  </label>
                  <div className="relative">
                    <input
                      type="text"
                      required
                      placeholder="e.g. Timor Solar Energy Lda"
                      value={newLegalName}
                      onChange={(e) => setNewLegalName(e.target.value)}
                      className="w-full bg-[#080d16] border border-slate-800 rounded-xl p-3 text-xs text-white placeholder-slate-400 focus:outline-none focus:border-emerald-500 pr-10"
                    />
                    {dupChecking && (
                      <span className="absolute right-3.5 top-3 text-xs text-slate-400 animate-spin">
                        <RefreshCw className="w-3.5 h-3.5" />
                      </span>
                    )}
                  </div>

                  {/* Duplicate Check Alerts */}
                  {visibleDuplicates.length > 0 && (
                    <div className="mt-2.5 p-3 bg-amber-500/10 border border-amber-500/20 rounded-xl text-amber-300 text-xs flex items-start gap-2">
                      <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
                      <div>
                        <strong>Statutory Conflict Warning:</strong> Potential collision with existing
                        registered entity: <em>{visibleDuplicates.join(", ")}</em>. Name review required.
                      </div>
                    </div>
                  )}
                  {dupCheckEnabled && !dupChecking && visibleDuplicates.length === 0 && (
                    <div className="mt-2 text-[11px] text-emerald-400 flex items-center gap-1.5 font-medium">
                      <Check className="w-3.5 h-3.5" />
                      <span>Commercial firm name is available for registration.</span>
                    </div>
                  )}
                </div>

                {/* Business Legal Structure Selector */}
                <div>
                  <label className="text-xs font-semibold text-slate-300 block mb-1.5">
                    Legal Entity Classification (Forma Jurídica) *
                  </label>
                  <select
                    value={newBusinessType}
                    onChange={(e) => setNewBusinessType(e.target.value)}
                    className="w-full bg-[#080d16] border border-slate-800 rounded-xl p-3 text-xs text-white focus:outline-none focus:border-emerald-500"
                  >
                    <option value="LimitedLiabilityCompany">
                      Sociedade por Quotas (Lda) — Limited Liability Company
                    </option>
                    <option value="SoleTrader">
                      Empresário em Nome Individual (ENI) — Sole Trader
                    </option>
                    <option value="PublicLimitedCompany">
                      Sociedade Anónima (S.A.) — Public Limited Corporation
                    </option>
                    <option value="Partnership">
                      Sociedade em Nome Colectivo — Commercial Partnership
                    </option>
                    <option value="NonGovernmentalOrganisation">
                      Organização Não Governamental (ONG) — NGO
                    </option>
                    <option value="GovernmentAgency">
                      Entidade Pública / Agência Governamental — Public Body
                    </option>
                  </select>
                </div>

                {/* Statutory Regulatory Banner */}
                <div className="p-4 bg-[#080d16] border border-slate-800/80 rounded-xl text-xs text-slate-400 space-y-1.5">
                  <div className="font-semibold text-slate-300 flex items-center gap-1.5">
                    <Shield className="w-3.5 h-3.5 text-emerald-400" />
                    <span>Statutory Compliance Notice:</span>
                  </div>
                  <p className="leading-relaxed">
                    Upon docket creation, an institutional reference code (e.g. SRV-2026-XXXXX) is generated.
                    The dossier will transition to formal completeness examination under Decree-Law No. 16/2017.
                  </p>
                </div>

                <button
                  type="submit"
                  disabled={caseSubmitting}
                  className="w-full py-3 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-50 text-white font-semibold text-xs rounded-xl transition-colors flex items-center justify-center gap-2 shadow-sm"
                >
                  <PlusCircle className="w-4 h-4" />
                  <span>{caseSubmitting ? "Opening Dossier in Registry..." : "Create Case Dossier in Registry"}</span>
                </button>
              </form>
            </div>
          )}

          {/* ───────────────────────────────────────────────────────────── */}
          {/* TAB 4: COMMERCIAL REGISTER */}
          {/* ───────────────────────────────────────────────────────────── */}
          {activeWorkspace === "registry" && (
            <div className="space-y-5">
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                <div>
                  <h1 className="text-xl font-bold text-white tracking-tight">
                    Official Commercial Register
                  </h1>
                  <p className="text-xs text-slate-400 mt-0.5">
                    National commercial registry entries, CAE economic activities, and field-level material audit history
                  </p>
                </div>

                <div className="relative w-full sm:w-72">
                  <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-2.5" />
                  <input
                    type="text"
                    placeholder="Search by name or number..."
                    value={recordSearch}
                    onChange={(e) => setRecordSearch(e.target.value)}
                    className="w-full bg-[#0c121e] border border-slate-800 rounded-lg pl-8 pr-3 py-1.5 text-xs text-slate-200 placeholder-slate-400 focus:outline-none focus:border-emerald-500/60"
                  />
                </div>
              </div>

              {/* Records Table */}
              <div className="bg-[#0c121e] border border-slate-800/80 rounded-xl overflow-hidden shadow-sm">
                <table className="w-full text-left text-xs">
                  <thead className="bg-[#090e18] border-b border-slate-800/80 text-slate-400 font-semibold">
                    <tr>
                      <th className="py-3 px-4">Business Registration No.</th>
                      <th className="py-3 px-4">Legal Commercial Name</th>
                      <th className="py-3 px-4">Forma Jurídica</th>
                      <th className="py-3 px-4">Registry Status</th>
                      <th className="py-3 px-4">Registration Date</th>
                      <th className="py-3 px-4 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800/60">
                    {records.map((r) => (
                      <tr key={r.id} className="hover:bg-slate-800/30 transition-colors">
                        <td className="py-3 px-4 font-mono font-semibold text-emerald-400">
                          {r.businessNumber}
                        </td>
                        <td className="py-3 px-4 font-semibold text-white">{r.legalName}</td>
                        <td className="py-3 px-4 text-slate-400">{r.businessType}</td>
                        <td className="py-3 px-4">{renderStatusBadge(r.status)}</td>
                        <td className="py-3 px-4 text-slate-400">
                          {new Date(r.createdAtUtc).toLocaleDateString()}
                        </td>
                        <td className="py-3 px-4 text-right">
                          <button
                            onClick={() => loadRecordDetail(r.id)}
                            className="inline-flex items-center gap-1.5 px-3 py-1 bg-slate-800 hover:bg-slate-700/80 text-slate-200 font-semibold rounded-lg border border-slate-700 text-xs transition-colors"
                          >
                            <span>Inspect Record</span>
                            <ArrowRight className="w-3 h-3 text-slate-400" />
                          </button>
                        </td>
                      </tr>
                    ))}
                    {!records.length && (
                      <tr>
                        <td colSpan={6} className="py-12 text-center text-slate-400 space-y-2">
                          <Building className="w-8 h-8 mx-auto text-slate-400" />
                          <div className="font-medium text-slate-400">
                            {recordsLoading ? "Loading records from database..." : "No business records located in commercial register."}
                          </div>
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>

              {/* Record Detail Modal */}
              {selectedRecord && (
                <div className="fixed inset-0 z-50 bg-black/80 backdrop-blur-sm flex items-center justify-center p-4 overflow-y-auto">
                  <div className="bg-[#0c121e] border border-slate-700/80 rounded-2xl max-w-4xl w-full max-h-[90vh] overflow-y-auto p-6 shadow-2xl space-y-6">
                    <div className="flex items-start justify-between border-b border-slate-800 pb-4">
                      <div>
                        <div className="flex items-center gap-3">
                          <h2 className="text-xl font-bold text-white tracking-tight">
                            {selectedRecord.legalName}
                          </h2>
                          {renderStatusBadge(selectedRecord.status)}
                        </div>
                        <div className="flex items-center gap-3 text-xs text-slate-400 font-mono mt-1">
                          <span>Registration No: {selectedRecord.businessNumber}</span>
                          <span>·</span>
                          <span>ID: {selectedRecord.id}</span>
                        </div>
                      </div>
                      <button
                        onClick={() => setSelectedRecord(null)}
                        className="text-slate-400 hover:text-white p-1 rounded-lg hover:bg-slate-800"
                      >
                        <X className="w-5 h-5" />
                      </button>
                    </div>

                    {/* CAE Activities */}
                    <div className="space-y-2">
                      <h3 className="text-xs font-bold uppercase tracking-wider text-slate-300">
                        Classificação de Actividades Económicas (CAE)
                      </h3>
                      <div className="p-3 bg-[#090d16] border border-slate-800 rounded-xl space-y-2">
                        {activities.map((a) => (
                          <div key={a.id} className="flex items-center justify-between text-xs">
                            <span className="font-mono text-emerald-400 font-semibold">{a.activityCode}</span>
                            <span className="text-slate-300 font-medium">{a.description}</span>
                            <span className="text-[11px] text-slate-400">
                              {a.isPrimary ? "(Primary Sector)" : "(Secondary Sector)"}
                            </span>
                          </div>
                        ))}
                        {!activities.length && (
                          <div className="text-xs text-slate-400 text-center py-2">
                            No CAE activities registered.
                          </div>
                        )}
                      </div>
                    </div>

                    {/* Legal Representatives */}
                    <div className="space-y-2">
                      <h3 className="text-xs font-bold uppercase tracking-wider text-slate-300">
                        Legal Representatives & Managing Directors
                      </h3>
                      <div className="p-3 bg-[#090d16] border border-slate-800 rounded-xl space-y-2">
                        {reps.map((rep) => (
                          <div key={rep.id} className="flex items-center justify-between text-xs">
                            <span className="text-white font-semibold">{rep.fullName}</span>
                            <span className="text-slate-400">{rep.role}</span>
                            <span className="text-slate-400 font-mono">{rep.identificationNumber}</span>
                          </div>
                        ))}
                        {!reps.length && (
                          <div className="text-xs text-slate-400 text-center py-2">
                            No legal representatives registered.
                          </div>
                        )}
                      </div>
                    </div>

                    {/* Field-level Material Audit History */}
                    <div className="space-y-2">
                      <h3 className="text-xs font-bold uppercase tracking-wider text-slate-300">
                        Field-Level Material Audit Trail
                      </h3>
                      <div className="space-y-2">
                        {selectedRecord.history?.map((h) => (
                          <div
                            key={h.id}
                            className="p-3 bg-[#090d16] border border-slate-800 rounded-xl text-xs space-y-1"
                          >
                            <div className="flex items-center justify-between">
                              <span className="font-semibold text-emerald-400">
                                Modified Field: {h.fieldName}
                              </span>
                              <span className="text-slate-400 font-mono text-[11px]">
                                {new Date(h.changedAtUtc).toLocaleString()}
                              </span>
                            </div>
                            <div className="text-slate-300">
                              Changed from <span className="line-through text-slate-400">{h.oldValue || "null"}</span>{" "}
                              to <span className="font-bold text-white">{h.newValue}</span>
                            </div>
                            {h.changeReason && (
                              <div className="text-[11px] text-slate-400 italic">
                                Legal Ground: {h.changeReason}
                              </div>
                            )}
                          </div>
                        ))}
                        {!selectedRecord.history?.length && (
                          <div className="text-xs text-slate-400 text-center py-2">
                            No material modifications recorded.
                          </div>
                        )}
                      </div>
                    </div>
                  </div>
                </div>
              )}
            </div>
          )}

          {/* ───────────────────────────────────────────────────────────── */}
          {/* TAB 5: DOCUMENT VAULT */}
          {/* ───────────────────────────────────────────────────────────── */}
          {activeWorkspace === "documents" && (
            <div className="space-y-6">
              <div>
                <h1 className="text-xl font-bold text-white tracking-tight">
                  Document Vault & Cryptographic Verification
                </h1>
                <p className="text-xs text-slate-400 mt-0.5">
                  Secure file archive with SHA256 integrity checks, statutory whitelist enforcement, and version control
                </p>
              </div>

              {/* Upload Card */}
              <form
                onSubmit={handleUploadDocument}
                className="p-6 bg-[#0c121e] border border-slate-800/80 rounded-2xl space-y-4"
              >
                <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-slate-300">
                  <UploadCloud className="w-4 h-4 text-emerald-400" />
                  <span>Upload Statutory Dossier File</span>
                </div>

                {docMessage && (
                  <div
                    className={`p-3 rounded-lg text-xs flex items-center gap-2 ${
                      docMessage.type === "success"
                        ? "bg-emerald-500/10 border border-emerald-500/20 text-emerald-400"
                        : "bg-rose-500/10 border border-rose-500/20 text-rose-400"
                    }`}
                  >
                    <CheckCircle2 className="w-4 h-4 shrink-0" />
                    <span>{docMessage.text}</span>
                  </div>
                )}

                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 text-xs">
                  <div>
                    <label htmlFor="upload-title" className="text-[11px] text-slate-400 block mb-1">
                      Document Title
                    </label>
                    <input
                      id="upload-title"
                      type="text"
                      maxLength={200}
                      placeholder="Defaults to file name"
                      value={uploadTitle}
                      onChange={(e) => setUploadTitle(e.target.value)}
                      className="w-full bg-[#080d16] border border-slate-800 rounded-lg p-2.5 text-xs text-white"
                    />
                  </div>

                  <div>
                    <label htmlFor="upload-doc-type" className="text-[11px] text-slate-400 block mb-1">
                      Document Classification
                    </label>
                    <select
                      id="upload-doc-type"
                      value={uploadDocType}
                      onChange={(e) => setUploadDocType(e.target.value)}
                      className="w-full bg-[#080d16] border border-slate-800 rounded-lg p-2.5 text-xs text-white"
                    >
                      {DOCUMENT_TYPES.map((t) => (
                        <option key={t.value} value={t.value}>
                          {t.label}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div>
                    <label className="text-[11px] text-slate-400 block mb-1">
                      Associated Case ID (Optional)
                    </label>
                    <input
                      type="text"
                      placeholder="e.g. Case GUID..."
                      value={uploadCaseId}
                      onChange={(e) => setUploadCaseId(e.target.value)}
                      className="w-full bg-[#080d16] border border-slate-800 rounded-lg p-2.5 text-xs text-white"
                    />
                  </div>

                  <div>
                    <label className="text-[11px] text-slate-400 block mb-1">
                      Select File (Max 10 MB)
                    </label>
                    <input
                      type="file"
                      required
                      onChange={(e) => setSelectedFile(e.target.files?.[0] || null)}
                      className="w-full bg-[#080d16] border border-slate-800 rounded-lg p-2 text-xs text-slate-300"
                    />
                  </div>
                </div>

                <button
                  type="submit"
                  className="px-4 py-2.5 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg text-xs font-semibold shadow-sm transition-colors flex items-center gap-2"
                >
                  <UploadCloud className="w-3.5 h-3.5" />
                  <span>Ingest & Verify SHA256 Checksum</span>
                </button>
              </form>

              {/* Ingested Documents Table */}
              <div className="bg-[#0c121e] border border-slate-800/80 rounded-xl overflow-hidden shadow-sm">
                <table className="w-full text-left text-xs">
                  <thead className="bg-[#090e18] border-b border-slate-800/80 text-slate-400 font-semibold">
                    <tr>
                      <th className="py-3 px-4">Filename</th>
                      <th className="py-3 px-4">Classification</th>
                      <th className="py-3 px-4">SHA256 Checksum</th>
                      <th className="py-3 px-4">Size</th>
                      <th className="py-3 px-4 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-800/60 font-mono">
                    {documents.map((d) => (
                      <tr key={d.id} className="hover:bg-slate-800/30 transition-colors">
                        <td className="py-3 px-4 font-sans">
                          <div className="font-semibold text-white">{d.title}</div>
                          <div className="text-[11px] text-slate-400">
                            {d.latestFileName ?? "—"} · v{d.latestVersionNumber}
                          </div>
                        </td>
                        <td className="py-3 px-4 font-sans text-slate-400">{d.documentType}</td>
                        <td className="py-3 px-4 text-slate-400 text-[11px]">
                          {d.latestSha256Checksum ? (
                            <div className="flex items-center gap-1.5">
                              <span title={d.latestSha256Checksum}>
                                {d.latestSha256Checksum.slice(0, 16)}...
                              </span>
                              <button
                                onClick={() => copyToClipboard(d.latestSha256Checksum!, d.id)}
                                title="Copy SHA256"
                                aria-label="Copy SHA256 checksum"
                                className="text-slate-400 hover:text-white"
                              >
                                {copiedChecksum === d.id ? (
                                  <Check className="w-3 h-3 text-emerald-400" aria-hidden="true" />
                                ) : (
                                  <Copy className="w-3 h-3" aria-hidden="true" />
                                )}
                              </button>
                            </div>
                          ) : (
                            "—"
                          )}
                        </td>
                        <td className="py-3 px-4 text-slate-400 font-sans">
                          {d.latestFileSizeBytes != null
                            ? `${(d.latestFileSizeBytes / 1024).toFixed(1)} KB`
                            : "—"}
                        </td>
                        <td className="py-3 px-4 text-right">
                          <a
                            href={`/api/v1/documents/${d.id}/download`}
                            download
                            className="inline-flex items-center gap-1 px-2.5 py-1 bg-slate-800 hover:bg-slate-700/80 text-slate-200 font-sans font-semibold rounded text-xs transition-colors"
                          >
                            <Download className="w-3 h-3" />
                            <span>Download</span>
                          </a>
                        </td>
                      </tr>
                    ))}
                    {!documents.length && (
                      <tr>
                        <td colSpan={5} className="py-12 text-center text-slate-400 font-sans">
                          {docLoading ? "Loading documents..." : "No documents ingested in vault."}
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
            </div>
          )}

          {/* ───────────────────────────────────────────────────────────── */}
          {/* TAB 6: REGULATORY REPORTS */}
          {/* ───────────────────────────────────────────────────────────── */}
          {activeWorkspace === "reports" && (
            <div className="space-y-6">
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                <div>
                  <h1 className="text-xl font-bold text-white tracking-tight">
                    Regulatory Reports & Statistical Exports
                  </h1>
                  <p className="text-xs text-slate-400 mt-0.5">
                    Official registry reporting, case throughput metrics, and CSV exports for Ministry stakeholders
                  </p>
                </div>

                <a
                  href="/api/v1/reports/cases/export"
                  download="serve_cases_export.csv"
                  className="inline-flex items-center gap-2 px-3.5 py-2 bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg text-xs font-semibold shadow-sm transition-colors self-start"
                >
                  <Download className="w-3.5 h-3.5" />
                  <span>Export Full Registry CSV</span>
                </a>
              </div>

              {/* Report Summary Cards */}
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-2">
                  <div className="text-xs font-medium text-slate-400">Total Statutory Submissions</div>
                  <div className="text-2xl font-bold text-white">{dashboard ? dashboard.totalCases : "—"}</div>
                  <div className="text-[11px] text-slate-400">All time</div>
                </div>

                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-2">
                  <div className="text-xs font-medium text-slate-400">Approval Throughput Rate</div>
                  <div className="text-2xl font-bold text-emerald-400">
                    {dashboard?.totalCases
                      ? Math.round(
                          ((dashboard.casesByStatus?.Approved || 0) / dashboard.totalCases) * 100
                        )
                      : "—"}
                    %
                  </div>
                  <div className="text-[11px] text-slate-400">Share of all cases approved</div>
                </div>

                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-2">
                  <div className="text-xs font-medium text-slate-400">Recent Audit Events</div>
                  <div className="text-2xl font-bold text-blue-400">
                    {dashboard ? dashboard.recentEvents.length : "—"}
                  </div>
                  <div className="text-[11px] text-slate-400">Latest entries in the audit log</div>
                </div>
              </div>
            </div>
          )}

          {/* ───────────────────────────────────────────────────────────── */}
          {/* TAB 7: SECURITY & HARDENING */}
          {/* ───────────────────────────────────────────────────────────── */}
          {activeWorkspace === "security" && (
            <div className="space-y-6">
              <div>
                <h1 className="text-xl font-bold text-white tracking-tight">
                  Security, Resilience & Operational Telemetry
                </h1>
                <p className="text-xs text-slate-400 mt-0.5">
                  Hardened defenses, rate-limiting policies, defensive headers, and automated database backups
                </p>
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                {/* Rate Limiting & Lockout */}
                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-slate-300">
                    <Shield className="w-4 h-4 text-emerald-400" />
                    <span>Identity Defense & Rate Limiting</span>
                  </div>
                  <div className="space-y-2 text-xs">
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Auth Limiter Policy:</span>
                      <strong className="text-white font-mono">30 req/min (IP-partitioned)</strong>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Account Lockout Threshold:</span>
                      <strong className="text-rose-400 font-mono">5 failed attempts</strong>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Lockout Duration:</span>
                      <strong className="text-white font-mono">15 minutes</strong>
                    </div>
                  </div>
                </div>

                {/* HTTP Security Headers */}
                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-slate-300">
                    <Lock className="w-4 h-4 text-blue-400" />
                    <span>Defensive HTTP Headers (Middleware)</span>
                  </div>
                  <div className="space-y-2 text-xs">
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Content-Security-Policy:</span>
                      <strong className="text-emerald-400">Enforced</strong>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">X-Frame-Options:</span>
                      <strong className="text-emerald-400">DENY</strong>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">X-Content-Type-Options:</span>
                      <strong className="text-emerald-400">nosniff</strong>
                    </div>
                  </div>
                </div>

                {/* Database & Persistence */}
                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-slate-300">
                    <Database className="w-4 h-4 text-emerald-400" />
                    <span>Database Configuration (Port 5432)</span>
                  </div>
                  <div className="space-y-2 text-xs">
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Engine:</span>
                      <strong className="text-white">PostgreSQL 14 (Native Windows Service)</strong>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Connection Pool:</span>
                      <strong className="text-white font-mono">Max 50 / Idle 15s / Timeout 30s</strong>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">FK Index Coverage:</span>
                      <strong className="text-emerald-400">100% (58 indexes across 6 schemas)</strong>
                    </div>
                  </div>
                </div>

                {/* Automated Backup Scripts */}
                <div className="p-5 bg-[#0c121e] border border-slate-800/80 rounded-xl space-y-3">
                  <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-slate-300">
                    <Server className="w-4 h-4 text-amber-400" />
                    <span>Disaster Recovery Automation</span>
                  </div>
                  <div className="space-y-2 text-xs">
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Backup Script:</span>
                      <code className="text-emerald-400 font-mono">./scripts/backup.ps1</code>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Restore Script:</span>
                      <code className="text-emerald-400 font-mono">./scripts/restore.ps1</code>
                    </div>
                    <div className="flex justify-between p-2.5 bg-[#080d16] rounded-lg border border-slate-800/80">
                      <span className="text-slate-400">Artifact Format:</span>
                      <strong className="text-white font-mono">pg_dump custom format (-Fc)</strong>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          )}
        </main>
      </div>
    </div>
  );
}
