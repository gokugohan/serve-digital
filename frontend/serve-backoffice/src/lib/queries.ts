"use client";

import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useMemo } from "react";
import { api, unwrap, type Schemas } from "./api/client";

// ── Query keys ───────────────────────────────────────────────────────────────

export const keys = {
  dashboard: ["dashboard"] as const,
  applications: (filters?: object) => ["applications", filters ?? {}] as const,
  application: (id: string) => ["applications", "detail", id] as const,
  records: (filters?: object) => ["records", filters ?? {}] as const,
  record: (id: string) => ["records", "detail", id] as const,
  recordActivities: (id: string) => ["records", "detail", id, "activities"] as const,
  recordRepresentatives: (id: string) => ["records", "detail", id, "representatives"] as const,
  documents: (filters?: object) => ["documents", filters ?? {}] as const,
  document: (id: string) => ["documents", "detail", id] as const,
  report: (filters?: object) => ["report", filters ?? {}] as const,
  notifications: ["notifications"] as const,
  users: ["users"] as const,
  activities: (includeInactive?: boolean) => ["activities", { includeInactive: !!includeInactive }] as const,
};

// ── Dashboard ────────────────────────────────────────────────────────────────

export const useDashboard = (enabled = true) =>
  useQuery({
    queryKey: keys.dashboard,
    queryFn: () => unwrap(api.GET("/api/v1/dashboard/summary")),
    enabled,
  });

// ── Applications ─────────────────────────────────────────────────────────────

export type ApplicationFilters = {
  status?: string; // one status or comma-separated list
  searchTerm?: string;
  assignedToUserId?: string;
  /** Only applications SERVE holds past their processing deadline. */
  overdue?: boolean;
  page?: number;
  pageSize?: number;
};

export const useApplications = (filters: ApplicationFilters) =>
  useQuery({
    queryKey: keys.applications(filters),
    queryFn: () =>
      unwrap(
        api.GET("/api/v1/registration-cases", {
          params: { query: { pageSize: 20, ...filters, searchTerm: filters.searchTerm || undefined } },
        }),
      ),
    placeholderData: keepPreviousData,
  });

/** Number of cases in a set of statuses, for the sidebar's per-stage badges. */
export const useStageCount = (status: string, enabled = true) =>
  useQuery({
    queryKey: keys.applications({ stageCount: status }),
    queryFn: async () =>
      Number(
        (await unwrap(api.GET("/api/v1/registration-cases", { params: { query: { page: 1, pageSize: 1, status } } })))
          .totalCount ?? 0,
      ),
    enabled,
    refetchInterval: 60_000,
  });

export const useApplication = (id: string) =>
  useQuery({
    queryKey: keys.application(id),
    queryFn: () => unwrap(api.GET("/api/v1/registration-cases/{id}", { params: { path: { id } } })),
  });

/** Documents SERVE requires for the application's legal form; refreshed with the application. */
export const useDocumentChecklist = (id: string) =>
  useQuery({
    queryKey: [...keys.application(id), "checklist"],
    queryFn: () =>
      unwrap(api.GET("/api/v1/registration-cases/{id}/document-checklist", { params: { path: { id } } })),
  });

/** Invalidates everything an application workflow action can change. */
function useInvalidateApplication(id: string) {
  const qc = useQueryClient();
  return () =>
    Promise.all([
      qc.invalidateQueries({ queryKey: keys.application(id) }),
      qc.invalidateQueries({ queryKey: ["applications"] }),
      qc.invalidateQueries({ queryKey: keys.dashboard }),
      qc.invalidateQueries({ queryKey: ["records"] }),
      qc.invalidateQueries({ queryKey: ["documents"] }),
      qc.invalidateQueries({ queryKey: keys.notifications }),
    ]);
}

// ── Counter intake ───────────────────────────────────────────────────────────

export type ApplicationInput = Schemas["ApplicationRequest"];

export function useCaptureApplication() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: ApplicationInput) => unwrap(api.POST("/api/v1/registration-cases/intake", { body })),
    onSuccess: () =>
      Promise.all([
        qc.invalidateQueries({ queryKey: ["applications"] }),
        qc.invalidateQueries({ queryKey: keys.dashboard }),
      ]),
  });
}

/** Possible duplicates of a proposed business name (FR-011). Runs once the name is 3+ characters. */
export function useDuplicateNames(legalName: string) {
  const name = legalName.trim();
  return useQuery({
    queryKey: ["duplicates", name.toLowerCase()],
    queryFn: () =>
      unwrap(api.GET("/api/v1/business-records/check-duplicate", { params: { query: { legalName: name } } })),
    enabled: name.length >= 3,
    staleTime: 60_000,
  });
}

