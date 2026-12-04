"use client";

import React, { Suspense, useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { Card } from "@/components/Ui";
import { ApiError, apiFetch, formatKg, todayIsoDate } from "@/lib/api";
import type {
  DuplicateCheckResult,
  GroupSummary,
  HarvestItem,
} from "@/lib/types";

export default function HarvestRegisterPage() {
  return (
    <Suspense
      fallback={
        <main className="min-h-screen bg-[#f7faf6] p-6">
          <div className="text-sm text-[#52665a]">
            Loading harvest registration form...
          </div>
        </main>
      }
    >
      <HarvestRegisterContent />
    </Suspense>
  );
}

function HarvestRegisterContent() {
  const [groups, setGroups] = useState<GroupSummary[]>([]);
  const [groupId, setGroupId] = useState<string>("");
  const [harvestDate, setHarvestDate] = useState<string>(todayIsoDate());
  const [totalKg, setTotalKg] = useState<string>("");
  const [notes, setNotes] = useState<string>("");

  const [dupInfo, setDupInfo] = useState<DuplicateCheckResult | null>(null);
  const [duplicateConfirmed, setDuplicateConfirmed] = useState(false);

  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [created, setCreated] = useState<HarvestItem | null>(null);

  useEffect(() => {
    apiFetch<GroupSummary[]>("/groups?activeOnly=true")
      .then((list) => {
        setGroups(list);
        if (list.length > 0) {
          setGroupId(String(list[0].groupId));
        }
      })
      .catch((err) =>
        setError(err instanceof Error ? err.message : "Failed to load groups")
      );
  }, []);

  useEffect(() => {
    if (!groupId || !harvestDate) {
      setDupInfo(null);
      return;
    }
    setDuplicateConfirmed(false);
    apiFetch<DuplicateCheckResult>(
      `/harvests/check-duplicate?groupId=${groupId}&harvestDate=${harvestDate}`
    )
      .then(setDupInfo)
      .catch(() => setDupInfo(null));
  }, [groupId, harvestDate]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setCreated(null);

    const parsedKg = Number(totalKg);
    if (!Number.isFinite(parsedKg) || parsedKg <= 0) {
      setError("Harvest quantity must be greater than 0 KG (BR-02).");
      return;
    }

    if (dupInfo?.hasDuplicate && !duplicateConfirmed) {
      setError(
        "Please confirm the duplicate-entry warning below before submitting an additional harvest for this group and date."
      );
      return;
    }

    setSubmitting(true);
    try {
      const result = await apiFetch<HarvestItem>("/harvests", {
        method: "POST",
        body: JSON.stringify({
          groupId: Number(groupId),
          harvestDate,
          totalKg: parsedKg,
          notes,
          duplicateConfirmed,
        }),
      });
      setCreated(result);
      setTotalKg("");
      setNotes("");
      setDuplicateConfirmed(false);
      // Refresh duplicate check after creation
      const refreshed = await apiFetch<DuplicateCheckResult>(
        `/harvests/check-duplicate?groupId=${groupId}&harvestDate=${harvestDate}`
      );
      setDupInfo(refreshed);
    } catch (err) {
      if (err instanceof ApiError && err.code === "DUPLICATE_HARVEST_WARNING") {
        setError(err.message);
      } else {
        setError(
          err instanceof Error ? err.message : "Failed to register harvest"
        );
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <AppShell
      title="Harvest Registration"
      subtitle="Record daily group-level harvested herb quantity in Kilograms (KG)"
      requiredPermission="harvest.create"
    >
      <div className="max-w-2xl space-y-6">
        {created && (
          <div className="p-4 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-900">
            <div className="font-bold text-sm">
              Harvest Recorded Successfully: {created.transactionRef}
            </div>
            <div className="text-xs mt-1">
              {created.groupName} &middot; {created.harvestDate} &middot;{" "}
              <span className="font-semibold">{formatKg(created.totalKg)}</span>{" "}
              (Status: {created.status})
            </div>
            <div className="mt-2 flex gap-4 text-xs font-semibold">
              <Link href="/harvest/history" className="underline">
                View Harvest History
              </Link>
              <Link href="/processing/pending" className="underline">
                Go to Pending Processing
              </Link>
            </div>
          </div>
        )}

        {error && (
          <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
            {error}
          </div>
        )}

        <Card title="New Daily Harvest Entry">
          <form onSubmit={handleSubmit} className="space-y-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Agricultural Group (BR-01)
                </label>
                <select
                  required
                  value={groupId}
                  onChange={(e) => setGroupId(e.target.value)}
                  className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] bg-white text-sm"
                >
                  {groups.map((g) => (
                    <option key={g.groupId} value={g.groupId}>
                      {g.groupCode} - {g.groupName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Harvest Date (BR-10)
                </label>
                <input
                  type="date"
                  required
                  value={harvestDate}
                  onChange={(e) => setHarvestDate(e.target.value)}
                  className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
            </div>

            {dupInfo?.hasDuplicate && (
              <div className="p-3.5 rounded-lg bg-amber-50 border border-amber-300 text-amber-900 text-sm space-y-2">
                <div className="font-semibold">
                  Duplicate Entry Warning ({dupInfo.existingCount} existing record
                  {dupInfo.existingCount > 1 ? "s" : ""} on {harvestDate})
                </div>
                <div className="text-xs">
                  Existing references: {dupInfo.existingRefs.join(", ")}
                </div>
                <label className="flex items-center gap-2 text-xs font-semibold cursor-pointer">
                  <input
                    type="checkbox"
                    checked={duplicateConfirmed}
                    onChange={(e) => setDuplicateConfirmed(e.target.checked)}
                  />
                  <span>
                    Confirm this is an additional harvest batch for the same group and date
                  </span>
                </label>
              </div>
            )}

            <div>
              <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                Total Harvested Quantity in KG (BR-02)
              </label>
              <input
                type="number"
                step="0.01"
                min="0.01"
                required
                value={totalKg}
                onChange={(e) => setTotalKg(e.target.value)}
                placeholder="e.g. 50.00"
                className="w-full px-3 py-2.5 rounded-lg border border-[#cad6ca] text-sm font-mono"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                Notes (Optional)
              </label>
              <textarea
                rows={3}
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                placeholder="Herb variety, field section, or collection remarks"
                className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
              />
            </div>

            <button
              type="submit"
              disabled={submitting}
              className="w-full sm:w-auto px-6 py-2.5 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] disabled:opacity-60 text-white text-sm font-semibold cursor-pointer"
            >
              {submitting ? "Registering..." : "Register Harvest Transaction"}
            </button>
          </form>
        </Card>
      </div>
    </AppShell>
  );
}
