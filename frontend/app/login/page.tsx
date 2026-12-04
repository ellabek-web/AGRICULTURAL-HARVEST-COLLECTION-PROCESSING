"use client";

import React, { useState, useEffect } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/components/AuthContext";

const DEMO_ACCOUNTS = [
  { username: "admin", role: "System Administrator" },
  { username: "harvester", role: "Harvest Registrar" },
  { username: "processor", role: "Processing Registrar" },
  { username: "supervisor", role: "Supervisor" },
  { username: "manager", role: "Management" },
];

export default function LoginPage() {
  const { user, login } = useAuth();
  const router = useRouter();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    if (user) {
      router.replace("/");
    }
  }, [user, router]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSubmitting(true);
    try {
      await login(username, password);
      router.replace("/");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Sign in failed.");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen flex items-center justify-center bg-gradient-to-br from-[#143326] via-[#1b4332] to-[#2d6a4f] p-4">
      <div className="w-full max-w-md bg-white rounded-2xl shadow-xl border border-[#dde5dc] overflow-hidden">
        <div className="bg-[#f0f5f1] px-6 py-5 border-b border-[#dde5dc]">
          <div className="text-xs font-bold uppercase tracking-widest text-[#2d6a4f]">
            Agricultural Operations Portal
          </div>
          <h1 className="text-xl font-bold text-[#143326] mt-1">
            Harvest Collection &amp; Processing
          </h1>
          <p className="text-xs text-[#52665a] mt-1">
            Sign in with your assigned operational account.
          </p>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          {error && (
            <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
              {error}
            </div>
          )}

          <div>
            <label className="block text-xs font-semibold uppercase tracking-wider text-[#42574a] mb-1">
              Username
            </label>
            <input
              type="text"
              required
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              placeholder="e.g. admin, harvester, processor"
              className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] focus:outline-none focus:ring-2 focus:ring-[#2d6a4f] text-sm"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold uppercase tracking-wider text-[#42574a] mb-1">
              Password
            </label>
            <input
              type="password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Enter password"
              className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] focus:outline-none focus:ring-2 focus:ring-[#2d6a4f] text-sm"
            />
          </div>

          <button
            type="submit"
            disabled={submitting}
            className="w-full py-2.5 px-4 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] disabled:opacity-60 text-white font-semibold text-sm transition cursor-pointer"
          >
            {submitting ? "Signing in..." : "Sign In"}
          </button>

          <div className="pt-4 border-t border-[#e8eee7]">
            <div className="text-xs font-semibold text-[#52665a] mb-2">
              Quick Demo Credentials (Password: <code className="font-mono">Harvest@2026</code>)
            </div>
            <div className="grid grid-cols-1 gap-1.5">
              {DEMO_ACCOUNTS.map((acc) => (
                <button
                  key={acc.username}
                  type="button"
                  onClick={() => {
                    setUsername(acc.username);
                    setPassword("Harvest@2026");
                  }}
                  className="text-left px-3 py-1.5 rounded-md border border-[#dde5dc] hover:bg-[#f0f5f1] text-xs flex items-center justify-between cursor-pointer"
                >
                  <span className="font-semibold text-[#143326]">
                    {acc.username}
                  </span>
                  <span className="text-[#52665a]">{acc.role}</span>
                </button>
              ))}
            </div>
          </div>
        </form>
      </div>
    </div>
  );
}
