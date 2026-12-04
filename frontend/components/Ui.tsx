import React from "react";

export function StatCard({
  label,
  value,
  hint,
  tone = "default",
}: {
  label: string;
  value: string;
  hint?: string;
  tone?: "default" | "green" | "amber" | "red";
}) {
  const accent =
    tone === "green"
      ? "border-l-4 border-l-[#2d6a4f]"
      : tone === "amber"
      ? "border-l-4 border-l-amber-500"
      : tone === "red"
      ? "border-l-4 border-l-rose-600"
      : "border-l-4 border-l-[#52796f]";

  return (
    <div
      className={`bg-white border border-[#dde5dc] ${accent} rounded-xl p-4 shadow-xs`}
    >
      <div className="text-xs font-semibold uppercase tracking-wider text-[#5a6f62]">
        {label}
      </div>
      <div className="text-2xl font-bold text-[#143326] mt-1">{value}</div>
      {hint && <div className="text-xs text-[#647a6c] mt-1">{hint}</div>}
    </div>
  );
}

export function StatusBadge({ status }: { status: string }) {
  const styles: Record<string, string> = {
    Pending: "bg-amber-100 text-amber-800 border-amber-200",
    PartiallyProcessed: "bg-sky-100 text-sky-800 border-sky-200",
    Completed: "bg-emerald-100 text-emerald-800 border-emerald-200",
    Active: "bg-emerald-100 text-emerald-800 border-emerald-200",
    Inactive: "bg-gray-100 text-gray-700 border-gray-200",
    Discarded: "bg-rose-100 text-rose-800 border-rose-200",
  };

  const label =
    status === "PartiallyProcessed" ? "Partially Processed" : status;

  return (
    <span
      className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-semibold border ${
        styles[status] ?? "bg-gray-100 text-gray-700 border-gray-200"
      }`}
    >
      {label}
    </span>
  );
}

export function Card({
  title,
  action,
  children,
}: {
  title?: string;
  action?: React.ReactNode;
  children: React.ReactNode;
}) {
  return (
    <section className="bg-white border border-[#dde5dc] rounded-xl shadow-xs overflow-hidden">
      {(title || action) && (
        <div className="px-5 py-3.5 border-b border-[#e8eee7] flex items-center justify-between gap-3">
          {title && (
            <h2 className="text-sm font-bold uppercase tracking-wider text-[#1b4332]">
              {title}
            </h2>
          )}
          {action}
        </div>
      )}
      <div className="p-5">{children}</div>
    </section>
  );
}
