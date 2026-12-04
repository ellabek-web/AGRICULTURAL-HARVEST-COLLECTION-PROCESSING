"use client";

import React, { useEffect, useState, useCallback } from "react";
import { AppShell } from "@/components/AppShell";
import { Card, StatCard, StatusBadge } from "@/components/Ui";
import { apiFetch, formatKg } from "@/lib/api";
import type { GroupSummary, ProcessingItem } from "@/lib/types";

export default function RejectionsPage() {
  const [groups, setGroups] = useState<GroupSummary[]>([]);
  const [items, setItems] = useState<ProcessingItem[]>([]);
  const [groupId, setGroupId] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [error, setError] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    const params = new URLSearchParams();
    if (groupId) params.set("groupId", groupId);
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);
    try {
      const data = await apiFetch<ProcessingItem[]>(
        `/processing/rejections?${params.toString()}`
      );
      setItems(data);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Failed to load rejection history"
      );
    }
  }, [groupId, fromDate, toDate]);

  useEffect(() => {
    apiFetch<GroupSummary[]>("/groups").then(setGroups).catch(() => {});
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const totalRejected = items.reduce((sum, i) => sum + i.rejectedKg, 0);

  return (
    <AppShell
      title="Rejection &amp; Disposal History"
      subtitle="Dirty and rejected herbs permanently discarded and excluded from usable production totals (BR-07 &amp; BR-08)"
      requiredPermission="rejections.view"
    >
      <div className="space-y-5">
        {error && (
          <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
            {error}
          </div>
        )}

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          <StatCard
            label="Total Discarded Quantity"
            value={formatKg(totalRejected)}
            hint="Permanently excluded from usable inventory"
            tone="red"
          />
          <StatCard
            label="Rejection Events"
            value={String(items.length)}
            hint="Batches with rejected herbs > 0 KG"
          />
          <StatCard
            label="Disposal Policy"
            value="Permanent Discard"
            hint="No reprocessing or inventory re-entry"
          />
        </div>

        <Card title="Filter Rejections">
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

        <Card title="Discarded Herb Ledger">
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead>
                <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                  <th className="py-2 pr-3">Processing Ref</th>
                  <th className="py-2 px-3">Disposal Date</th>
                  <th className="py-2 px-3">Group</th>
                  <th className="py-2 px-3 text-right">Rejected KG</th>
                  <th className="py-2 px-3 text-right">Rejection Rate</th>
                  <th className="py-2 px-3">Reason &amp; Disposal Notes</th>
                  <th className="py-2 pl-3">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#f0f4ef]">
                {items.map((r) => (
                  <tr key={r.processingId} className="hover:bg-[#f9fbf8]">
                    <td className="py-2.5 pr-3 font-mono text-xs font-semibold">
                      {r.processingRef}
                      <div className="text-[11px] text-[#647a6c]">
                        {r.harvestTransactionRef}
                      </div>
                    </td>
                    <td className="py-2.5 px-3">
                      {r.disposalDate ?? r.processingDate}
                    </td>
                    <td className="py-2.5 px-3 font-medium">{r.groupName}</td>
                    <td className="py-2.5 px-3 text-right font-mono font-bold text-rose-700">
                      {formatKg(r.rejectedKg)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono">
                      {r.rejectionRatePercent.toFixed(1)}%
                    </td>
                    <td className="py-2.5 px-3">
                      <div className="font-medium text-[#143326]">
                        {r.rejectionReason}
                      </div>
                      {r.disposalNotes && (
                        <div className="text-xs text-[#647a6c]">
                          {r.disposalNotes}
                        </div>
                      )}
                    </td>
                    <td className="py-2.5 pl-3">
                      <StatusBadge status="Discarded" />
                    </td>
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
