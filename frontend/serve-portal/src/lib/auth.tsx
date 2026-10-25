"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createContext, useContext, useEffect } from "react";
import { api, setUnauthorizedHandler, unwrap, type Schemas } from "./api/client";
import { STAFF_ROLES } from "./domain";

export type SessionUser = Schemas["LoginResponse"];

type AuthContextValue = {
  user: SessionUser | null;
  isLoading: boolean;
  /** Staff accounts belong in the back office, not the portal. */
  isStaff: boolean;
  signIn: (email: string, password: string) => Promise<SessionUser>;
  register: (input: Schemas["RegisterRequest"]) => Promise<SessionUser>;
  signOut: () => Promise<void>;
};

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

const ME_KEY = ["auth", "me"] as const;

// /auth/session always answers 200, so a signed-out visitor does not log a 401
async function fetchMe(): Promise<SessionUser | null> {
  const session = await unwrap(api.GET("/api/v1/auth/session"));
  return session.authenticated ? session.user : null;
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const queryClient = useQueryClient();
  const me = useQuery({ queryKey: ME_KEY, queryFn: fetchMe, staleTime: 5 * 60_000, retry: false });

  // Any 401 from a data request means the session expired: drop cached data and show sign-in
  useEffect(() => {
    setUnauthorizedHandler(() => {
      queryClient.clear();
      queryClient.setQueryData(ME_KEY, null);
    });
    return () => setUnauthorizedHandler(null);
  }, [queryClient]);

  const onSignedIn = (user: SessionUser) => {
    queryClient.clear();
    queryClient.setQueryData(ME_KEY, user);
  };

  const signInMutation = useMutation({
    mutationFn: (body: { email: string; password: string }) => unwrap(api.POST("/api/v1/auth/login", { body })),
    onSuccess: onSignedIn,
  });

  const registerMutation = useMutation({
    mutationFn: (body: Schemas["RegisterRequest"]) => unwrap(api.POST("/api/v1/auth/register", { body })),
    onSuccess: onSignedIn,
  });

  const signOut = async () => {
    await api.POST("/api/v1/auth/logout");
    queryClient.clear();
    queryClient.setQueryData(ME_KEY, null);
  };

  const user = me.data ?? null;

  return (
    <AuthContext.Provider
      value={{
        user,
        isLoading: me.isLoading,
        isStaff: !!user?.roles.some((r) => STAFF_ROLES.includes(r)),
        signIn: (email, password) => signInMutation.mutateAsync({ email, password }),
        register: (input) => registerMutation.mutateAsync(input),
        signOut,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within an AuthProvider");
  return ctx;
}
