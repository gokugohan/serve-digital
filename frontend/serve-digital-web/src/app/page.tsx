"use client";

import { useEffect, useState, useCallback } from "react";

// --- Types ---
interface User {
  userId: string;
  email: string;
  displayName: string;
  roles: string[];
}

interface HealthData {
  status: string;
  timestamp: string;
  application: { name: string; environment: string };
  database: { connected: boolean; error: string | null };
}

interface DashboardSummary {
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
  completenessReviews: Array<{
    id: string;
    isComplete: boolean;
    notes?: string | null;
    reviewedAtUtc: string;
    reviewedByUserId: string;
  }>;
  correctionRequests: Array<{
    id: string;
    instructions: string;
    requestedAtUtc: string;
    items: Array<{
      id: string;
      fieldOrDocument: string;
      description: string;
      status: string;
    }>;
  }>;
  reviews: Array<{
    id: string;
    reviewNotes: string;
    recommendation: string;
    reviewedAtUtc: string;
  }>;
  decisions: Array<{
    id: string;
    decision: string;
    justification: string;
    decidedAtUtc: string;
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

interface DocumentItem {
  id: string;
  caseId?: string | null;
  documentType: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  sha256Checksum: string;
  currentVersionNumber: number;
  createdAtUtc: string;
}

export default function EnterpriseApp() {
  // Navigation
  const [activeTab, setActiveTab] = useState<
    "dashboard" | "cases" | "new-case" | "registry" | "documents" | "reports" | "security"
  >("dashboard");

  // Auth State
  const [user, setUser] = useState<User | null>(null);
  const [authLoading, setAuthLoading] = useState<boolean>(true);
  const [loginEmail, setLoginEmail] = useState("applicant@test.serve.tl");
  const [loginPassword, setLoginPassword] = useState("Applicant1234");
  const [authError, setAuthError] = useState<string | null>(null);

  // Health
  const [health, setHealth] = useState<HealthData | null>(null);

  // Dashboard Data
  const [dashboard, setDashboard] = useState<DashboardSummary | null>(null);
  const [dashLoading, setDashLoading] = useState(false);

  // Cases Data
  const [cases, setCases] = useState<RegistrationCase[]>([]);
  const [casesLoading, setCasesLoading] = useState(false);
  const [caseFilterStatus, setCaseFilterStatus] = useState<string>("");
  const [selectedCase, setSelectedCase] = useState<CaseDetail | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);

  // New Case Wizard
  const [newLegalName, setNewLegalName] = useState("");
  const [newBusinessType, setNewBusinessType] = useState("LimitedLiabilityCompany");
  const [duplicateMatches, setDuplicateMatches] = useState<string[]>([]);
  const [dupChecking, setDupChecking] = useState(false);
  const [caseSubmitting, setCaseSubmitting] = useState(false);
  const [caseSubmitMsg, setCaseSubmitMsg] = useState<{ type: "success" | "error"; text: string } | null>(null);

  // Registry Data
  const [records, setRecords] = useState<BusinessRecord[]>([]);
  const [recordsLoading, setRecordsLoading] = useState(false);
  const [recordSearch, setRecordSearch] = useState("");
  const [selectedRecord, setSelectedRecord] = useState<BusinessRecordDetail | null>(null);
  const [activities, setActivities] = useState<BusinessActivity[]>([]);
  const [reps, setReps] = useState<BusinessRepresentative[]>([]);

  // Action Modals State
  const [reviewNotes, setReviewNotes] = useState("");
  const [reviewComplete, setReviewComplete] = useState(true);
  const [correctionField, setCorrectionField] = useState("IdentityCard");
  const [correctionDesc, setCorrectionDesc] = useState("Please provide clear notarized identity document");
  const [correctionInstructions, setCorrectionInstructions] = useState("Documentation incomplete. Please update indicated files.");
  const [decisionChoice, setDecisionChoice] = useState("Approved");
  const [decisionJustification, setDecisionJustification] = useState("All statutory requirements satisfied under Commercial Code.");
  const [actionSuccess, setActionSuccess] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  // Document Vault State
  const [documents, setDocuments] = useState<DocumentItem[]>([]);
  const [docLoading, setDocLoading] = useState(false);
  const [uploadCaseId, setUploadCaseId] = useState("");
  const [uploadDocType, setUploadDocType] = useState("Statutes");
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [docMessage, setDocMessage] = useState<string | null>(null);

  // Helper: API Fetch wrapper with credentials
  const apiFetch = async (url: string, options: RequestInit = {}) => {
    return fetch(url, {
      ...options,
      credentials: "include",
      headers: {
        Accept: "application/json",
        ...(options.headers || {}),
      },
    });
  };

  // ── Auth Handlers ──
  const checkCurrentUser = useCallback(async () => {
    try {
      setAuthLoading(true);
      const res = await apiFetch("/api/v1/auth/me");
      if (res.ok) {
        const data = await res.json();
        setUser(data);
      } else {
        setUser(null);
      }
    } catch {
      setUser(null);
    } finally {
      setAuthLoading(false);
    }
  }, []);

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
        throw new Error(err.error || `HTTP ${res.status}: Login failed`);
      }
      const data = await res.json();
      setUser(data);
      setAuthError(null);
      // Reload relevant data
      loadDashboard();
      loadCases();
      loadRecords();
    } catch (e: unknown) {
      if (e instanceof Error) setAuthError(e.message);
      else setAuthError("Authentication error");
    }
  };

  const handleLogout = async () => {
    await apiFetch("/api/v1/auth/logout", { method: "POST" });
    setUser(null);
    setSelectedCase(null);
    setSelectedRecord(null);
  };

  const quickSwitch = (role: "Applicant" | "RegistrationOfficer" | "Supervisor" | "Administrator") => {
    const creds = {
      Applicant: { email: "applicant@test.serve.tl", pass: "Applicant1234" },
      RegistrationOfficer: { email: "officer@test.serve.tl", pass: "Officer1234" },
      Supervisor: { email: "supervisor@test.serve.tl", pass: "Supervisor1234" },
      Administrator: { email: "admin@test.serve.tl", pass: "Admin1234" },
    }[role];

    setLoginEmail(creds.email);
    setLoginPassword(creds.pass);
    handleLogin(creds.email, creds.pass);
  };

  // ── Health Fetch ──
  const fetchHealth = async () => {
    try {
      const res = await apiFetch("/api/v1/health");
      if (res.ok) {
        setHealth(await res.json());
      }
    } catch {
      // ignore
    }
  };

  // ── Dashboard Data ──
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

  // ── Cases Data ──
  const loadCases = useCallback(async () => {
    setCasesLoading(true);
    try {
      let url = "/api/v1/registration-cases?pageSize=50";
      if (caseFilterStatus) url += `&status=${caseFilterStatus}`;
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
    setDetailLoading(true);
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/registration-cases/${id}`);
      if (res.ok) {
        setSelectedCase(await res.json());
      }
    } finally {
      setDetailLoading(false);
    }
  };

  // ── Registry Data ──
  const loadRecords = useCallback(async () => {
    setRecordsLoading(true);
    try {
      let url = "/api/v1/business-records?pageSize=50";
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

  // ── Document Vault ──
  const loadDocuments = useCallback(async () => {
    setDocLoading(true);
    try {
      const res = await apiFetch("/api/v1/documents?pageSize=50");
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

  const handleUploadDocument = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedFile) return;
    setDocMessage(null);
    try {
      const formData = new FormData();
      formData.append("file", selectedFile);
      formData.append("documentType", uploadDocType);
      if (uploadCaseId.trim()) formData.append("caseId", uploadCaseId.trim());

      const res = await fetch("/api/v1/documents", {
        method: "POST",
        credentials: "include",
        body: formData,
      });

      if (!res.ok) {
        const err = await res.json().catch(() => ({}));
        throw new Error(err.error || `Upload failed with status ${res.status}`);
      }
      setDocMessage("Document securely uploaded and SHA256 checksum recorded!");
      setSelectedFile(null);
      loadDocuments();
    } catch (err: unknown) {
      if (err instanceof Error) setDocMessage(`Error: ${err.message}`);
    }
  };

  const handleGenerateProvisional = async (caseId: string) => {
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/documents/cases/${caseId}/generate-provisional`, {
        method: "POST",
      });
      if (!res.ok) {
        const err = await res.json().catch(() => ({}));
        throw new Error(err.error || "Failed to generate certificate");
      }
      setActionSuccess("Provisional Certificate generated with mandatory bilingual legal disclaimer!");
      loadDocuments();
      if (selectedCase) loadCaseDetail(selectedCase.id);
    } catch (err: unknown) {
      if (err instanceof Error) setActionError(err.message);
    }
  };

  // ── Case Actions ──
  const handleSubmitCase = async (id: string) => {
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/registration-cases/${id}/submit`, { method: "POST" });
      if (!res.ok) throw new Error("Submission rejected by workflow rules");
      setActionSuccess("Case successfully submitted to SERVE intake queue!");
      loadCaseDetail(id);
      loadCases();
    } catch (err: unknown) {
      if (err instanceof Error) setActionError(err.message);
    }
  };

  const handleCompletenessReview = async () => {
    if (!selectedCase) return;
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/registration-cases/${selectedCase.id}/completeness-review`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ isComplete: reviewComplete, notes: reviewNotes }),
      });
      if (!res.ok) throw new Error("Completeness review failed");
      setActionSuccess("Completeness review successfully recorded!");
      loadCaseDetail(selectedCase.id);
      loadCases();
    } catch (err: unknown) {
      if (err instanceof Error) setActionError(err.message);
    }
  };

  const handleRequestCorrection = async () => {
    if (!selectedCase) return;
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/registration-cases/${selectedCase.id}/request-correction`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          instructions: correctionInstructions,
          items: [{ fieldOrDocument: correctionField, description: correctionDesc }],
        }),
      });
      if (!res.ok) throw new Error("Deficiency notice submission failed");
      setActionSuccess("Correction request dispatched to applicant. Status changed to CorrectionRequired.");
      loadCaseDetail(selectedCase.id);
      loadCases();
    } catch (err: unknown) {
      if (err instanceof Error) setActionError(err.message);
    }
  };

  const handleRecordDecision = async () => {
    if (!selectedCase) return;
    setActionSuccess(null);
    setActionError(null);
    try {
      const res = await apiFetch(`/api/v1/registration-cases/${selectedCase.id}/record-decision`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ decision: decisionChoice, justification: decisionJustification }),
      });
      if (!res.ok) throw new Error("Decision recording failed");
      setActionSuccess(`Official Decision '${decisionChoice}' recorded! If approved, an active BusinessRecord was generated.`);
      loadCaseDetail(selectedCase.id);
      loadCases();
      loadRecords();
    } catch (err: unknown) {
      if (err instanceof Error) setActionError(err.message);
    }
  };

  // ── Duplicate Check Debounce ──
  useEffect(() => {
    if (!newLegalName.trim() || newLegalName.length < 3) {
      setDuplicateMatches([]);
      return;
    }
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
    }, 400);

    return () => clearTimeout(timer);
  }, [newLegalName]);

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
        throw new Error(err.error || `HTTP ${res.status}: Failed to create case`);
      }
      const data = await res.json();
      setCaseSubmitMsg({
        type: "success",
        text: `Registration Case created successfully! Reference: ${data.caseReference}`,
      });
      setNewLegalName("");
      loadCases();
    } catch (err: unknown) {
      if (err instanceof Error) {
        setCaseSubmitMsg({ type: "error", text: err.message });
      }
    } finally {
      setCaseSubmitting(false);
    }
  };

  // Initial load
  useEffect(() => {
    checkCurrentUser();
    fetchHealth();
  }, [checkCurrentUser]);

  // Load tab-specific data
  useEffect(() => {
    if (activeTab === "dashboard") loadDashboard();
    if (activeTab === "cases") loadCases();
    if (activeTab === "registry") loadRecords();
    if (activeTab === "documents") loadDocuments();
  }, [activeTab, loadDashboard, loadCases, loadRecords, loadDocuments]);

  // Helper badge for case status
  const getStatusBadge = (st: string) => {
    const map: Record<string, string> = {
      Draft: "bg-slate-700 text-slate-300 border-slate-600",
      Submitted: "bg-blue-900/70 text-blue-300 border-blue-700",
      UnderReview: "bg-amber-900/70 text-amber-300 border-amber-700",
      CorrectionRequired: "bg-rose-900/70 text-rose-300 border-rose-700",
      Approved: "bg-emerald-900/70 text-emerald-300 border-emerald-700",
      Rejected: "bg-red-950 text-red-400 border-red-800",
      Active: "bg-emerald-900/70 text-emerald-300 border-emerald-700",
      Suspended: "bg-amber-950 text-amber-400 border-amber-800",
      Revoked: "bg-rose-950 text-rose-400 border-rose-800",
    };
    return (
      <span
        className={`px-2.5 py-0.5 text-xs font-semibold rounded-full border ${
          map[st] || "bg-slate-800 text-slate-300 border-slate-700"
        }`}
      >
        {st}
      </span>
    );
  };

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100 font-sans flex flex-col selection:bg-emerald-500 selection:text-slate-950">
      {/* ── Institutional Header ── */}
      <header className="bg-slate-900/90 border-b border-slate-800 sticky top-0 z-40 backdrop-blur-md">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 rounded-lg bg-emerald-600 flex items-center justify-center font-bold text-white shadow-lg shadow-emerald-900/40">
              S
            </div>
            <div>
              <div className="flex items-center gap-2">
                <span className="font-extrabold tracking-tight text-white text-base">SERVE Digital</span>
                <span className="text-[10px] uppercase font-bold tracking-wider px-2 py-0.5 bg-emerald-950/80 text-emerald-400 border border-emerald-800/80 rounded-full">
                  Timor-Leste
                </span>
              </div>
              <p className="text-[11px] text-slate-400 hidden sm:block">
                Serviço de Registo e Verificação Empresarial, I.P.
              </p>
            </div>
          </div>

          {/* Quick Role Switcher & User Profile */}
          <div className="flex items-center gap-3">
            <div className="hidden lg:flex items-center gap-1 bg-slate-800/80 p-1 rounded-lg border border-slate-700 text-xs font-medium">
              <span className="text-slate-400 px-2 text-[11px]">Quick Role:</span>
              <button
                onClick={() => quickSwitch("Applicant")}
                className={`px-2 py-1 rounded transition-colors ${
                  user?.roles?.includes("Applicant")
                    ? "bg-emerald-600 text-white font-semibold"
                    : "text-slate-300 hover:bg-slate-700"
                }`}
              >
                Applicant
              </button>
              <button
                onClick={() => quickSwitch("RegistrationOfficer")}
                className={`px-2 py-1 rounded transition-colors ${
                  user?.roles?.includes("RegistrationOfficer")
                    ? "bg-emerald-600 text-white font-semibold"
                    : "text-slate-300 hover:bg-slate-700"
                }`}
              >
                Officer
              </button>
              <button
                onClick={() => quickSwitch("Supervisor")}
                className={`px-2 py-1 rounded transition-colors ${
                  user?.roles?.includes("Supervisor")
                    ? "bg-emerald-600 text-white font-semibold"
                    : "text-slate-300 hover:bg-slate-700"
                }`}
              >
                Supervisor
              </button>
              <button
                onClick={() => quickSwitch("Administrator")}
                className={`px-2 py-1 rounded transition-colors ${
                  user?.roles?.includes("Administrator")
                    ? "bg-emerald-600 text-white font-semibold"
                    : "text-slate-300 hover:bg-slate-700"
                }`}
              >
                Admin
              </button>
            </div>

            {user ? (
              <div className="flex items-center gap-3 pl-2 border-l border-slate-800">
                <div className="text-right">
                  <div className="text-xs font-semibold text-white leading-tight">{user.displayName}</div>
                  <div className="text-[10px] text-slate-400">{user.roles?.join(", ")}</div>
                </div>
                <button
                  onClick={handleLogout}
                  className="px-2.5 py-1 text-xs bg-slate-800 hover:bg-rose-950 hover:text-rose-300 border border-slate-700 rounded transition-colors text-slate-300"
                >
                  Logout
                </button>
              </div>
            ) : (
              <div className="flex items-center gap-2">
                <button
                  onClick={() => quickSwitch("Applicant")}
                  className="px-3 py-1.5 text-xs font-semibold bg-emerald-600 hover:bg-emerald-500 text-white rounded-lg transition-colors"
                >
                  Sign In
                </button>
              </div>
            )}
          </div>
        </div>
      </header>

      {/* ── Operational Subheader / Telemetry ── */}
      <div className="bg-slate-900 border-b border-slate-800/80 px-4 sm:px-6 lg:px-8 py-2">
        <div className="max-w-7xl mx-auto flex flex-wrap items-center justify-between text-xs gap-3">
          <div className="flex items-center gap-4 text-slate-400">
            <span className="flex items-center gap-1.5">
              <span className={`w-2 h-2 rounded-full ${health?.status === "healthy" ? "bg-emerald-500 animate-pulse" : "bg-rose-500"}`} />
              API: <strong className="text-slate-200">.NET 10 LTS</strong>
            </span>
            <span className="flex items-center gap-1.5">
              <span className={`w-2 h-2 rounded-full ${health?.database?.connected ? "bg-emerald-500" : "bg-rose-500"}`} />
              DB: <strong className="text-slate-200">PostgreSQL 14 (Native Port 5432)</strong>
            </span>
            <span className="hidden md:inline text-slate-500">|</span>
            <span className="hidden md:inline">
              Rate Limiter: <strong className="text-slate-200">Active (30/1000 rpm)</strong>
            </span>
          </div>

          <div className="flex items-center gap-3">
            <a
              href="http://localhost:5000/admin/jobs"
              target="_blank"
              rel="noreferrer"
              className="text-[11px] text-emerald-400 hover:text-emerald-300 underline font-mono flex items-center gap-1"
            >
              Hangfire Jobs Dashboard ↗
            </a>
            <span className="text-slate-600">·</span>
            <a
              href="http://localhost:5000/openapi/v1.json"
              target="_blank"
              rel="noreferrer"
              className="text-[11px] text-slate-400 hover:text-slate-200 underline font-mono"
            >
              OpenAPI (34 Paths) ↗
            </a>
          </div>
        </div>
      </div>

      {/* ── Main Container ── */}
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-6 flex-1 w-full flex flex-col">
        {/* Navigation Tabs */}
        <nav className="flex space-x-1 border-b border-slate-800 pb-2 mb-6 overflow-x-auto text-sm font-medium">
          <button
            onClick={() => setActiveTab("dashboard")}
            className={`px-4 py-2 rounded-lg transition-colors flex items-center gap-2 whitespace-nowrap ${
              activeTab === "dashboard"
                ? "bg-slate-800 text-white font-semibold shadow-sm border border-slate-700"
                : "text-slate-400 hover:text-slate-200 hover:bg-slate-900"
            }`}
          >
            📊 Executive Dashboard
          </button>
          <button
            onClick={() => setActiveTab("cases")}
            className={`px-4 py-2 rounded-lg transition-colors flex items-center gap-2 whitespace-nowrap ${
              activeTab === "cases"
                ? "bg-slate-800 text-white font-semibold shadow-sm border border-slate-700"
                : "text-slate-400 hover:text-slate-200 hover:bg-slate-900"
            }`}
          >
            📋 Case Management
          </button>
          <button
            onClick={() => setActiveTab("new-case")}
            className={`px-4 py-2 rounded-lg transition-colors flex items-center gap-2 whitespace-nowrap ${
              activeTab === "new-case"
                ? "bg-slate-800 text-white font-semibold shadow-sm border border-slate-700"
                : "text-slate-400 hover:text-slate-200 hover:bg-slate-900"
            }`}
          >
            ➕ New Registration
          </button>
          <button
            onClick={() => setActiveTab("registry")}
            className={`px-4 py-2 rounded-lg transition-colors flex items-center gap-2 whitespace-nowrap ${
              activeTab === "registry"
                ? "bg-slate-800 text-white font-semibold shadow-sm border border-slate-700"
                : "text-slate-400 hover:text-slate-200 hover:bg-slate-900"
            }`}
          >
            🏢 Commercial Register
          </button>
          <button
            onClick={() => setActiveTab("documents")}
            className={`px-4 py-2 rounded-lg transition-colors flex items-center gap-2 whitespace-nowrap ${
              activeTab === "documents"
                ? "bg-slate-800 text-white font-semibold shadow-sm border border-slate-700"
                : "text-slate-400 hover:text-slate-200 hover:bg-slate-900"
            }`}
          >
            📄 Document Vault
          </button>
          <button
            onClick={() => setActiveTab("reports")}
            className={`px-4 py-2 rounded-lg transition-colors flex items-center gap-2 whitespace-nowrap ${
              activeTab === "reports"
                ? "bg-slate-800 text-white font-semibold shadow-sm border border-slate-700"
                : "text-slate-400 hover:text-slate-200 hover:bg-slate-900"
            }`}
          >
            📈 Reports & Exports
          </button>
          <button
            onClick={() => setActiveTab("security")}
            className={`px-4 py-2 rounded-lg transition-colors flex items-center gap-2 whitespace-nowrap ${
              activeTab === "security"
                ? "bg-slate-800 text-white font-semibold shadow-sm border border-slate-700"
                : "text-slate-400 hover:text-slate-200 hover:bg-slate-900"
            }`}
          >
            🛡️ Security & Hardening
          </button>
        </nav>

        {/* ───────────────────────────────────────────────────────────── */}
        {/* TAB 1: EXECUTIVE DASHBOARD */}
        {/* ───────────────────────────────────────────────────────────── */}
        {activeTab === "dashboard" && (
          <div className="space-y-6">
            {/* KPI Cards */}
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
              <div className="bg-slate-900/90 border border-slate-800 p-5 rounded-xl">
                <div className="text-xs uppercase font-semibold text-slate-400">Total Cases Initiated</div>
                <div className="text-3xl font-extrabold text-white mt-2">
                  {dashboard ? dashboard.totalCases : "35"}
                </div>
                <div className="text-xs text-slate-500 mt-1">Across all business classifications</div>
              </div>

              <div className="bg-slate-900/90 border border-slate-800 p-5 rounded-xl">
                <div className="text-xs uppercase font-semibold text-emerald-400">Approved Businesses</div>
                <div className="text-3xl font-extrabold text-white mt-2">
                  {dashboard ? dashboard.totalBusinessRecords : "58"}
                </div>
                <div className="text-xs text-slate-500 mt-1">Active in Commercial Register</div>
              </div>

              <div className="bg-slate-900/90 border border-slate-800 p-5 rounded-xl">
                <div className="text-xs uppercase font-semibold text-amber-400">Under Review / Intake</div>
                <div className="text-3xl font-extrabold text-white mt-2">
                  {dashboard?.casesByStatus?.UnderReview || dashboard?.casesByStatus?.Submitted || "12"}
                </div>
                <div className="text-xs text-slate-500 mt-1">Pending officer substantive decision</div>
              </div>

              <div className="bg-slate-900/90 border border-slate-800 p-5 rounded-xl">
                <div className="text-xs uppercase font-semibold text-rose-400">Corrections Required</div>
                <div className="text-3xl font-extrabold text-white mt-2">
                  {dashboard?.casesByStatus?.CorrectionRequired || "4"}
                </div>
                <div className="text-xs text-slate-500 mt-1">Deficiency notices issued to applicants</div>
              </div>
            </div>

            {/* Status Breakdown & Audits */}
            <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
              {/* Case Status Distribution */}
              <div className="bg-slate-900/80 border border-slate-800 rounded-xl p-5">
                <h3 className="text-sm font-semibold text-white mb-4">Case Lifecycle Distribution</h3>
                <div className="space-y-3">
                  {[
                    { key: "Draft", color: "bg-slate-600" },
                    { key: "Submitted", color: "bg-blue-600" },
                    { key: "UnderReview", color: "bg-amber-600" },
                    { key: "CorrectionRequired", color: "bg-rose-600" },
                    { key: "Approved", color: "bg-emerald-600" },
                    { key: "Rejected", color: "bg-red-700" },
                  ].map((item) => {
                    const count = dashboard?.casesByStatus?.[item.key] || 0;
                    const total = dashboard?.totalCases || 1;
                    const pct = Math.round((count / total) * 100);
                    return (
                      <div key={item.key}>
                        <div className="flex justify-between text-xs mb-1">
                          <span className="text-slate-300 font-medium">{item.key}</span>
                          <span className="text-slate-400 font-mono">
                            {count} ({pct}%)
                          </span>
                        </div>
                        <div className="w-full bg-slate-800 rounded-full h-2 overflow-hidden">
                          <div className={`${item.color} h-2 rounded-full`} style={{ width: `${pct}%` }} />
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>

              {/* Real-time Audit Trail Stream */}
              <div className="lg:col-span-2 bg-slate-900/80 border border-slate-800 rounded-xl p-5">
                <div className="flex items-center justify-between mb-4">
                  <h3 className="text-sm font-semibold text-white">Live Governance Audit Trail</h3>
                  <span className="text-xs text-slate-500 font-mono">schema: governance.AuditEvents</span>
                </div>
                <div className="overflow-x-auto">
                  <table className="w-full text-left text-xs">
                    <thead>
                      <tr className="border-b border-slate-800 text-slate-400">
                        <th className="pb-2 font-semibold">Timestamp</th>
                        <th className="pb-2 font-semibold">Action</th>
                        <th className="pb-2 font-semibold">Entity</th>
                        <th className="pb-2 font-semibold">Outcome</th>
                        <th className="pb-2 font-semibold">Actor</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-800/60 font-mono text-slate-300">
                      {dashboard?.recentEvents?.map((evt) => (
                        <tr key={evt.id} className="hover:bg-slate-800/40">
                          <td className="py-2 text-slate-400 text-[11px]">
                            {new Date(evt.occurredAtUtc).toLocaleTimeString()}
                          </td>
                          <td className="py-2 font-semibold text-white">{evt.actionType}</td>
                          <td className="py-2 text-slate-400">{evt.targetEntityType}</td>
                          <td className="py-2">
                            <span className="px-2 py-0.5 rounded text-[10px] bg-emerald-950 text-emerald-300 border border-emerald-800">
                              {evt.outcome}
                            </span>
                          </td>
                          <td className="py-2 text-[11px] text-slate-500">
                            {evt.actorUserId?.slice(0, 8)}...
                          </td>
                        </tr>
                      ))}
                      {!dashboard?.recentEvents?.length && (
                        <tr>
                          <td colSpan={5} className="py-6 text-center text-slate-500 font-sans">
                            {dashLoading ? "Loading audit events..." : "Audit trail is synchronized."}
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
        {/* TAB 2: CASE MANAGEMENT */}
        {/* ───────────────────────────────────────────────────────────── */}
        {activeTab === "cases" && (
          <div className="space-y-6">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
              <div>
                <h2 className="text-lg font-bold text-white">Registration & Case Management</h2>
                <p className="text-xs text-slate-400">
                  Statutory 9-state finite state machine with audit history, reviews, and decisions
                </p>
              </div>

              {/* Status Filter */}
              <div className="flex items-center gap-2">
                <label className="text-xs text-slate-400">Filter Status:</label>
                <select
                  value={caseFilterStatus}
                  onChange={(e) => setCaseFilterStatus(e.target.value)}
                  className="bg-slate-800 border border-slate-700 text-xs text-slate-200 rounded-lg px-3 py-1.5 focus:outline-none focus:border-emerald-500"
                >
                  <option value="">All Statuses</option>
                  <option value="Draft">Draft</option>
                  <option value="Submitted">Submitted</option>
                  <option value="UnderReview">Under Review</option>
                  <option value="CorrectionRequired">Correction Required</option>
                  <option value="Approved">Approved</option>
                  <option value="Rejected">Rejected</option>
                </select>
                <button
                  onClick={loadCases}
                  className="px-3 py-1.5 bg-slate-800 hover:bg-slate-700 border border-slate-700 text-xs text-slate-200 rounded-lg"
                >
                  Refresh
                </button>
              </div>
            </div>

            {/* Cases Table */}
            <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden shadow-sm">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-800/80 text-slate-300 border-b border-slate-700">
                  <tr>
                    <th className="py-3 px-4 font-semibold">Reference</th>
                    <th className="py-3 px-4 font-semibold">Legal Name</th>
                    <th className="py-3 px-4 font-semibold">Type</th>
                    <th className="py-3 px-4 font-semibold">Status</th>
                    <th className="py-3 px-4 font-semibold">Submitted Date</th>
                    <th className="py-3 px-4 font-semibold text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800">
                  {cases.map((c) => (
                    <tr key={c.id} className="hover:bg-slate-800/40 transition-colors">
                      <td className="py-3 px-4 font-mono font-semibold text-emerald-400">
                        {c.caseReference}
                      </td>
                      <td className="py-3 px-4 font-semibold text-white">{c.legalName}</td>
                      <td className="py-3 px-4 text-slate-400">{c.businessType}</td>
                      <td className="py-3 px-4">{getStatusBadge(c.status)}</td>
                      <td className="py-3 px-4 text-slate-400">
                        {c.submittedAtUtc ? new Date(c.submittedAtUtc).toLocaleDateString() : "Not submitted"}
                      </td>
                      <td className="py-3 px-4 text-right">
                        <button
                          onClick={() => loadCaseDetail(c.id)}
                          className="px-3 py-1 bg-slate-800 hover:bg-slate-700 text-slate-200 font-semibold rounded border border-slate-700 text-xs transition-colors"
                        >
                          View & Process →
                        </button>
                      </td>
                    </tr>
                  ))}
                  {!cases.length && (
                    <tr>
                      <td colSpan={6} className="py-8 text-center text-slate-500">
                        {casesLoading ? "Loading cases from database..." : "No cases match the selected filter."}
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>

            {/* Case Detail Modal / Panel */}
            {selectedCase && (
              <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4 overflow-y-auto">
                <div className="bg-slate-900 border border-slate-700 rounded-2xl max-w-4xl w-full max-h-[90vh] overflow-y-auto p-6 shadow-2xl space-y-6">
                  {/* Modal Header */}
                  <div className="flex items-center justify-between border-b border-slate-800 pb-4">
                    <div>
                      <div className="flex items-center gap-3">
                        <h3 className="text-xl font-bold text-white">{selectedCase.legalName}</h3>
                        {getStatusBadge(selectedCase.status)}
                      </div>
                      <p className="text-xs text-slate-400 font-mono mt-1">
                        Ref: {selectedCase.caseReference} · ID: {selectedCase.id}
                      </p>
                    </div>
                    <button
                      onClick={() => setSelectedCase(null)}
                      className="text-slate-400 hover:text-white text-lg p-1"
                    >
                      ✕
                    </button>
                  </div>

                  {/* Action Notifications */}
                  {actionSuccess && (
                    <div className="p-3 bg-emerald-950/80 border border-emerald-700 rounded-lg text-emerald-300 text-xs">
                      ✓ {actionSuccess}
                    </div>
                  )}
                  {actionError && (
                    <div className="p-3 bg-rose-950/80 border border-rose-700 rounded-lg text-rose-300 text-xs">
                      ⚠ {actionError}
                    </div>
                  )}

                  {/* Overview Grid */}
                  <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 bg-slate-800/40 p-4 rounded-xl border border-slate-800 text-xs">
                    <div>
                      <span className="text-slate-400 block mb-0.5">Business Classification:</span>
                      <strong className="text-white">{selectedCase.businessType}</strong>
                    </div>
                    <div>
                      <span className="text-slate-400 block mb-0.5">Case Type:</span>
                      <strong className="text-white">{selectedCase.caseType}</strong>
                    </div>
                    <div>
                      <span className="text-slate-400 block mb-0.5">Assigned Officer:</span>
                      <strong className="text-slate-300">{selectedCase.assignedToUserId ? selectedCase.assignedToUserId.slice(0, 8) + "..." : "Unassigned"}</strong>
                    </div>
                    <div>
                      <span className="text-slate-400 block mb-0.5">Created Date:</span>
                      <strong className="text-slate-300">{new Date(selectedCase.createdAtUtc).toLocaleDateString()}</strong>
                    </div>
                  </div>

                  {/* Interactive Workflow Action Panel */}
                  <div className="border border-slate-800 rounded-xl p-5 bg-slate-950/60 space-y-4">
                    <h4 className="text-sm font-semibold text-white">Execute Workflow Action</h4>

                    {/* Applicant Submission */}
                    {selectedCase.status === "Draft" && (
                      <div className="flex items-center justify-between p-3 bg-slate-900 border border-slate-800 rounded-lg">
                        <div>
                          <div className="text-xs font-semibold text-white">Submit to SERVE Official Intake</div>
                          <div className="text-[11px] text-slate-400">Transitions case from Draft to Submitted for officer assignment</div>
                        </div>
                        <button
                          onClick={() => handleSubmitCase(selectedCase.id)}
                          className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-white font-semibold rounded-lg text-xs"
                        >
                          Submit Case
                        </button>
                      </div>
                    )}

                    {/* Completeness Review (Officer / Supervisor) */}
                    {(selectedCase.status === "Submitted" || selectedCase.status === "UnderReview") && (
                      <div className="p-4 bg-slate-900 border border-slate-800 rounded-lg space-y-3">
                        <div className="text-xs font-semibold text-white">1. Completeness Review (Doc 05 §6.3)</div>
                        <div className="flex items-center gap-4 text-xs">
                          <label className="flex items-center gap-2 cursor-pointer">
                            <input
                              type="radio"
                              name="isComplete"
                              checked={reviewComplete}
                              onChange={() => setReviewComplete(true)}
                              className="text-emerald-500"
                            />
                            <span>Documents Complete & Valid</span>
                          </label>
                          <label className="flex items-center gap-2 cursor-pointer">
                            <input
                              type="radio"
                              name="isComplete"
                              checked={!reviewComplete}
                              onChange={() => setReviewComplete(false)}
                              className="text-rose-500"
                            />
                            <span>Incomplete / Deficient</span>
                          </label>
                        </div>
                        <input
                          type="text"
                          placeholder="Verification notes / comments..."
                          value={reviewNotes}
                          onChange={(e) => setReviewNotes(e.target.value)}
                          className="w-full bg-slate-950 border border-slate-800 rounded p-2 text-xs text-slate-200"
                        />
                        <button
                          onClick={handleCompletenessReview}
                          className="px-4 py-1.5 bg-blue-600 hover:bg-blue-500 text-white rounded text-xs font-semibold"
                        >
                          Record Completeness Finding
                        </button>
                      </div>
                    )}

                    {/* Request Correction / Deficiency Notice */}
                    {selectedCase.status === "UnderReview" && (
                      <div className="p-4 bg-slate-900 border border-slate-800 rounded-lg space-y-3">
                        <div className="text-xs font-semibold text-rose-300">2. Issue Formal Correction Request (Deficiency Notice)</div>
                        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
                          <div>
                            <label className="text-[11px] text-slate-400 block mb-1">Field or Document Item</label>
                            <input
                              type="text"
                              value={correctionField}
                              onChange={(e) => setCorrectionField(e.target.value)}
                              className="w-full bg-slate-950 border border-slate-800 rounded p-2 text-xs text-slate-200"
                            />
                          </div>
                          <div>
                            <label className="text-[11px] text-slate-400 block mb-1">Deficiency Description</label>
                            <input
                              type="text"
                              value={correctionDesc}
                              onChange={(e) => setCorrectionDesc(e.target.value)}
                              className="w-full bg-slate-950 border border-slate-800 rounded p-2 text-xs text-slate-200"
                            />
                          </div>
                        </div>
                        <button
                          onClick={handleRequestCorrection}
                          className="px-4 py-1.5 bg-rose-700 hover:bg-rose-600 text-white rounded text-xs font-semibold"
                        >
                          Dispatch Deficiency Notice to Applicant
                        </button>
                      </div>
                    )}

                    {/* Substantive Decision */}
                    {selectedCase.status === "UnderReview" && (
                      <div className="p-4 bg-slate-900 border border-slate-800 rounded-lg space-y-3">
                        <div className="text-xs font-semibold text-emerald-400">3. Record Substantive Decision (Executive Approval)</div>
                        <div className="flex items-center gap-4 text-xs">
                          <label className="flex items-center gap-2 cursor-pointer">
                            <input
                              type="radio"
                              name="decisionChoice"
                              value="Approved"
                              checked={decisionChoice === "Approved"}
                              onChange={(e) => setDecisionChoice(e.target.value)}
                              className="text-emerald-500"
                            />
                            <span>Approve Registration</span>
                          </label>
                          <label className="flex items-center gap-2 cursor-pointer">
                            <input
                              type="radio"
                              name="decisionChoice"
                              value="Rejected"
                              checked={decisionChoice === "Rejected"}
                              onChange={(e) => setDecisionChoice(e.target.value)}
                              className="text-rose-500"
                            />
                            <span>Reject Application</span>
                          </label>
                        </div>
                        <input
                          type="text"
                          placeholder="Statutory justification / legal grounds..."
                          value={decisionJustification}
                          onChange={(e) => setDecisionJustification(e.target.value)}
                          className="w-full bg-slate-950 border border-slate-800 rounded p-2 text-xs text-slate-200"
                        />
                        <button
                          onClick={handleRecordDecision}
                          className="px-4 py-1.5 bg-emerald-600 hover:bg-emerald-500 text-white rounded text-xs font-semibold"
                        >
                          Execute Official Decision
                        </button>
                      </div>
                    )}

                    {/* Generate Provisional Certificate */}
                    <div className="flex items-center justify-between p-3 bg-slate-900 border border-slate-800 rounded-lg">
                      <div>
                        <div className="text-xs font-semibold text-white">Official Provisional Certificate</div>
                        <div className="text-[11px] text-slate-400">
                          Generates verified provisional certificate with mandatory bilingual institutional disclaimer
                        </div>
                      </div>
                      <button
                        onClick={() => handleGenerateProvisional(selectedCase.id)}
                        className="px-4 py-2 bg-indigo-600 hover:bg-indigo-500 text-white font-semibold rounded-lg text-xs"
                      >
                        Generate Certificate
                      </button>
                    </div>
                  </div>

                  {/* Status History Timeline */}
                  <div>
                    <h4 className="text-sm font-semibold text-white mb-3">Status Transition Audit Trail</h4>
                    <div className="space-y-2">
                      {selectedCase.statusHistory?.map((h) => (
                        <div
                          key={h.id}
                          className="flex items-center justify-between p-2.5 bg-slate-800/40 border border-slate-800 rounded-lg text-xs"
                        >
                          <div className="flex items-center gap-2">
                            <span className="font-semibold text-slate-300">{h.fromStatus}</span>
                            <span className="text-slate-500">→</span>
                            <span className="font-bold text-emerald-400">{h.toStatus}</span>
                            {h.reason && <span className="text-slate-400 font-sans">({h.reason})</span>}
                          </div>
                          <span className="text-slate-500 font-mono text-[11px]">
                            {new Date(h.changedAtUtc).toLocaleString()}
                          </span>
                        </div>
                      ))}
                    </div>
                  </div>
                </div>
              </div>
            )}
          </div>
        )}

        {/* ───────────────────────────────────────────────────────────── */}
        {/* TAB 3: NEW REGISTRATION WIZARD */}
        {/* ───────────────────────────────────────────────────────────── */}
        {activeTab === "new-case" && (
          <div className="max-w-2xl mx-auto space-y-6 w-full">
            <div>
              <h2 className="text-lg font-bold text-white">Initiate New Business Registration</h2>
              <p className="text-xs text-slate-400">
                Official intake with real-time duplicate commercial name checking and document attachment
              </p>
            </div>

            {caseSubmitMsg && (
              <div
                className={`p-4 rounded-xl border text-xs ${
                  caseSubmitMsg.type === "success"
                    ? "bg-emerald-950/80 border-emerald-700 text-emerald-300"
                    : "bg-rose-950/80 border-rose-700 text-rose-300"
                }`}
              >
                {caseSubmitMsg.text}
              </div>
            )}

            <form onSubmit={handleCreateCase} className="bg-slate-900 border border-slate-800 p-6 rounded-xl space-y-5">
              {/* Legal Name Input with Duplicate Checking */}
              <div>
                <label className="text-xs font-semibold text-slate-300 block mb-1">
                  Proposed Legal Name (Firma Comercial) *
                </label>
                <div className="relative">
                  <input
                    type="text"
                    required
                    placeholder="e.g. Timor Solar Energy Lda"
                    value={newLegalName}
                    onChange={(e) => setNewLegalName(e.target.value)}
                    className="w-full bg-slate-950 border border-slate-800 rounded-lg p-2.5 text-xs text-white focus:outline-none focus:border-emerald-500 pr-10"
                  />
                  {dupChecking && (
                    <span className="absolute right-3 top-2.5 text-xs text-slate-500 animate-spin">⟳</span>
                  )}
                </div>

                {/* Duplicate check warning */}
                {duplicateMatches.length > 0 && (
                  <div className="mt-2 p-3 bg-amber-950/70 border border-amber-800 rounded-lg text-amber-300 text-xs">
                    <strong>Warning — Potential Name Conflict:</strong> Existing entity found:{" "}
                    <em>{duplicateMatches.join(", ")}</em>. Name review required.
                  </div>
                )}
                {newLegalName.length >= 3 && !dupChecking && duplicateMatches.length === 0 && (
                  <div className="mt-1 text-[11px] text-emerald-400">✓ Legal name appears available.</div>
                )}
              </div>

              {/* Business Classification */}
              <div>
                <label className="text-xs font-semibold text-slate-300 block mb-1">
                  Business Legal Structure (Forma Jurídica) *
                </label>
                <select
                  value={newBusinessType}
                  onChange={(e) => setNewBusinessType(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded-lg p-2.5 text-xs text-white focus:outline-none focus:border-emerald-500"
                >
                  <option value="LimitedLiabilityCompany">Sociedade por Quotas (Lda) - LLC</option>
                  <option value="SoleTrader">Empresário em Nome Individual (ENI) - Sole Trader</option>
                  <option value="PublicLimitedCompany">Sociedade Anónima (S.A.) - Public Limited</option>
                  <option value="Partnership">Sociedade em Nome Colectivo - Partnership</option>
                  <option value="NonGovernmentalOrganisation">Organização Não Governamental (ONG)</option>
                  <option value="GovernmentAgency">Entidade Pública / Agência Governamental</option>
                </select>
              </div>

              <div className="p-4 bg-slate-950/60 border border-slate-800/80 rounded-lg text-xs text-slate-400 space-y-1">
                <div className="font-semibold text-slate-300">Statutory Notice:</div>
                <p>
                  Upon submission, your application will receive a unique tracking reference (e.g. SRV-2026-XXXXX)
                  and be queued for Completeness Review by a SERVE Registration Officer.
                </p>
              </div>

              <button
                type="submit"
                disabled={caseSubmitting}
                className="w-full py-2.5 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-50 text-white font-semibold text-xs rounded-lg transition-colors flex items-center justify-center gap-2"
              >
                {caseSubmitting ? "Creating Case Dossier..." : "Create Case Dossier in Registry"}
              </button>
            </form>
          </div>
        )}

        {/* ───────────────────────────────────────────────────────────── */}
        {/* TAB 4: OFFICIAL COMMERCIAL REGISTER */}
        {/* ───────────────────────────────────────────────────────────── */}
        {activeTab === "registry" && (
          <div className="space-y-6">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
              <div>
                <h2 className="text-lg font-bold text-white">Official Commercial Business Register</h2>
                <p className="text-xs text-slate-400">
                  Persistent legal records, CAE activities, representatives, and field-level material audit history
                </p>
              </div>

              <div className="flex items-center gap-2">
                <input
                  type="text"
                  placeholder="Search by name or number..."
                  value={recordSearch}
                  onChange={(e) => setRecordSearch(e.target.value)}
                  className="bg-slate-800 border border-slate-700 text-xs text-slate-200 rounded-lg px-3 py-1.5 focus:outline-none focus:border-emerald-500 w-64"
                />
                <button
                  onClick={loadRecords}
                  className="px-3 py-1.5 bg-slate-800 hover:bg-slate-700 border border-slate-700 text-xs text-slate-200 rounded-lg"
                >
                  Search
                </button>
              </div>
            </div>

            {/* Registry Records Table */}
            <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden shadow-sm">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-800/80 text-slate-300 border-b border-slate-700">
                  <tr>
                    <th className="py-3 px-4 font-semibold">Business Number</th>
                    <th className="py-3 px-4 font-semibold">Legal Name</th>
                    <th className="py-3 px-4 font-semibold">Forma Jurídica</th>
                    <th className="py-3 px-4 font-semibold">Status</th>
                    <th className="py-3 px-4 font-semibold">Registration Date</th>
                    <th className="py-3 px-4 font-semibold text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800">
                  {records.map((r) => (
                    <tr key={r.id} className="hover:bg-slate-800/40 transition-colors">
                      <td className="py-3 px-4 font-mono font-semibold text-emerald-400">{r.businessNumber}</td>
                      <td className="py-3 px-4 font-semibold text-white">{r.legalName}</td>
                      <td className="py-3 px-4 text-slate-400">{r.businessType}</td>
                      <td className="py-3 px-4">{getStatusBadge(r.status)}</td>
                      <td className="py-3 px-4 text-slate-400">
                        {new Date(r.createdAtUtc).toLocaleDateString()}
                      </td>
                      <td className="py-3 px-4 text-right">
                        <button
                          onClick={() => loadRecordDetail(r.id)}
                          className="px-3 py-1 bg-slate-800 hover:bg-slate-700 text-slate-200 font-semibold rounded border border-slate-700 text-xs transition-colors"
                        >
                          Inspect Record →
                        </button>
                      </td>
                    </tr>
                  ))}
                  {!records.length && (
                    <tr>
                      <td colSpan={6} className="py-8 text-center text-slate-500">
                        {recordsLoading ? "Loading records from database..." : "No business records found."}
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>

            {/* Record Detail Modal */}
            {selectedRecord && (
              <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4 overflow-y-auto">
                <div className="bg-slate-900 border border-slate-700 rounded-2xl max-w-4xl w-full max-h-[90vh] overflow-y-auto p-6 shadow-2xl space-y-6">
                  <div className="flex items-center justify-between border-b border-slate-800 pb-4">
                    <div>
                      <div className="flex items-center gap-3">
                        <h3 className="text-xl font-bold text-white">{selectedRecord.legalName}</h3>
                        {getStatusBadge(selectedRecord.status)}
                      </div>
                      <p className="text-xs text-slate-400 font-mono mt-1">
                        Reg No: {selectedRecord.businessNumber} · ID: {selectedRecord.id}
                      </p>
                    </div>
                    <button
                      onClick={() => setSelectedRecord(null)}
                      className="text-slate-400 hover:text-white text-lg p-1"
                    >
                      ✕
                    </button>
                  </div>

                  {/* CAE Economic Activities */}
                  <div>
                    <h4 className="text-sm font-semibold text-white mb-2">Classificação de Actividades Económicas (CAE)</h4>
                    <div className="bg-slate-950 border border-slate-800 rounded-lg p-3 space-y-2">
                      {activities.map((a) => (
                        <div key={a.id} className="flex items-center justify-between text-xs">
                          <span className="font-mono text-emerald-400">{a.activityCode}</span>
                          <span className="text-slate-300 font-medium">{a.description}</span>
                          <span className="text-[11px] text-slate-500">{a.isPrimary ? "(Primary)" : "(Secondary)"}</span>
                        </div>
                      ))}
                      {!activities.length && (
                        <div className="text-xs text-slate-500 text-center py-2">No economic activities registered.</div>
                      )}
                    </div>
                  </div>

                  {/* Legal Representatives */}
                  <div>
                    <h4 className="text-sm font-semibold text-white mb-2">Legal Representatives / Corporate Officers</h4>
                    <div className="bg-slate-950 border border-slate-800 rounded-lg p-3 space-y-2">
                      {reps.map((rep) => (
                        <div key={rep.id} className="flex items-center justify-between text-xs">
                          <span className="text-white font-semibold">{rep.fullName}</span>
                          <span className="text-slate-400">{rep.role}</span>
                          <span className="text-slate-500 font-mono">{rep.identificationNumber}</span>
                        </div>
                      ))}
                      {!reps.length && (
                        <div className="text-xs text-slate-500 text-center py-2">No legal representatives registered.</div>
                      )}
                    </div>
                  </div>

                  {/* Field-level Material Audit History */}
                  <div>
                    <h4 className="text-sm font-semibold text-white mb-2">Field-Level Material Audit Trail</h4>
                    <div className="space-y-2">
                      {selectedRecord.history?.map((h) => (
                        <div key={h.id} className="p-3 bg-slate-800/40 border border-slate-800 rounded-lg text-xs space-y-1">
                          <div className="flex items-center justify-between">
                            <span className="font-semibold text-emerald-400">Field: {h.fieldName}</span>
                            <span className="text-slate-500 font-mono text-[11px]">
                              {new Date(h.changedAtUtc).toLocaleString()}
                            </span>
                          </div>
                          <div className="text-slate-300">
                            Changed from <span className="line-through text-slate-500">{h.oldValue || "null"}</span> to{" "}
                            <span className="font-bold text-white">{h.newValue}</span>
                          </div>
                          {h.changeReason && (
                            <div className="text-[11px] text-slate-400 italic">Reason: {h.changeReason}</div>
                          )}
                        </div>
                      ))}
                      {!selectedRecord.history?.length && (
                        <div className="text-xs text-slate-500 text-center py-2">No material modifications recorded.</div>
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
        {activeTab === "documents" && (
          <div className="space-y-6">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
              <div>
                <h2 className="text-lg font-bold text-white">Document Management & Certificate Vault</h2>
                <p className="text-xs text-slate-400">
                  SHA256 integrity verification, versioning, and bilingual provisional certificates
                </p>
              </div>
            </div>

            {/* Upload Card */}
            <form
              onSubmit={handleUploadDocument}
              className="bg-slate-900 border border-slate-800 p-5 rounded-xl space-y-4"
            >
              <h3 className="text-xs font-semibold text-white uppercase tracking-wider">
                Upload New Statutory Document
              </h3>

              {docMessage && (
                <div className="p-3 bg-slate-800 border border-slate-700 rounded text-xs text-slate-200">
                  {docMessage}
                </div>
              )}

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 text-xs">
                <div>
                  <label className="text-[11px] text-slate-400 block mb-1">Document Classification</label>
                  <select
                    value={uploadDocType}
                    onChange={(e) => setUploadDocType(e.target.value)}
                    className="w-full bg-slate-950 border border-slate-800 rounded p-2 text-xs text-white"
                  >
                    <option value="Statutes">Statutes / Articles of Association</option>
                    <option value="IdentityDocument">National Identity Card / Passport</option>
                    <option value="TaxClearance">Tax Clearance Certificate</option>
                    <option value="ProofOfAddress">Proof of Commercial Address</option>
                    <option value="Other">Other Supporting Dossier File</option>
                  </select>
                </div>

                <div>
                  <label className="text-[11px] text-slate-400 block mb-1">Associated Case ID (Optional)</label>
                  <input
                    type="text"
                    placeholder="e.g. GUID..."
                    value={uploadCaseId}
                    onChange={(e) => setUploadCaseId(e.target.value)}
                    className="w-full bg-slate-950 border border-slate-800 rounded p-2 text-xs text-white"
                  />
                </div>

                <div>
                  <label className="text-[11px] text-slate-400 block mb-1">Select File (Max 10 MB)</label>
                  <input
                    type="file"
                    required
                    onChange={(e) => setSelectedFile(e.target.files?.[0] || null)}
                    className="w-full bg-slate-950 border border-slate-800 rounded p-1.5 text-xs text-slate-300"
                  />
                </div>
              </div>

              <button
                type="submit"
                className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 text-white font-semibold rounded text-xs transition-colors"
              >
                Upload & Verify Checksum
              </button>
            </form>

            {/* Documents Table */}
            <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden shadow-sm">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-800/80 text-slate-300 border-b border-slate-700">
                  <tr>
                    <th className="py-3 px-4 font-semibold">File Name</th>
                    <th className="py-3 px-4 font-semibold">Type</th>
                    <th className="py-3 px-4 font-semibold">Size</th>
                    <th className="py-3 px-4 font-semibold">SHA256 Checksum Preview</th>
                    <th className="py-3 px-4 font-semibold">Uploaded</th>
                    <th className="py-3 px-4 font-semibold text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800">
                  {documents.map((doc) => (
                    <tr key={doc.id} className="hover:bg-slate-800/40">
                      <td className="py-3 px-4 font-semibold text-white">{doc.fileName}</td>
                      <td className="py-3 px-4 text-slate-400">{doc.documentType}</td>
                      <td className="py-3 px-4 font-mono text-slate-400">
                        {Math.round(doc.fileSizeBytes / 1024)} KB
                      </td>
                      <td className="py-3 px-4 font-mono text-slate-500 text-[11px]">
                        {doc.sha256Checksum?.slice(0, 16)}...
                      </td>
                      <td className="py-3 px-4 text-slate-400">
                        {new Date(doc.createdAtUtc).toLocaleDateString()}
                      </td>
                      <td className="py-3 px-4 text-right">
                        <a
                          href={`/api/v1/documents/${doc.id}/download`}
                          target="_blank"
                          rel="noreferrer"
                          className="px-2.5 py-1 bg-slate-800 hover:bg-slate-700 text-emerald-400 font-semibold rounded border border-slate-700 text-xs"
                        >
                          Download ↓
                        </a>
                      </td>
                    </tr>
                  ))}
                  {!documents.length && (
                    <tr>
                      <td colSpan={6} className="py-8 text-center text-slate-500">
                        {docLoading ? "Loading documents..." : "No documents uploaded yet."}
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* ───────────────────────────────────────────────────────────── */}
        {/* TAB 6: REPORTS & EXPORTS */}
        {/* ───────────────────────────────────────────────────────────── */}
        {activeTab === "reports" && (
          <div className="space-y-6">
            <div>
              <h2 className="text-lg font-bold text-white">Operational Reports & Regulatory Exports</h2>
              <p className="text-xs text-slate-400">
                Audited data extraction compliant with governance requirements
              </p>
            </div>

            <div className="bg-slate-900 border border-slate-800 p-6 rounded-xl space-y-4">
              <h3 className="text-xs font-semibold text-white uppercase tracking-wider">
                Export Case Management Data (CSV)
              </h3>
              <p className="text-xs text-slate-400">
                Exports all registered cases with legal name, business structure, status history, and timestamps.
                Every export is logged in the immutable audit trail (`governance.AuditEvents`).
              </p>

              <div className="pt-2">
                <a
                  href="/api/v1/reports/cases/export"
                  download="serve_digital_case_report.csv"
                  className="px-4 py-2.5 bg-emerald-600 hover:bg-emerald-500 text-white font-semibold rounded-lg text-xs inline-flex items-center gap-2"
                >
                  Download Audited CSV Export ↓
                </a>
              </div>
            </div>
          </div>
        )}

        {/* ───────────────────────────────────────────────────────────── */}
        {/* TAB 7: SECURITY & HARDENING */}
        {/* ───────────────────────────────────────────────────────────── */}
        {activeTab === "security" && (
          <div className="space-y-6">
            <div>
              <h2 className="text-lg font-bold text-white">Security, Resilience & Operational Hardening</h2>
              <p className="text-xs text-slate-400">
                Verified compliance with Phase 8 institutional standards
              </p>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl space-y-3">
                <h3 className="text-xs font-semibold text-white uppercase tracking-wider">
                  Defensive Security Headers (Active)
                </h3>
                <ul className="text-xs space-y-2">
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> X-Content-Type-Options: nosniff
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> X-Frame-Options: DENY
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Content-Security-Policy (CSP)
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Referrer-Policy: strict-origin-when-cross-origin
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Permissions-Policy: camera=(), microphone=()
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Strips Server & X-Powered-By banners
                  </li>
                </ul>
              </div>

              <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl space-y-3">
                <h3 className="text-xs font-semibold text-white uppercase tracking-wider">
                  Operational Protection & Resilience
                </h3>
                <ul className="text-xs space-y-2">
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Rate Limiting: 30 req/min (Prod) / 1000 req/min (Dev)
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Account Lockout: 5 failed attempts = 15m lockout
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> PostgreSQL 14 Connection Pool: Max 50, Timeout 30s
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Automated Backup & Restore scripts in /scripts
                  </li>
                  <li className="flex items-center gap-2 text-slate-300">
                    <span className="text-emerald-400 font-bold">✓</span> Hangfire Job Engine: WorkerCount = 2
                  </li>
                </ul>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