export function useApplicationActions(id: string) {
  const invalidate = useInvalidateApplication(id);
  const path = { params: { path: { id } } };
  const opts = { onSuccess: invalidate };

  return {
    updateApplication: useMutation({
      mutationFn: (body: ApplicationInput) =>
        unwrap(api.PUT("/api/v1/registration-cases/{id}/application", { ...path, body })),
      ...opts,
    }),
    submit: useMutation({
      mutationFn: () => unwrap(api.POST("/api/v1/registration-cases/{id}/submit", path)),
      ...opts,
    }),
    assign: useMutation({
      mutationFn: (body: Schemas["AssignCaseRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/{id}/assignments", { ...path, body })),
      ...opts,
    }),
    completeness: useMutation({
      mutationFn: (body: Schemas["RecordCompletenessRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/{id}/completeness-review", { ...path, body })),
      ...opts,
    }),
    correction: useMutation({
      mutationFn: (body: Schemas["RequestCorrectionRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/{id}/correction-requests", { ...path, body })),
      ...opts,
    }),
    review: useMutation({
      mutationFn: (body: Schemas["RecordReviewRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/{id}/reviews", { ...path, body })),
      ...opts,
    }),
    decision: useMutation({
      mutationFn: (body: Schemas["RecordDecisionRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/{id}/decisions", { ...path, body })),
      ...opts,
    }),
    certificate: useMutation({
      mutationFn: () =>
        unwrap(
          api.POST("/api/v1/documents/cases/{caseId}/generate-provisional", {
            params: { path: { caseId: id } },
          }),
        ),
      ...opts,
    }),
  };
}

// ── Business register ────────────────────────────────────────────────────────

export type RecordFilters = { status?: string; searchTerm?: string; page?: number; pageSize?: number };

export const useRecords = (filters: RecordFilters) =>
  useQuery({
    queryKey: keys.records(filters),
    queryFn: () =>
      unwrap(
        api.GET("/api/v1/business-records", {
          params: { query: { pageSize: 20, ...filters, searchTerm: filters.searchTerm || undefined } },
        }),
      ),
    placeholderData: keepPreviousData,
  });

export const useRecord = (id: string) =>
  useQuery({
    queryKey: keys.record(id),
    queryFn: () => unwrap(api.GET("/api/v1/business-records/{id}", { params: { path: { id } } })),
  });

export const useRecordActivities = (id: string) =>
  useQuery({
    queryKey: keys.recordActivities(id),
    queryFn: () =>
      unwrap(api.GET("/api/v1/business-records/{id}/activities", { params: { path: { id } } })),
  });

export const useRecordRepresentatives = (id: string) =>
  useQuery({
    queryKey: keys.recordRepresentatives(id),
    queryFn: () =>
      unwrap(api.GET("/api/v1/business-records/{id}/representatives", { params: { path: { id } } })),
  });

export function useRecordActions(id: string) {
  const qc = useQueryClient();
  const path = { params: { path: { id } } };
  const onSuccess = () =>
    Promise.all([
      qc.invalidateQueries({ queryKey: ["records"] }),
      qc.invalidateQueries({ queryKey: keys.dashboard }),
    ]);

  return {
    activate: useMutation({
      mutationFn: () => unwrap(api.POST("/api/v1/business-records/{id}/activate", path)),
      onSuccess,
    }),
    setTin: useMutation({
      mutationFn: (tin: string) => unwrap(api.PUT("/api/v1/business-records/{id}/tin", { ...path, body: { tin } })),
      onSuccess,
    }),
    commence: useMutation({
      mutationFn: (signedBy: string) =>
        unwrap(api.POST("/api/v1/business-records/{id}/commencement", { ...path, body: { signedBy } })),
      onSuccess,
    }),
    suspend: useMutation({
      mutationFn: (reason: string) =>
        unwrap(api.POST("/api/v1/business-records/{id}/suspend", { ...path, body: { reason } })),
      onSuccess,
    }),
    revoke: useMutation({
      mutationFn: (reason: string) =>
        unwrap(api.POST("/api/v1/business-records/{id}/revoke", { ...path, body: { reason } })),
      onSuccess,
    }),
    addActivity: useMutation({
      mutationFn: (body: Schemas["AddBusinessActivityRequest"]) =>
        unwrap(api.POST("/api/v1/business-records/{id}/activities", { ...path, body })),
      onSuccess,
    }),
    endActivity: useMutation({
      mutationFn: (activityId: string) =>
        unwrap(
          api.DELETE("/api/v1/business-records/{id}/activities/{activityId}", {
            params: { path: { id, activityId } },
          }),
        ),
      onSuccess,
    }),
    addRepresentative: useMutation({
      mutationFn: (body: Schemas["AddBusinessRepresentativeRequest"]) =>
        unwrap(api.POST("/api/v1/business-records/{id}/representatives", { ...path, body })),
      onSuccess,
    }),
    revokeRepresentative: useMutation({
      mutationFn: ({ repId, reason }: { repId: string; reason: string }) =>
        unwrap(
          api.POST("/api/v1/business-records/{id}/representatives/{repId}/revoke", {
            params: { path: { id, repId } },
            body: { reason, revokedDate: null },
          }),
        ),
      onSuccess,
    }),
  };
}

