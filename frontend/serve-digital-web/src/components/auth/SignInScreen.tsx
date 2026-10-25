"use client";

import { useState } from "react";
import { Building2, Loader2, Lock } from "lucide-react";

interface SignInScreenProps {
  onSignIn: (email: string, password: string) => Promise<void>;
  error: string | null;
}

export default function SignInScreen({ onSignIn, error }: SignInScreenProps) {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      await onSignIn(email.trim(), password);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <main className="min-h-screen bg-[#070b12] text-slate-100 flex items-center justify-center p-4">
      <div className="w-full max-w-sm bg-[#0c121e] border border-slate-800/80 rounded-2xl p-6 shadow-2xl space-y-6">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-linear-to-br from-emerald-500 to-teal-700 flex items-center justify-center ring-1 ring-emerald-400/30">
            <Building2 className="w-5 h-5 text-emerald-100" aria-hidden="true" />
          </div>
          <div>
            <h1 className="text-base font-bold text-white tracking-tight">SERVE Digital</h1>
            <p className="text-[11px] text-slate-400">Serviço de Registo Empresarial, I.P.</p>
          </div>
        </div>

        <form onSubmit={handleSubmit} className="space-y-4" noValidate>
          {error && (
            <div
              role="alert"
              className="p-3 bg-rose-500/10 border border-rose-500/20 rounded-lg text-rose-400 text-xs"
            >
              {error}
            </div>
          )}

          <div>
            <label htmlFor="signin-email" className="text-[11px] text-slate-400 block mb-1">
              Email
            </label>
            <input
              id="signin-email"
              type="email"
              autoComplete="username"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full bg-[#080d16] border border-slate-800 focus:border-emerald-500/60 focus:outline-none rounded-lg p-2.5 text-xs text-white"
            />
          </div>

          <div>
            <label htmlFor="signin-password" className="text-[11px] text-slate-400 block mb-1">
              Password
            </label>
            <input
              id="signin-password"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              className="w-full bg-[#080d16] border border-slate-800 focus:border-emerald-500/60 focus:outline-none rounded-lg p-2.5 text-xs text-white"
            />
          </div>

          <button
            type="submit"
            disabled={submitting || !email || !password}
            className="w-full flex items-center justify-center gap-2 py-2.5 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-50 text-white rounded-lg text-xs font-semibold transition-colors"
          >
            {submitting ? (
              <Loader2 className="w-3.5 h-3.5 animate-spin" aria-hidden="true" />
            ) : (
              <Lock className="w-3.5 h-3.5" aria-hidden="true" />
            )}
            <span>{submitting ? "Signing in…" : "Sign in"}</span>
          </button>
        </form>
      </div>
    </main>
  );
}
