"use client";

import React, { Suspense, useEffect, useState, useCallback } from "react";
import { useSearchParams } from "next/navigation";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { Card } from "@/components/Ui";
import { apiFetch, formatKg, todayIsoDate } from "@/lib/api";
import type { HarvestItem, ProcessingItem } from "@/lib/types";

function RegisterProcessingForm() {
  const searchParams = useSearchParams();
  const initialHarvestId = searchParams.get("harvestId") ?? "";

  const [pending, setPending] = useState<HarvestItem[]>([]);
  const [harvestId, setHarvestId] = useState(initialHarvestId);
  const [processingDate, setProcessingDate] = useState(todayIsoDate());
  const [cleanKg, setCleanKg] = useState("");
  const [rejectedKg, setRejectedKg] = useState("0");
  const [rejectionReason, setRejectionReason] = useState("");
  const [disposalDate, setDisposalDate] = useState(todayIsoDate());
  const [disposalNotes, setDisposalNotes] = useState("");

  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [created, setCreated] = useState<ProcessingItem | null>(null);

  const loadPending = useCallback(async () => {
    const list = await apiFetch<HarvestItem[]>("/harvests/pending");
    setPending(list);
    if (list.length > 0 && !list.some((h) => String(h.harvestId) === harvestId)) {
      setHarvestId(String(list[0].harvestId));
    }
  }, [harvestId]);

  useEffect(() => {
    void loadPending().catch((err) =>
      setError(
        err instanceof Error ? err.message : "Failed to load pending harvests"
      )
    );
  }, [loadPending]);

  const selected = pending.find((h) => String(h.harvestId) === harvestId);
  const cleanNum = Number(cleanKg) || 0;
  const rejectedNum = Number(rejectedKg) || 0;
  const batchTotal = cleanNum + rejectedNum;
  const effPct = batchTotal > 0 ? (cleanNum / batchTotal) * 100 : 0;
  const rejPct = batchTotal > 0 ? (rejectedNum / batchTotal) * 100 : 0;
  const exceedsRemaining = selected ? batchTotal > selected.remainingKg : false;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setCreated(null);

    if (!selected) {
      setError("Please select a pending harvest record (BR-04).");
      return;
    }
    if (cleanNum < 0 || rejectedNum < 0 || batchTotal <= 0) {
      setError("Clean + Rejected KG must be greater than 0 KG (BR-05).");
      return;
    }
    if (exceedsRemaining) {
      setError(
        `Batch total (${batchTotal.toFixed(2)} KG) exceeds remaining unprocessed quantity (${selected.remainingKg.toFixed(2)} KG) (BR-06).`
      );
      return;
    }
    if (rejectedNum > 0 && !rejectionReason.trim()) {
      setError("Rejection reason is required when Rejected KG > 0.");
      return;
    }

    setSubmitting(true);
    try {
      const result = await apiFetch<ProcessingItem>("/processing", {
        method: "POST",
        body: JSON.stringify({
          harvestId: Number(harvestId),
          processingDate,
          cleanKg: cleanNum,
          rejectedKg: rejectedNum,
          rejectionReason: rejectedNum > 0 ? rejectionReason : null,
          disposalDate: rejectedNum > 0 ? disposalDate : null,
          disposalNotes: rejectedNum > 0 ? disposalNotes : null,
        }),
      });
      setCreated(result);
      setCleanKg("");
      setRejectedKg("0");
      setRejectionReason("");
      setDisposalNotes("");
      await loadPending();
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Failed to record processing batch"
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="max-w-3xl space-y-6">
      {created && (
        <div className="p-4 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-900">
          <div className="font-bold text-sm">
            Processing Batch Saved: {created.processingRef}
          </div>
          <div className="text-xs mt-1">
            {created.groupName} ({created.harvestTransactionRef}) &middot; Clean:{" "}
            {formatKg(created.cleanKg)} ({created.cleaningEfficiencyPercent}%) &middot;
            Rejected/Discarded: {formatKg(created.rejectedKg)} (
            {created.rejectionRatePercent}%)
          </div>
          <div className="mt-2 flex gap-4 text-xs font-semibold">
            <Link href="/processing/history" className="underline">
              View Processing History
            </Link>
            <Link href="/rejections" className="underline">
              View Rejection History
            </Link>
          </div>
        </div>
      )}

      {error && (
        <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
          {error}
        </div>
      )}

      <Card title="Record Cleaning, Sorting &amp; Rejection Batch">
        {pending.length === 0 ? (
          <div className="text-sm text-[#52665a]">
            No pending harvest records are currently available to process.{" "}
            <Link href="/harvest/register" className="text-[#2d6a4f] font-semibold underline">
              Register a harvest first
            </Link>
            .
          </div>
        ) : (
          <form onSubmit={handleSubmit} className="space-y-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Select Harvest Record (BR-04)
                </label>
                <select
                  required
                  value={harvestId}
                  onChange={(e) => setHarvestId(e.target.value)}
                  className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] bg-white text-sm"
                >
                  {pending.map((h) => (
                    <option key={h.harvestId} value={h.harvestId}>
                      {h.transactionRef} · {h.groupName} (Rem:{" "}
                      {h.remainingKg.toFixed(2)} KG)
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Processing Date (BR-10)
                </label>
                <input
                  type="date"
                  required
                  value={processingDate}
                  onChange={(e) => setProcessingDate(e.target.value)}
                  className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
            </div>

            {selected && (
              <div className="p-3.5 rounded-lg bg-[#f4f8f4] border border-[#d6e4d6] grid grid-cols-2 sm:grid-cols-4 gap-3 text-xs">
                <div>
                  <div className="text-[#5a6f62] uppercase font-semibold">Group</div>
                  <div className="font-bold text-[#143326]">{selected.groupName}</div>
                </div>
                <div>
                  <div className="text-[#5a6f62] uppercase font-semibold">Total Harvested</div>
                  <div className="font-mono font-bold">{formatKg(selected.totalKg)}</div>
                </div>
                <div>
                  <div className="text-[#5a6f62] uppercase font-semibold">Already Processed</div>
                  <div className="font-mono font-bold">{formatKg(selected.processedKg)}</div>
                </div>
                <div>
                  <div className="text-[#5a6f62] uppercase font-semibold">Remaining Available</div>
                  <div className="font-mono font-bold text-amber-700">
                    {formatKg(selected.remainingKg)}
                  </div>
                </div>
              </div>
            )}

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Clean Herbs Quantity (KG)
                </label>
                <input
                  type="number"
                  step="0.01"
                  min="0"
                  required
                  value={cleanKg}
                  onChange={(e) => setCleanKg(e.target.value)}
                  placeholder="e.g. 30.00"
                  className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] text-sm font-mono"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Dirty / Rejected Quantity (KG)
                </label>
                <input
                  type="number"
                  step="0.01"
                  min="0"
                  required
                  value={rejectedKg}
                  onChange={(e) => setRejectedKg(e.target.value)}
                  placeholder="e.g. 20.00"
                  className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] text-sm font-mono"
                />
              </div>
            </div>

            {/* Live Reconciliation Preview */}
            <div
              className={`p-3.5 rounded-lg border text-xs grid grid-cols-2 sm:grid-cols-4 gap-3 ${
                exceedsRemaining
                  ? "bg-rose-50 border-rose-300 text-rose-900"
                  : "bg-[#f8faf8] border-[#dde5dc]"
              }`}
            >
              <div>
                <div className="uppercase font-semibold">Batch Processed</div>
                <div className="font-mono font-bold text-sm">
                  {batchTotal.toFixed(2)} KG
                </div>
              </div>
              <div>
                <div className="uppercase font-semibold">Cleaning Efficiency</div>
                <div className="font-mono font-bold text-sm text-emerald-700">
                  {effPct.toFixed(2)}%
                </div>
              </div>
              <div>
                <div className="uppercase font-semibold">Rejection Rate</div>
                <div className="font-mono font-bold text-sm text-rose-700">
                  {rejPct.toFixed(2)}%
                </div>
              </div>
              <div>
                <div className="uppercase font-semibold">Remaining After Batch</div>
                <div className="font-mono font-bold text-sm">
                  {selected
                    ? `${(selected.remainingKg - batchTotal).toFixed(2)} KG`
                    : "-"}
                </div>
              </div>
            </div>

            {rejectedNum > 0 && (
              <div className="p-4 rounded-lg bg-rose-50/70 border border-rose-200 space-y-3">
                <div className="text-xs font-bold uppercase tracking-wider text-rose-800">
                  Rejection &amp; Permanent Disposal Details (BR-07 &amp; BR-08)
                </div>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                  <div>
                    <label className="block text-xs font-semibold text-rose-900 mb-1">
                      Rejection Reason (Required)
                    </label>
                    <input
                      required
                      value={rejectionReason}
                      onChange={(e) => setRejectionReason(e.target.value)}
                      placeholder="e.g. Soil contamination, woody stems, moisture damage"
                      className="w-full px-3 py-2 rounded-lg border border-rose-200 bg-white text-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-semibold text-rose-900 mb-1">
                      Disposal Date
                    </label>
                    <input
                      type="date"
                      value={disposalDate}
                      onChange={(e) => setDisposalDate(e.target.value)}
                      className="w-full px-3 py-2 rounded-lg border border-rose-200 bg-white text-sm"
                    />
                  </div>
                </div>
                <div>
                  <label className="block text-xs font-semibold text-rose-900 mb-1">
                    Disposal Notes (Optional)
                  </label>
                  <input
                    value={disposalNotes}
                    onChange={(e) => setDisposalNotes(e.target.value)}
                    placeholder="Permanently discarded / composted (excluded from usable inventory)"
                    className="w-full px-3 py-2 rounded-lg border border-rose-200 bg-white text-sm"
                  />
                </div>
              </div>
            )}

            <button
              type="submit"
              disabled={submitting || exceedsRemaining}
              className="px-6 py-2.5 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] disabled:opacity-50 text-white text-sm font-semibold cursor-pointer"
            >
              {submitting ? "Saving Batch..." : "Submit Processing Batch"}
            </button>
          </form>
        )}
      </Card>
    </div>
  );
}

export default function ProcessingRegisterPage() {
  return (
    <AppShell
      title="Cleaning &amp; Sorting Registration"
      subtitle="Enter accepted clean KG and permanently discarded rejected KG for a harvest record"
      requiredPermission="processing.create"
    >
      <Suspense fallback={<div className="text-sm text-[#52665a]">Loading form...</div>}>
        <RegisterProcessingForm />
      </Suspense>
    </AppShell>
  );
}