/** Asks for a change of name, legal form, address or share capital through an application. */
export function useRequestAmendment() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: Schemas["CreateAmendmentCaseRequest"]) =>
      unwrap(api.POST("/api/v1/registration-cases/amendments", { body })),
    onSuccess: () =>
      Promise.all([
        qc.invalidateQueries({ queryKey: ["applications"] }),
        qc.invalidateQueries({ queryKey: keys.dashboard }),
      ]),
  });
}

/** Asks for a change to the register through an application, which a second officer decides. */
export function useRequestRegisterChange() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: Schemas["CreateRegisterChangeRequest"]) =>
      unwrap(api.POST("/api/v1/registration-cases/register-changes", { body })),
    onSuccess: () =>
      Promise.all([
        qc.invalidateQueries({ queryKey: ["applications"] }),
        qc.invalidateQueries({ queryKey: keys.dashboard }),
      ]),
  });
}

// ── Documents ────────────────────────────────────────────────────────────────

export type DocumentFilters = {
  caseId?: string;
  businessRecordId?: string;
  documentType?: string;
  page?: number;
  pageSize?: number;
};

export const useDocuments = (filters: DocumentFilters, enabled = true) =>
  useQuery({
    queryKey: keys.documents(filters),
    queryFn: () =>
      unwrap(api.GET("/api/v1/documents", { params: { query: { pageSize: 20, ...filters } } })),
    placeholderData: keepPreviousData,
    enabled,
  });

export const useDocument = (id: string | null) =>
  useQuery({
    queryKey: keys.document(id ?? ""),
    queryFn: () => unwrap(api.GET("/api/v1/documents/{id}", { params: { path: { id: id! } } })),
    enabled: !!id,
  });

export type UploadInput = {
  file: File;
  title: string;
  documentType: string;
  caseId?: string;
  businessRecordId?: string;
  description?: string;
};

export function useUploadDocument() {
  const qc = useQueryClient();
  return useMutation({
    // Multipart upload: sent with plain fetch, since the generated client models the body as JSON
    mutationFn: async (input: UploadInput) => {
      const form = new FormData();
      form.append("file", input.file);
      form.append("title", input.title);
      form.append("documentType", input.documentType);
      if (input.caseId) form.append("caseId", input.caseId);
      if (input.businessRecordId) form.append("businessRecordId", input.businessRecordId);
      if (input.description) form.append("description", input.description);
      return unwrap<Schemas["UploadDocumentResult"]>(
        fetch("/api/v1/documents", { method: "POST", body: form, credentials: "include" }).then(
          async (response) => ({
            response,
            data: response.ok ? await response.json() : undefined,
            error: response.ok ? undefined : await response.json().catch(() => ({})),
          }),
        ),
      );
    },
    onSuccess: () =>
      Promise.all([
        qc.invalidateQueries({ queryKey: ["documents"] }),
        qc.invalidateQueries({ queryKey: ["applications"] }),
      ]),
  });
}

export const documentDownloadUrl = (id: string) => `/api/v1/documents/${id}/download`;

/** SERVE_F_1-3 filled in from the application, for the applicant to sign. */
export const applicationFormUrl = (caseId: string) => `/api/v1/registration-cases/${caseId}/application-form`;

// ── Certificates ─────────────────────────────────────────────────────────────

