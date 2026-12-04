"use client";

import React, { useEffect, useState, useCallback } from "react";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card } from "@/components/Ui";
import { apiFetch, formatKg } from "@/lib/api";
import type { GroupSummary, ProcessingItem } from "@/lib/types";

export default function ProcessingHistoryPage() {
  const { hasPermission } = useAuth();
  const canEdit = hasPermission("processing.edit");

  const [groups, setGroups] = useState<GroupSummary[]>([]);
  const [items, setItems] = useState<ProcessingItem[]>([]);
  const [groupId, setGroupId] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [error, setError] = useState<string | null>(null);

  const [editing, setEditing] = useState<ProcessingItem | null>(null);
  const [editDate, setEditDate] = useState("");
  const [editCleanKg, setEditCleanKg] = useState("");
  const [editRejectedKg, setEditRejectedKg] = useState("");
  const [editRejectionReason, setEditRejectionReason] = useState("");
  const [editDisposalDate, setEditDisposalDate] = useState("");
  const [editDisposalNotes, setEditDisposalNotes] = useState("");

  const loadData = useCallback(async () => {
    const params = new URLSearchParams();
    if (groupId) params.set("groupId", groupId);
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);
    try {
      const data = await apiFetch<ProcessingItem[]>(
        `/processing?${params.toString()}`
      );
      setItems(data);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Failed to load processing history"
      );
    }
  }, [groupId, fromDate, toDate]);

  useEffect(() => {
    apiFetch<GroupSummary[]>("/groups").then(setGroups).catch(() => {});
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const startEditing = (item: ProcessingItem) => {
    setEditing(item);
    setEditDate(item.processingDate);
    setEditCleanKg(String(item.cleanKg));
    setEditRejectedKg(String(item.rejectedKg));
    setEditRejectionReason(item.rejectionReason ?? "");
    setEditDisposalDate(item.disposalDate ?? "");
    setEditDisposalNotes(item.disposalNotes ?? "");
  };

  const handleSaveEdit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editing) return;

    setError(null);
    try {
      await apiFetch(`/processing/${editing.processingId}`, {
        method: "PUT",
        body: JSON.stringify({
          processingDate: editDate,
          cleanKg: Number(editCleanKg),
          rejectedKg: Number(editRejectedKg),
          rejectionReason: editRejectionReason,
          disposalDate: editDisposalDate || null,
          disposalNotes: editDisposalNotes,
        }),
      });
      setEditing(null);
      await loadData();
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Failed to update processing batch"
      );
    }
  };

  return (
    <AppShell
      title="Processing History"
      subtitle="All recorded cleaning and sorting batches with efficiency and rejection rates"
      requiredPermission="processing.view"
    >
      <div className="space-y-5">
        {error && (
          <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
            {error}
          </div>
        )}

        <Card title="Filter Processing Batches">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <select
              value={groupId}
              onChange={(e) => setGroupId(e.target.value)}
              className="px-3 py-2 rounded-lg border border-[#cad6ca] bg-white text-sm"
            >
              <option value="">All Agricultural Groups</option>
              {groups.map((g) => (
                <option key={g.groupId} value={g.groupId}>
                  {g.groupCode} - {g.groupName}
                </option>
              ))}
            </select>
            <input
              type="date"
              value={fromDate}
              onChange={(e) => setFromDate(e.target.value)}
              className="px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
            />
            <input
              type="date"
              value={toDate}
              onChange={(e) => setToDate(e.target.value)}
              className="px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
            />
          </div>
        </Card>

        {editing && (
          <Card title={`Edit Processing Batch ${editing.processingRef}`}>
            <form
              onSubmit={handleSaveEdit}
              className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3 items-end"
            >
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Processing Date
                </label>
                <input
                  type="date"
                  required
                  value={editDate}
                  onChange={(e) => setEditDate(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Clean KG
                </label>
                <input
                  type="number"
                  min="0"
                  step="0.01"
                  required
                  value={editCleanKg}
                  onChange={(e) => setEditCleanKg(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm font-mono"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Rejected KG
                </label>
                <input
                  type="number"
                  min="0"
                  step="0.01"
                  required
                  value={editRejectedKg}
                  onChange={(e) => setEditRejectedKg(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm font-mono"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Rejection Reason
                </label>
                <input
                  required={Number(editRejectedKg) > 0}
                  disabled={Number(editRejectedKg) <= 0}
                  value={editRejectionReason}
                  onChange={(e) => setEditRejectionReason(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] disabled:bg-gray-100 text-sm"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Disposal Date
                </label>
                <input
                  type="date"
                  disabled={Number(editRejectedKg) <= 0}
                  value={editDisposalDate}
                  onChange={(e) => setEditDisposalDate(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] disabled:bg-gray-100 text-sm"
                />
              </div>
              <div className="lg:col-span-2">
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Disposal Notes
                </label>
                <input
                  disabled={Number(editRejectedKg) <= 0}
                  value={editDisposalNotes}
                  onChange={(e) => setEditDisposalNotes(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] disabled:bg-gray-100 text-sm"
                />
              </div>
              <div className="flex gap-2">
                <button
                  type="submit"
                  className="px-4 py-2 rounded-lg bg-[#1b4332] text-white text-sm font-semibold cursor-pointer"
                >
                  Save Correction
                </button>
                <button
                  type="button"
                  onClick={() => setEditing(null)}
                  className="px-3 py-2 rounded-lg border border-[#cad6ca] text-sm cursor-pointer"
                >
                  Cancel
                </button>
              </div>
            </form>
          </Card>
        )}

        <Card title={`Processing Batches (${items.length})`}>
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead>
                <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                  <th className="py-2 pr-3">Batch Ref</th>
                  <th className="py-2 px-3">Date</th>
                  <th className="py-2 px-3">Harvest Ref &amp; Group</th>
                  <th className="py-2 px-3 text-right">Clean KG</th>
                  <th className="py-2 px-3 text-right">Rejected KG</th>
                  <th className="py-2 px-3 text-right">Processed KG</th>
                  <th className="py-2 px-3 text-right">Efficiency</th>
                  <th className="py-2 pl-3">Registrar</th>
                  {canEdit && <th className="py-2 pl-3 text-right">Action</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-[#f0f4ef]">
                {items.map((p) => (
                  <tr key={p.processingId} className="hover:bg-[#f9fbf8]">
                    <td className="py-2.5 pr-3 font-mono text-xs font-semibold">
                      {p.processingRef}
                    </td>
                    <td className="py-2.5 px-3">{p.processingDate}</td>
                    <td className="py-2.5 px-3">
                      <div className="font-medium">{p.groupName}</div>
                      <div className="text-xs text-[#647a6c] font-mono">
                        {p.harvestTransactionRef}
                      </div>
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono text-emerald-700 font-semibold">
                      {formatKg(p.cleanKg)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono text-rose-700">
                      {formatKg(p.rejectedKg)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono">
                      {formatKg(p.processedKg)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-semibold">
                      {p.cleaningEfficiencyPercent.toFixed(1)}%
                    </td>
                    <td className="py-2.5 pl-3 text-xs text-[#52665a]">
                      {p.recordedByName}
                    </td>
                    {canEdit && (
                      <td className="py-2.5 pl-3 text-right">
                        <button
                          onClick={() => startEditing(p)}
                          className="text-xs font-semibold text-sky-700 hover:underline cursor-pointer"
                        >
                          Edit
                        </button>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      </div>
    </AppShell>
  );
}
