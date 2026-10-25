"use client";

import { FieldShell, TextField } from "@/components/form/Field";
import Alert from "@/components/ui/alert/Alert";
import Button from "@/components/ui/button/Button";
import { Link, useRouter } from "@/i18n/navigation";
import { ApiError } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { useTranslations } from "next-intl";
import { useSearchParams } from "next/navigation";
import { useState } from "react";

// Post-sign-in destinations are limited to the portal's own sections, so a crafted
// ?next= value (e.g. "//host" or "/\host", which browsers treat as another site) cannot
// redirect the user off the portal.
const SAFE_NEXT = /^\/(applications|businesses|notifications)(\/[A-Za-z0-9-]*)*$/;

function useNextPath() {
  const next = useSearchParams().get("next");
  return next && SAFE_NEXT.test(next) ? next : "/applications";
}

export function SignInForm() {
  const t = useTranslations("auth");
  const tNav = useTranslations("nav");
  const { signIn } = useAuth();
  const router = useRouter();
  const next = useNextPath();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      await signIn(email.trim(), password);
      router.replace(next);
    } catch (err) {
      setError(err instanceof ApiError && err.status === 401 ? t("invalid") : (err as Error).message);
      setSubmitting(false);
    }
  };

  return (
    <AuthCard title={t("signInTitle")} lead={t("signInLead")}>
      <form onSubmit={submit} className="space-y-5" noValidate>
        {error && (
          <div role="alert">
            <Alert variant="error" title={error} message={t("lockedHint")} />
          </div>
        )}
        <TextField label={t("email")} type="email" autoComplete="username" required value={email} onChange={setEmail} />
        <PasswordField label={t("password")} autoComplete="current-password" value={password} onChange={setPassword} />
        <Button type="submit" className="w-full" loading={submitting} disabled={!email || !password}>
          {submitting ? t("signingIn") : t("signIn")}
        </Button>
      </form>
      <p className="mt-6 text-center text-sm text-gray-500 dark:text-gray-400">
        {t("noAccount")}{" "}
        <Link href={`/register${next !== "/applications" ? `?next=${encodeURIComponent(next)}` : ""}`} className="font-medium text-brand-600 hover:underline dark:text-brand-400">
          {tNav("createAccount")}
        </Link>
      </p>
    </AuthCard>
  );
}

export function RegisterForm() {
  const t = useTranslations("auth");
  const tNav = useTranslations("nav");
  const { register } = useAuth();
  const router = useRouter();
  const next = useNextPath();
  const [displayName, setDisplayName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  // Mirrors the API's Identity password policy (DependencyInjection.cs)
  const passwordOk = password.length >= 8 && /\d/.test(password) && /[a-z]/.test(password);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      await register({ displayName: displayName.trim(), email: email.trim(), password });
      router.replace(next);
    } catch (err) {
      setError((err as Error).message);
      setSubmitting(false);
    }
  };

  return (
    <AuthCard title={t("registerTitle")} lead={t("registerLead")}>
      <form onSubmit={submit} className="space-y-5" noValidate>
        {error && (
          <div role="alert">
            <Alert variant="error" title={error} message="" />
          </div>
        )}
        <TextField label={t("name")} autoComplete="name" maxLength={200} required value={displayName} onChange={setDisplayName} />
        <TextField label={t("email")} type="email" autoComplete="email" maxLength={256} required value={email} onChange={setEmail} />
        <PasswordField
          label={t("password")}
          hint={t("passwordHint")}
          autoComplete="new-password"
          value={password}
          onChange={setPassword}
        />
        <Button
          type="submit"
          className="w-full"
          loading={submitting}
          disabled={!displayName.trim() || !email.trim() || !passwordOk}
        >
          {submitting ? t("registering") : t("register")}
        </Button>
      </form>
      <p className="mt-6 text-center text-sm text-gray-500 dark:text-gray-400">
        {t("haveAccount")}{" "}
        <Link href="/signin" className="font-medium text-brand-600 hover:underline dark:text-brand-400">
          {tNav("signIn")}
        </Link>
      </p>
    </AuthCard>
  );
}

function AuthCard({ title, lead, children }: { title: string; lead: string; children: React.ReactNode }) {
  return (
    <div className="mx-auto w-full max-w-md">
      <h1 className="text-title-sm font-semibold text-gray-800 dark:text-white/90">{title}</h1>
      <p className="mt-2 mb-8 text-sm text-gray-500 dark:text-gray-400">{lead}</p>
      {children}
    </div>
  );
}

function PasswordField({
  label,
  hint,
  autoComplete,
  value,
  onChange,
}: {
  label: string;
  hint?: string;
  autoComplete: string;
  value: string;
  onChange: (value: string) => void;
}) {
  const t = useTranslations("auth");
  const [visible, setVisible] = useState(false);
  return (
    <FieldShell label={label} hint={hint}>
      {({ id, describedBy }) => (
        <div className="relative">
          <input
            id={id}
            type={visible ? "text" : "password"}
            autoComplete={autoComplete}
            required
            value={value}
            onChange={(e) => onChange(e.target.value)}
            aria-describedby={describedBy}
            className="h-11 w-full rounded-lg border border-gray-300 bg-transparent ps-4 pe-20 text-sm text-gray-800 shadow-theme-xs focus:border-brand-300 focus:ring-3 focus:ring-brand-500/15 focus:outline-hidden dark:border-gray-700 dark:bg-gray-900 dark:text-white/90"
          />
          <button
            type="button"
            onClick={() => setVisible((v) => !v)}
            aria-pressed={visible}
            className="absolute inset-e-2 top-1/2 -translate-y-1/2 rounded-md px-2 py-1 text-theme-xs font-medium text-gray-500 hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-white/5"
          >
            {visible ? t("hidePassword") : t("showPassword")}
          </button>
        </div>
      )}
    </FieldShell>
  );
}