/** Issues SERVE's certificates; each issue is archived as a document, so the document lists refresh. */
export function useIssueCertificate() {
  const qc = useQueryClient();
  const onSuccess = () => qc.invalidateQueries({ queryKey: ["documents"] });
  return {
    registration: useMutation({
      mutationFn: (recordId: string) =>
        unwrap(api.POST("/api/v1/business-records/{id}/certificates/registration", { params: { path: { id: recordId } } })),
      onSuccess,
    }),
    authorization: useMutation({
      mutationFn: (recordId: string) =>
        unwrap(api.POST("/api/v1/business-records/{id}/certificates/authorization", { params: { path: { id: recordId } } })),
      onSuccess,
    }),
    endorsement: useMutation({
      mutationFn: (caseId: string) =>
        unwrap(api.POST("/api/v1/registration-cases/{caseId}/certificates/endorsement", { params: { path: { caseId } } })),
      onSuccess,
    }),
  };
}

// ── Fee receipt ──────────────────────────────────────────────────────────────

export const useFeeSchedule = () =>
  useQuery({
    queryKey: ["fee-schedule"],
    queryFn: () => unwrap(api.GET("/api/v1/fee-schedule")),
    staleTime: Infinity,
  });

export function useIssueFeeReceipt() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ caseId, body }: { caseId: string; body: Schemas["IssueFeeReceiptRequest"] }) =>
      unwrap(api.POST("/api/v1/registration-cases/{caseId}/fee-receipt", { params: { path: { caseId } }, body })),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["documents"] }),
  });
}

// ── Reports ──────────────────────────────────────────────────────────────────

export type ReportFilters = {
  fromDateUtc?: string;
  toDateUtc?: string;
  status?: string;
  caseType?: string;
  page?: number;
  pageSize?: number;
};

export const useCaseReport = (filters: ReportFilters) =>
  useQuery({
    queryKey: keys.report(filters),
    queryFn: () =>
      unwrap(api.GET("/api/v1/reports/cases", { params: { query: { pageSize: 25, ...filters } } })),
    placeholderData: keepPreviousData,
  });

export function caseReportExportUrl(filters: Omit<ReportFilters, "page" | "pageSize">) {
  const qs = new URLSearchParams(
    Object.entries(filters).filter(([, v]) => !!v) as [string, string][],
  ).toString();
  return `/api/v1/reports/cases/export${qs ? `?${qs}` : ""}`;
}

// ── Notifications ────────────────────────────────────────────────────────────

export const useNotifications = () =>
  useQuery({
    queryKey: keys.notifications,
    queryFn: () =>
      unwrap(api.GET("/api/v1/notifications", { params: { query: { page: 1, pageSize: 20 } } })),
    refetchInterval: 60_000,
  });

export function useNotificationActions() {
  const qc = useQueryClient();
  const onSuccess = () => qc.invalidateQueries({ queryKey: keys.notifications });
  return {
    markRead: useMutation({
      mutationFn: (id: string) =>
        unwrap(api.POST("/api/v1/notifications/{id}/read", { params: { path: { id } } })),
      onSuccess,
    }),
    markAllRead: useMutation({
      mutationFn: () => unwrap(api.POST("/api/v1/notifications/read-all")),
      onSuccess,
    }),
  };
}

// ── User directory ───────────────────────────────────────────────────────────

export type DirectoryUser = Schemas["UserDirectoryEntryDto"];

/** The staff-visible user directory, cached for the session; used to show names instead of IDs. */
export function useUserDirectory() {
  const query = useQuery({
    queryKey: keys.users,
    queryFn: () => unwrap(api.GET("/api/v1/users")),
    staleTime: 10 * 60_000,
  });
  const byId = useMemo(() => new Map((query.data ?? []).map((u) => [u.id, u])), [query.data]);
  return { ...query, byId };
}

// ── Name reservations (Certificates of Admissibility) ───────────────────────

export type NameReservation = Schemas["NameReservationDto"];
export type NameFilters = { state?: string; searchTerm?: string; page?: number; pageSize?: number };

export const useNameReservations = (filters: NameFilters, enabled = true) =>
  useQuery({
    queryKey: ["names", filters],
    queryFn: () =>
      unwrap(
        api.GET("/api/v1/name-reservations", {
          params: { query: { pageSize: 20, ...filters, searchTerm: filters.searchTerm || undefined } },
        }),
      ),
    placeholderData: keepPreviousData,
    enabled,
  });

/** SERVE's public name check: is the name free, and which registered or reserved names resemble it. */
export function useNameCheck(name: string) {
  const search = name.trim();
  return useQuery({
    queryKey: ["names", "check", search.toLowerCase()],
    queryFn: () => unwrap(api.GET("/api/v1/public/names", { params: { query: { search } } })),
    enabled: search.length >= 3,
    staleTime: 30_000,
  });
}

