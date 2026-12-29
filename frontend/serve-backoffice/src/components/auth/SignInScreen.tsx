"use client";

import { ThemeToggleButton } from "@/components/common/ThemeToggleButton";
import { TextField } from "@/components/form/Field";
import Alert from "@/components/ui/alert/Alert";
import Button from "@/components/ui/button/Button";
import { ApiError } from "@/lib/api/client";
import { useAuth } from "@/lib/auth";
import { useTranslations } from "next-intl";
import Image from "next/image";
import { useState } from "react";

/** The registration workflow in menu order, shown beside the form. */
const STAGES = ["names", "intake", "review", "decision", "register"] as const;

export default function SignInScreen({
  applicantSignedIn = false,
}: {
  applicantSignedIn?: boolean;
}) {
  const t = useTranslations("auth");
  const tApp = useTranslations("app");
  const tNav = useTranslations("nav");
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
      setError(
        err instanceof ApiError && err.status === 401
          ? t("invalid")
          : String((err as Error).message),
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="flex min-h-screen flex-col bg-canvas dark:bg-gray-900">
      <div className="flex flex-1 flex-col lg:flex-row">
        {/* Institution side: who runs the system and what it covers */}
        <aside className="relative hidden flex-col justify-between bg-brand-950 bg-plan p-12 [--plan-line:rgba(255,255,255,0.05)] lg:flex lg:w-[46%] xl:p-16 dark:border-e dark:border-gray-800">
          <Image
            src="/images/logo/logo-dark.svg"
            alt={tApp("name")}
            width={204}
            height={48}
            priority
          />

          <div className="max-w-lg py-12">
            <p className="label-mono text-accent">{tApp("org")}</p>
            <h2 className="mt-4 text-title-md font-semibold tracking-tight text-white">
              {tApp("tagline")}
            </h2>
            <ol className="mt-10 border-t border-white/15">
              {STAGES.map((stage, i) => (
                <li
                  key={stage}
                  className="flex items-baseline gap-5 border-b border-white/15 py-3"
                >
                  <span
                    aria-hidden="true"
                    className="font-mono text-theme-xs text-accent"
                  >
                    {i + 1}
                  </span>
                  <span className="text-sm text-brand-100">{tNav(stage)}</span>
                </li>
              ))}
            </ol>
          </div>

          <p className="max-w-md border-s-3 border-accent ps-4 text-theme-sm text-brand-100">
            {t("notice")}
          </p>
        </aside>

        {/* Form side */}
        <div className="flex flex-1 flex-col">
          <div className="flex items-center justify-between px-6 py-5 sm:px-10">
            <span>
              <Image
                src="/images/logo/logo.svg"
                alt={tApp("name")}
                width={170}
                height={40}
                className="lg:hidden dark:hidden"
              />
              <Image
                src="/images/logo/logo-dark.svg"
                alt={tApp("name")}
                width={170}
                height={40}
                className="hidden dark:block lg:dark:hidden"
              />
            </span>
            <ThemeToggleButton />
          </div>

          <main className="flex flex-1 items-center justify-center px-4 py-8 sm:px-10">
            <div className="w-full max-w-md">
              <div className="border border-t-4 border-gray-200 border-t-brand-500 bg-white p-6 shadow-theme-md sm:p-10 dark:border-gray-800 dark:border-t-accent dark:bg-gray-dark">
                <h1 className="text-title-sm font-semibold tracking-tight text-gray-800 dark:text-white/90">
                  {t("title")}
                </h1>
                <p className="mt-2 mb-8 text-sm text-gray-500 dark:text-gray-400">
                  {t("subtitle")}
                </p>
                {applicantSignedIn ? (
                  <div className="space-y-4">
                    <Alert
                      variant="info"
                      title={t("applicantTitle")}
                      message={t("applicantMessage")}
                    />
                    <Button variant="outline" onClick={signOut}>
                      {t("signOut")}
                    </Button>
                  </div>
                ) : (
                  <form
                    onSubmit={handleSubmit}
                    className="space-y-5"
                    noValidate
                  >
                    {error && (
                      <div role="alert">
                        <Alert
                          variant="error"
                          title={error}
                          message={t("lockedHint")}
                        />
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
                    <PasswordField
                      label={t("password")}
                      value={password}
                      onChange={setPassword}
                    />
                    <Button
                      type="submit"
                      className="w-full"
                      loading={submitting}
                      disabled={!email || !password}
                    >
                      {submitting ? t("submitting") : t("submit")}
                    </Button>
                  </form>
                )}
              </div>
              <p className="mt-5 text-center text-theme-sm text-gray-500 dark:text-gray-400">
                {t("help")}
              </p>
              <p className="mt-6 border-t border-gray-200 pt-4 text-center text-theme-xs text-gray-500 lg:hidden dark:border-gray-800 dark:text-gray-400">
                {t("notice")}
              </p>
            </div>
          </main>
        </div>
      </div>
      <footer className="border-t border-gray-200 px-6 py-4 text-center text-theme-xs text-gray-500 sm:px-10 lg:text-end dark:border-gray-800 dark:text-gray-400">
        {t("rights", { year: new Date().getFullYear() })}
      </footer>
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
      <label
        htmlFor="signin-password"
        className="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400"
      >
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
