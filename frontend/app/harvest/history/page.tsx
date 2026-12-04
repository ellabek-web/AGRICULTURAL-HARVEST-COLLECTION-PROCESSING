"use client";

import React, { useEffect, useState, useCallback } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card, StatusBadge } from "@/components/Ui";
import { apiFetch, formatKg } from "@/lib/api";
import type { GroupSummary, HarvestItem } from "@/lib/types";

export default function HarvestHistoryPage() {
  const { hasPermission } = useAuth();
  const canCreate = hasPermission("harvest.create");
  const canEdit = hasPermission("harvest.edit");

  const [groups, setGroups] = useState<GroupSummary[]>([]);
  const [items, setItems] = useState<HarvestItem[]>([]);
  const [groupId, setGroupId] = useState("");
  const [status, setStatus] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [error, setError] = useState<string | null>(null);

  const [editing, setEditing] = useState<HarvestItem | null>(null);
  const [editKg, setEditKg] = useState("");
  const [editDate, setEditDate] = useState("");
  const [editNotes, setEditNotes] = useState("");

  const loadData = useCallback(async () => {
    const params = new URLSearchParams();
    if (groupId) params.set("groupId", groupId);
    if (status) params.set("status", status);
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);

    try {
      const data = await apiFetch<HarvestItem[]>(
        `/harvests?${params.toString()}`
      );
      setItems(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load harvests");
    }
  }, [groupId, status, fromDate, toDate]);

  useEffect(() => {
    apiFetch<GroupSummary[]>("/groups").then(setGroups).catch(() => {});
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const handleSaveEdit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editing) return;
    setError(null);
    try {
      await apiFetch(`/harvests/${editing.harvestId}`, {
        method: "PUT",
        body: JSON.stringify({
          groupId: editing.groupId,
          harvestDate: editDate,
          totalKg: Number(editKg),
          notes: editNotes,
        }),
      });
      setEditing(null);
      await loadData();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Update failed");
    }
  };

  return (
    <AppShell
      title="Harvest History"
      subtitle="Historical daily group harvest transactions and processing completion status"
      requiredPermission="harvest.view"
    >
      <div className="space-y-5">
        {error && (
          <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
            {error}
          </div>
        )}

        <Card
          title="Filter Harvest Records"
          action={
            canCreate && (
              <Link
                href="/harvest/register"
                className="px-3 py-1.5 rounded-lg bg-[#1b4332] text-white text-xs font-semibold"
              >
                + Register Harvest
              </Link>
            )
          }
        >
          <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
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
            <select
              value={status}
              onChange={(e) => setStatus(e.target.value)}
              className="px-3 py-2 rounded-lg border border-[#cad6ca] bg-white text-sm"
            >
              <option value="">All Statuses</option>
              <option value="Pending">Pending</option>
              <option value="PartiallyProcessed">Partially Processed</option>
              <option value="Completed">Completed</option>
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
          <Card title={`Edit Harvest ${editing.transactionRef}`}>
            <form onSubmit={handleSaveEdit} className="grid grid-cols-1 sm:grid-cols-4 gap-3 items-end">
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Harvest Date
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
                  Total KG (min {editing.processedKg.toFixed(2)})
                </label>
                <input
                  type="number"
                  step="0.01"
                  required
                  value={editKg}
                  onChange={(e) => setEditKg(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm font-mono"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Notes
                </label>
                <input
                  value={editNotes}
                  onChange={(e) => setEditNotes(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
              <div className="flex gap-2">
                <button
                  type="submit"
                  className="px-4 py-2 rounded-lg bg-[#1b4332] text-white text-sm font-semibold cursor-pointer"
                >
                  Save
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

        <Card title={`Harvest Records (${items.length})`}>
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead>
                <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                  <th className="py-2 pr-3">Ref</th>
                  <th className="py-2 px-3">Date</th>
                  <th className="py-2 px-3">Group</th>
                  <th className="py-2 px-3 text-right">Harvested</th>
                  <th className="py-2 px-3 text-right">Processed</th>
                  <th className="py-2 px-3 text-right">Remaining</th>
                  <th className="py-2 px-3">Status</th>
                  <th className="py-2 px-3">Registrar</th>
                  {canEdit && <th className="py-2 pl-3 text-right">Action</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-[#f0f4ef]">
                {items.map((h) => (
                  <tr key={h.harvestId} className="hover:bg-[#f9fbf8]">
                    <td className="py-2.5 pr-3 font-mono text-xs font-semibold">
                      {h.transactionRef}
                    </td>
                    <td className="py-2.5 px-3">{h.harvestDate}</td>
                    <td className="py-2.5 px-3 font-medium">
                      {h.groupCode} &middot; {h.groupName}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono font-semibold">
                      {formatKg(h.totalKg)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono">
                      {h.processedKg.toFixed(2)} KG
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono text-amber-700">
                      {h.remainingKg.toFixed(2)} KG
                    </td>
                    <td className="py-2.5 px-3">
                      <StatusBadge status={h.status} />
                    </td>
                    <td className="py-2.5 px-3 text-xs text-[#52665a]">
                      {h.recordedByName}
                    </td>
                    {canEdit && (
                      <td className="py-2.5 pl-3 text-right">
                        <button
                          onClick={() => {
                            setEditing(h);
                            setEditKg(String(h.totalKg));
                            setEditDate(h.harvestDate);
                            setEditNotes(h.notes);
                          }}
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
