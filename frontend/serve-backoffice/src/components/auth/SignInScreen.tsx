"use client";

import GridShape from "@/components/common/GridShape";
import ThemeTogglerTwo from "@/components/common/ThemeTogglerTwo";
import { TextField } from "@/components/form/Field";
import Alert from "@/components/ui/alert/Alert";
import Button from "@/components/ui/button/Button";
import { ApiError } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { useTranslations } from "next-intl";
import Image from "next/image";
import { useState } from "react";

export default function SignInScreen({ applicantSignedIn = false }: { applicantSignedIn?: boolean }) {
  const t = useTranslations("auth");
  const tApp = useTranslations("app");
  const { signIn, signOut } = useAuth();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      await signIn(email.trim(), password);
    } catch (err) {
      setError(err instanceof ApiError && err.status === 401 ? t("invalid") : String((err as Error).message));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="relative z-1 bg-white dark:bg-gray-900">
      <div className="relative flex min-h-screen w-full flex-col justify-center lg:flex-row">
        <div className="flex w-full flex-1 flex-col justify-center px-6 py-10 lg:w-1/2">
          <div className="mx-auto w-full max-w-md">
            <Image
              src="/images/logo/logo.svg"
              alt={tApp("name")}
              width={170}
              height={40}
              className="mb-10 dark:hidden lg:hidden"
            />
            <Image
              src="/images/logo/logo-dark.svg"
              alt={tApp("name")}
              width={170}
              height={40}
              className="mb-10 hidden dark:block lg:hidden dark:lg:hidden"
            />
            <h1 className="mb-2 text-title-sm font-semibold text-gray-800 dark:text-white/90">{t("title")}</h1>
            <p className="mb-8 text-sm text-gray-500 dark:text-gray-400">{t("subtitle")}</p>

            {applicantSignedIn ? (
              <div className="space-y-4">
                <Alert variant="info" title={t("applicantTitle")} message={t("applicantMessage")} />
                <Button variant="outline" onClick={signOut}>
                  {t("signOut")}
                </Button>
              </div>
            ) : (
              <form onSubmit={handleSubmit} className="space-y-5" noValidate>
                {error && (
                  <div role="alert">
                    <Alert variant="error" title={error} message={t("lockedHint")} />
                  </div>
                )}
                <TextField
                  label={t("email")}
                  type="email"
                  autoComplete="username"
                  required
                  value={email}
                  onChange={setEmail}
                />
                <PasswordField label={t("password")} value={password} onChange={setPassword} />
                <Button type="submit" className="w-full" loading={submitting} disabled={!email || !password}>
                  {submitting ? t("submitting") : t("submit")}
                </Button>
              </form>
            )}
          </div>
        </div>

        <div className="hidden w-full items-center bg-brand-950 lg:grid lg:w-1/2 dark:bg-white/5">
          <div className="relative z-1 flex items-center justify-center">
            <GridShape />
            <div className="flex max-w-xs flex-col items-center text-center">
              <Image src="/images/logo/auth-logo.svg" alt="" width={231} height={48} className="mb-4 h-auto" />
              <p className="text-gray-400 dark:text-white/60">{tApp("tagline")}</p>
            </div>
          </div>
        </div>

        <div className="fixed end-6 bottom-6 z-50 hidden sm:block">
          <ThemeTogglerTwo />
        </div>
      </div>
    </div>
  );
}

function PasswordField({
  label,
  value,
  onChange,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
}) {
  const t = useTranslations("auth");
  const [visible, setVisible] = useState(false);
  return (
    <div>
      <label htmlFor="signin-password" className="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400">
        {label}
      </label>
      <div className="relative">
        <input
          id="signin-password"
          type={visible ? "text" : "password"}
          autoComplete="current-password"
          required
          value={value}
          onChange={(e) => onChange(e.target.value)}
          className="h-11 w-full rounded-lg border border-gray-300 bg-transparent ps-4 pe-20 text-sm text-gray-800 shadow-theme-xs focus:border-brand-300 focus:ring-3 focus:ring-brand-500/15 focus:outline-hidden dark:border-gray-700 dark:bg-gray-900 dark:text-white/90"
        />
        <button
          type="button"
          onClick={() => setVisible((v) => !v)}
          className="absolute inset-e-2 top-1/2 -translate-y-1/2 rounded-md px-2 py-1 text-theme-xs font-medium text-gray-500 hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-white/5"
        >
          {visible ? t("hidePassword") : t("showPassword")}
        </button>
      </div>
    </div>
  );
}
