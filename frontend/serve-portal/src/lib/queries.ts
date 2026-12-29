"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, unwrap, type Schemas } from "./api/client";

// The API scopes every applicant request to the signed-in user's own data
// (RegistrationCasesController, DocumentsController, MyBusinessesController).

export const keys = {
  applications: ["applications"] as const,
  application: (id: string) => ["applications", id] as const,
  documents: (caseId: string) => ["documents", caseId] as const,
  businesses: ["businesses"] as const,
  notifications: ["notifications"] as const,
};

// ── Applications ─────────────────────────────────────────────────────────────

export const useMyApplications = () =>
  useQuery({
    queryKey: keys.applications,
    // An applicant's list is short; one page of 100 covers it
    queryFn: () => unwrap(api.GET("/api/v1/registration-cases", { params: { query: { pageSize: 100 } } })),
  });

export const useApplication = (id: string) =>
  useQuery({
    queryKey: keys.application(id),
    queryFn: () => unwrap(api.GET("/api/v1/registration-cases/{id}", { params: { path: { id } } })),
  });

export function useStartApplication() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (body: Schemas["CreateRegistrationCaseRequest"]) =>
      unwrap(api.POST("/api/v1/registration-cases", { body })),
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.applications }),
  });
}

export type ApplicationInput = Schemas["ApplicationRequest"];

export function useApplicationActions(id: string) {
  const qc = useQueryClient();
  const onSuccess = () =>
    Promise.all([
      qc.invalidateQueries({ queryKey: keys.applications }),
      qc.invalidateQueries({ queryKey: keys.notifications }),
    ]);

  return {
    updateApplication: useMutation({
      mutationFn: (body: ApplicationInput) =>
        unwrap(api.PUT("/api/v1/registration-cases/{id}/application", { params: { path: { id } }, body })),
      onSuccess,
    }),
    submit: useMutation({
      mutationFn: () => unwrap(api.POST("/api/v1/registration-cases/{id}/submit", { params: { path: { id } } })),
      onSuccess,
    }),
  };
}

// ── Business names (Certificates of Admissibility) ──────────────────────────

export type NameReservation = Schemas["NameReservationDto"];

export const useMyNames = () =>
  useQuery({
    queryKey: ["names"],
    queryFn: () => unwrap(api.GET("/api/v1/name-reservations", { params: { query: { pageSize: 100 } } })),
  });

/** Process rules SERVE has switched on, to explain what a request needs. */
export const useProcessSettings = () =>
  useQuery({
    queryKey: ["process-settings"],
    queryFn: () => unwrap(api.GET("/api/v1/process-settings")),
  });

/** SERVE's public name check; works without signing in. */
export function useNameCheck(name: string) {
  const search = name.trim();
  return useQuery({
    queryKey: ["names", "check", search.toLowerCase()],
    queryFn: () => unwrap(api.GET("/api/v1/public/names", { params: { query: { search } } })),
    enabled: search.length >= 3,
    staleTime: 30_000,
  });
}

export function useRequestName() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (name: string) => unwrap(api.POST("/api/v1/name-reservations", { body: { name, approveNow: false } })),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["names"] }),
  });
}

/** Public check that a business number (NUE) is on the register; works without signing in. */
export function useVerifyBusiness(number: string) {
  const businessNumber = number.trim().toUpperCase();
  return useQuery({
    queryKey: ["verify", businessNumber],
    queryFn: () =>
      unwrap(api.GET("/api/v1/public/businesses/{businessNumber}", { params: { path: { businessNumber } } })),
    enabled: businessNumber.length > 0,
    retry: false,
  });
}

// ── Documents ────────────────────────────────────────────────────────────────

export const useApplicationDocuments = (caseId: string) =>
  useQuery({
    queryKey: keys.documents(caseId),
    queryFn: () => unwrap(api.GET("/api/v1/documents", { params: { query: { caseId, pageSize: 100 } } })),
  });

/** Documents SERVE requires for this business type. Keyed under the case's documents so uploads refresh it. */
export const useDocumentChecklist = (caseId: string, businessType: string) =>
  useQuery({
    queryKey: [...keys.documents(caseId), "checklist", businessType],
    queryFn: () =>
      unwrap(api.GET("/api/v1/registration-cases/{id}/document-checklist", { params: { path: { id: caseId } } })),
  });

export type UploadInput = { caseId: string; file: File; title: string; documentType: string };

export function useUploadDocument() {
  const qc = useQueryClient();
  return useMutation({
    // Multipart upload: sent with plain fetch, since the generated client models the body as JSON
    mutationFn: async (input: UploadInput) => {
      const form = new FormData();
      form.append("file", input.file);
      form.append("title", input.title);
      form.append("documentType", input.documentType);
      form.append("caseId", input.caseId);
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
    onSuccess: (_, input) => qc.invalidateQueries({ queryKey: keys.documents(input.caseId) }),
  });
}

export const documentDownloadUrl = (id: string) => `/api/v1/documents/${id}/download`;

// ── Businesses ───────────────────────────────────────────────────────────────

export const useMyBusinesses = () =>
  useQuery({
    queryKey: keys.businesses,
    queryFn: () => unwrap(api.GET("/api/v1/my/businesses")),
  });

export function useBusinessChanges() {
  const qc = useQueryClient();
  const onSuccess = () =>
    Promise.all([
      qc.invalidateQueries({ queryKey: keys.businesses }),
      qc.invalidateQueries({ queryKey: keys.applications }),
    ]);
  return {
    amend: useMutation({
      mutationFn: (body: Schemas["CreateAmendmentCaseRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/amendments", { body })),
      onSuccess,
    }),
    renew: useMutation({
      mutationFn: (body: Schemas["CreateRenewalCaseRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/renewals", { body })),
      onSuccess,
    }),
    addActivities: useMutation({
      mutationFn: (body: Schemas["CreateActivityAdditionRequest"]) =>
        unwrap(api.POST("/api/v1/registration-cases/activity-additions", { body })),
      onSuccess,
    }),
  };
}

/** SERVE's economic activity catalog (active entries), for choosing activities to add. */
export type ClassificationSection = Schemas["ClassificationSectionDto"];

/** The catalog arranged as Decree-Law 83/2022 lists it: section, division, group, class. */
export const useClassification = (includeInactive = false) =>
  useQuery({
    queryKey: ["activities", "classification", { includeInactive }],
    queryFn: () =>
      unwrap(api.GET("/api/v1/activities/classification", { params: { query: { includeInactive } } })),
    staleTime: 5 * 60_000,
  });

export const useActivityCatalog = (enabled = true) =>
  useQuery({
    queryKey: ["activities"],
    queryFn: () => unwrap(api.GET("/api/v1/activities")),
    staleTime: 5 * 60_000,
    enabled,
  });

// ── Notifications ────────────────────────────────────────────────────────────

export const useNotifications = () =>
  useQuery({
    queryKey: keys.notifications,
    queryFn: () => unwrap(api.GET("/api/v1/notifications", { params: { query: { page: 1, pageSize: 30 } } })),
    refetchInterval: 60_000,
  });

export function useNotificationActions() {
  const qc = useQueryClient();
  const onSuccess = () => qc.invalidateQueries({ queryKey: keys.notifications });
  return {
    markRead: useMutation({
      mutationFn: (id: string) => unwrap(api.POST("/api/v1/notifications/{id}/read", { params: { path: { id } } })),
      onSuccess,
    }),
    markAllRead: useMutation({
      mutationFn: () => unwrap(api.POST("/api/v1/notifications/read-all")),
      onSuccess,
    }),
  };
}