export function useNameActions() {
  const qc = useQueryClient();
  const onSuccess = () =>
    Promise.all([
      qc.invalidateQueries({ queryKey: ["names"] }),
      qc.invalidateQueries({ queryKey: ["applications"] }),
    ]);
  return {
    request: useMutation({
      mutationFn: (body: Schemas["RequestNameReservationRequest"]) =>
        unwrap(api.POST("/api/v1/name-reservations", { body })),
      onSuccess,
    }),
    approve: useMutation({
      mutationFn: (id: string) =>
        unwrap(api.POST("/api/v1/name-reservations/{id}/approve", { params: { path: { id } } })),
      onSuccess,
    }),
    reject: useMutation({
      mutationFn: ({ id, reason }: { id: string; reason: string }) =>
        unwrap(api.POST("/api/v1/name-reservations/{id}/reject", { params: { path: { id } }, body: { reason } })),
      onSuccess,
    }),
  };
}

// ── Activity catalog ─────────────────────────────────────────────────────────

export type Activity = Schemas["ActivityDto"];

export const useActivities = (includeInactive = false) =>
  useQuery({
    queryKey: keys.activities(includeInactive),
    queryFn: () => unwrap(api.GET("/api/v1/activities", { params: { query: { includeInactive } } })),
    staleTime: 60_000,
  });

export type ClassificationSection = Schemas["ClassificationSectionDto"];

/** The catalog arranged as Decree-Law 83/2022 lists it: section, division, group, class. */
export const useClassification = (includeInactive = false) =>
  useQuery({
    queryKey: [...keys.activities(includeInactive), "classification"],
    queryFn: () =>
      unwrap(api.GET("/api/v1/activities/classification", { params: { query: { includeInactive } } })),
    staleTime: 5 * 60_000,
  });

export function useActivityActions() {
  const qc = useQueryClient();
  const onSuccess = () => qc.invalidateQueries({ queryKey: ["activities"] });
  return {
    update: useMutation({
      mutationFn: ({ id, body }: { id: string; body: Schemas["UpdateActivityRequest"] }) =>
        unwrap(api.PUT("/api/v1/activities/{id}", { params: { path: { id } }, body })),
      onSuccess,
    }),
    retire: useMutation({
      mutationFn: (id: string) => unwrap(api.POST("/api/v1/activities/{id}/retire", { params: { path: { id } } })),
      onSuccess,
    }),
    reactivate: useMutation({
      mutationFn: (id: string) => unwrap(api.POST("/api/v1/activities/{id}/reactivate", { params: { path: { id } } })),
      onSuccess,
    }),
  };
}

// -- Configuration: process rules ---------------------------------------------

export const useProcessSettings = () =>
  useQuery({
    queryKey: ["process-settings"],
    queryFn: () => unwrap(api.GET("/api/v1/process-settings")),
  });

export function useUpdateProcessSettings() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: Schemas["ProcessSettingsDto"]) => unwrap(api.PUT("/api/v1/process-settings", { body })),
    // Open applications and businesses show what the rules ask for
    onSuccess: () => qc.invalidateQueries(),
  });
}

// -- Configuration: load the existing register ---------------------------------

export const useLegacyLists = (enabled = true) =>
  useQuery({
    queryKey: ["legacy-import"],
    queryFn: () => unwrap(api.GET("/api/v1/admin/legacy-import")),
    enabled,
  });

export function useLoadLegacyList() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (key: string) =>
      unwrap(api.POST("/api/v1/admin/legacy-import/{key}/load", { params: { path: { key } } })),
    onSuccess: () =>
      Promise.all([
        qc.invalidateQueries({ queryKey: ["legacy-import"] }),
        qc.invalidateQueries({ queryKey: ["records"] }),
        qc.invalidateQueries({ queryKey: keys.dashboard }),
      ]),
  });
}

// ── Workspace tabs ───────────────────────────────────────────────────────────

/** Name of the record open at `path`, once its page has loaded it; never fetches by itself. */
export function useOpenRecordName(path: string): string | undefined {
  const [, area, id = ""] = path.split("/");
  const application = useQuery({
    queryKey: keys.application(id),
    queryFn: () => unwrap(api.GET("/api/v1/registration-cases/{id}", { params: { path: { id } } })),
    enabled: false,
  });
  const record = useQuery({
    queryKey: keys.record(id),
    queryFn: () => unwrap(api.GET("/api/v1/business-records/{id}", { params: { path: { id } } })),
    enabled: false,
  });
  return area === "applications" ? application.data?.caseReference : area === "register" ? record.data?.legalName : undefined;
}
