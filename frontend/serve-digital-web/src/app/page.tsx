"use client";

import { useEffect, useState } from "react";

interface HealthData {
  status: string;
  timestamp: string;
  application: {
    name: string;
    environment: string;
  };
  database: {
    connected: boolean;
    error: string | null;
  };
}

export default function Home() {
  const [health, setHealth] = useState<HealthData | null>(null);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  const fetchHealth = async () => {
    setLoading(true);
    setError(null);
    try {
      const response = await fetch("/api/v1/health");
      if (!response.ok) {
        throw new Error(`HTTP error ${response.status}`);
      }
      const data: HealthData = await response.json();
      setHealth(data);
    } catch (err: unknown) {
      if (err instanceof Error) {
        setError(err.message);
      } else {
        setError("Failed to reach API endpoint");
      }
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchHealth();
  }, []);

  return (
    <div className="min-h-screen bg-slate-900 text-slate-100 font-sans p-6 md:p-12">
      <header className="max-w-4xl mx-auto border-b border-slate-800 pb-6 mb-8 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
        <div>
          <span className="text-xs uppercase tracking-widest text-emerald-400 font-semibold">
            SERVE, I.P. — Timor-Leste
          </span>
          <h1 className="text-2xl md:text-3xl font-bold tracking-tight text-white mt-1">
            SERVE Digital
          </h1>
          <p className="text-sm text-slate-400 mt-1">
            Business Registration and Verification Platform
          </p>
        </div>
        <div className="flex items-center gap-2">
          <span className="px-3 py-1 bg-slate-800 border border-slate-700 text-slate-300 text-xs rounded-full font-mono">
            Milestone M1 Baseline
          </span>
        </div>
      </header>

      <main className="max-w-4xl mx-auto space-y-6">
        {/* Status Banner */}
        <section className="bg-slate-800/60 border border-slate-700/60 rounded-xl p-6 backdrop-blur">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 mb-4">
            <div>
              <h2 className="text-lg font-semibold text-white">System Health Status</h2>
              <p className="text-xs text-slate-400">
                Live verification of API and persistent PostgreSQL connectivity
              </p>
            </div>
            <button
              onClick={fetchHealth}
              disabled={loading}
              className="px-4 py-2 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-50 text-white text-xs font-semibold rounded-lg transition-colors flex items-center justify-center gap-2 w-fit"
            >
              {loading ? (
                <>
                  <span className="animate-spin inline-block w-3 h-3 border-2 border-white border-t-transparent rounded-full" />
                  Checking...
                </>
              ) : (
                "Re-check Status"
              )}
            </button>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mt-4">
            {/* API Status */}
            <div className="bg-slate-900/80 border border-slate-800 p-4 rounded-lg">
              <span className="text-xs text-slate-400 uppercase tracking-wider block mb-1">
                ASP.NET Core API
              </span>
              <div className="flex items-center gap-2 mt-2">
                <span
                  className={`inline-block w-2.5 h-2.5 rounded-full ${
                    health?.status === "healthy"
                      ? "bg-emerald-500 animate-pulse"
                      : "bg-rose-500"
                  }`}
                />
                <span className="text-sm font-semibold text-white">
                  {loading
                    ? "Checking..."
                    : health?.status === "healthy"
                    ? "Healthy (HTTP 200)"
                    : "Unavailable"}
                </span>
              </div>
              <span className="text-xs text-slate-400 block mt-2">
                .NET 10 LTS · Web API
              </span>
            </div>

            {/* Database Status */}
            <div className="bg-slate-900/80 border border-slate-800 p-4 rounded-lg">
              <span className="text-xs text-slate-400 uppercase tracking-wider block mb-1">
                PostgreSQL Database
              </span>
              <div className="flex items-center gap-2 mt-2">
                <span
                  className={`inline-block w-2.5 h-2.5 rounded-full ${
                    health?.database?.connected
                      ? "bg-emerald-500"
                      : "bg-rose-500"
                  }`}
                />
                <span className="text-sm font-semibold text-white">
                  {loading
                    ? "Checking..."
                    : health?.database?.connected
                    ? "Connected"
                    : "Disconnected"}
                </span>
              </div>
              <span className="text-xs text-slate-400 block mt-2">
                PostgreSQL 17 · EF Core 10
              </span>
            </div>

            {/* Environment */}
            <div className="bg-slate-900/80 border border-slate-800 p-4 rounded-lg">
              <span className="text-xs text-slate-400 uppercase tracking-wider block mb-1">
                Environment
              </span>
              <div className="flex items-center gap-2 mt-2">
                <span className="text-sm font-semibold text-white">
                  {health?.application?.environment || "Development"}
                </span>
              </div>
              <span className="text-xs text-slate-400 block mt-2">
                Next.js 16 · Docker Compose
              </span>
            </div>
          </div>

          {error && (
            <div className="mt-4 p-3 bg-rose-950/60 border border-rose-800 rounded-lg text-rose-200 text-xs">
              <strong>Error connecting to API:</strong> {error}. Ensure the ASP.NET Core API is running on port 5000.
            </div>
          )}

          {health && (
            <div className="mt-4 p-3 bg-slate-900/40 rounded-lg text-xs font-mono text-slate-400 flex flex-col sm:flex-row justify-between gap-2 border border-slate-800/40">
              <span>Endpoint: /api/v1/health</span>
              <span>Last checked: {new Date(health.timestamp).toLocaleTimeString()}</span>
            </div>
          )}
        </section>

        {/* Foundation Architecture Summary */}
        <section className="bg-slate-800/40 border border-slate-800/60 rounded-xl p-6">
          <h2 className="text-sm font-semibold uppercase tracking-wider text-slate-300 mb-3">
            Milestone M1 Acceptance Foundations
          </h2>
          <ul className="grid grid-cols-1 md:grid-cols-2 gap-3 text-xs text-slate-400">
            <li className="flex items-center gap-2">
              <span className="text-emerald-400 font-bold">✓</span> Modular Monolith (.NET 10 LTS Solution)
            </li>
            <li className="flex items-center gap-2">
              <span className="text-emerald-400 font-bold">✓</span> PostgreSQL 17 Container with Persistent Volume
            </li>
            <li className="flex items-center gap-2">
              <span className="text-emerald-400 font-bold">✓</span> EF Core Initial Migration Applied
            </li>
            <li className="flex items-center gap-2">
              <span className="text-emerald-400 font-bold">✓</span> Serilog Structured Logging & Request Logging
            </li>
            <li className="flex items-center gap-2">
              <span className="text-emerald-400 font-bold">✓</span> Health Endpoints (/health, /health/ready, /api/v1/health)
            </li>
            <li className="flex items-center gap-2">
              <span className="text-emerald-400 font-bold">✓</span> Automated Test Suite (Unit & Integration Tests)
            </li>
          </ul>
        </section>
      </main>
    </div>
  );
}
