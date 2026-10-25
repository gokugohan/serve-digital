import createClient, { type Middleware } from "openapi-fetch";
import type { components, paths } from "./schema";

export type Schemas = components["schemas"];

/** Error raised for any non-2xx API response, carrying the API's own message when it sends one. */
export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

// Requests go to the same origin and are proxied to the API by next.config.ts rewrites,
// so the HttpOnly session cookie is sent automatically.
export const api = createClient<paths>({
  baseUrl: typeof window === "undefined" ? "http://localhost" : window.location.origin,
  credentials: "include",
  headers: { Accept: "application/json" },
});

let onUnauthorized: (() => void) | null = null;

/** Registers the handler invoked when the session has expired (any 401 outside /auth). */
export function setUnauthorizedHandler(handler: (() => void) | null) {
  onUnauthorized = handler;
}

const authMiddleware: Middleware = {
  onResponse({ request, response }) {
    if (response.status === 401 && !new URL(request.url).pathname.startsWith("/api/v1/auth/")) {
      onUnauthorized?.();
    }
    return response;
  },
};
api.use(authMiddleware);

type ErrorBody = { error?: string; title?: string; detail?: string; errors?: Record<string, string[]> };

function messageFrom(status: number, body: unknown): string {
  const b = (body ?? {}) as ErrorBody;
  if (b.error) return b.error;
  if (b.errors) {
    const first = Object.values(b.errors).flat()[0];
    if (first) return first;
  }
  if (b.detail) return b.detail;
  if (b.title) return b.title;
  if (status === 403) return "You do not have permission to do this.";
  if (status === 404) return "This item could not be found.";
  return `Request failed (HTTP ${status}).`;
}

/**
 * Unwraps an openapi-fetch result: returns `data`, or throws ApiError with the API's message.
 * Usage: `const cases = await unwrap(api.GET("/api/v1/registration-cases"))`
 */
export async function unwrap<T>(
  promise: Promise<{ data?: T; error?: unknown; response: Response }>,
): Promise<T> {
  const { data, error, response } = await promise;
  if (!response.ok) throw new ApiError(response.status, messageFrom(response.status, error));
  return data as T;
}

/** Number fields are typed `number | string` in the OpenAPI document; they are always numbers on the wire. */
export const num = (value: number | string | null | undefined) => Number(value ?? 0);
