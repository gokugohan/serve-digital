"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createContext, useContext, useEffect } from "react";
import { api, setUnauthorizedHandler, unwrap, type Schemas } from "./api/client";
import { can, STAFF_ROLES, type Permission } from "./domain";

export type SessionUser = Schemas["LoginResponse"];

type AuthContextValue = {
  user: SessionUser | null;
  isLoading: boolean;
  isStaff: boolean;
  can: (permission: Permission) => boolean;
  signIn: (email: string, password: string) => Promise<SessionUser>;
  signOut: () => Promise<void>;
};

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

const ME_KEY = ["auth", "me"] as const;

// /auth/session always answers 200, so a signed-out start-up does not log a 401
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

  const signInMutation = useMutation({
    mutationFn: (body: { email: string; password: string }) =>
      unwrap(api.POST("/api/v1/auth/login", { body })),
    onSuccess: (user) => {
      queryClient.clear();
      queryClient.setQueryData(ME_KEY, user);
    },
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
        isStaff: !!user?.roles.some((r) => STAFF_ROLES.includes(r as never)),
        can: (permission) => can(user?.roles, permission),
        signIn: (email, password) => signInMutation.mutateAsync({ email, password }),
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
