"use client";

import React, { useEffect, useState, useCallback } from "react";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card } from "@/components/Ui";
import { apiFetch, downloadCsvReport, formatKg } from "@/lib/api";
import type { GroupProductionRow } from "@/lib/types";

export default function GroupComparisonPage() {
  const { hasPermission } = useAuth();
  const canExport = hasPermission("reports.export");

  const [rows, setRows] = useState<GroupProductionRow[]>([]);
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [error, setError] = useState<string | null>(null);

  const loadComparison = useCallback(async () => {
    const params = new URLSearchParams();
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);
    try {
      const data = await apiFetch<GroupProductionRow[]>(
        `/reports/comparison?${params.toString()}`
      );
      setRows(data);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "Failed to load group comparison"
      );
    }
  }, [fromDate, toDate]);

  useEffect(() => {
    void loadComparison();
  }, [loadComparison]);

  const maxHarvested = Math.max(1, ...rows.map((r) => r.totalHarvestedKg));

  return (
    <AppShell
      title="Group Performance Comparison"
      subtitle="Side-by-side group productivity, clean yield, rejection rates, and efficiency rankings"
      requiredPermission="reports.view"
    >
      <div className="space-y-6">
        {error && (
          <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
            {error}
          </div>
        )}

        <Card
          title="Filter Comparison Period"
          action={
            canExport && (
              <button
                onClick={() => {
                  const params = new URLSearchParams({ type: "comparison" });
                  if (fromDate) params.set("fromDate", fromDate);
                  if (toDate) params.set("toDate", toDate);
                  void downloadCsvReport(
                    `/reports/export?${params.toString()}`,
                    "group-performance-comparison.csv"
                  );
                }}
                className="px-3 py-1.5 rounded-lg bg-[#2d6a4f] text-white text-xs font-semibold cursor-pointer"
              >
                Export CSV
              </button>
            )
          }
        >
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 max-w-md">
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

        {/* Visual Bar Comparison */}
        <Card title="Clean vs. Rejected Output by Group (KG)">
          <div className="space-y-4">
            {rows.map((r, idx) => {
              const cleanPct = (r.totalCleanKg / maxHarvested) * 100;
              const rejPct = (r.totalRejectedKg / maxHarvested) * 100;
              const pendPct = (r.pendingKg / maxHarvested) * 100;
              return (
                <div key={r.groupId} className="space-y-1">
                  <div className="flex items-center justify-between text-xs">
                    <span className="font-bold text-[#143326]">
                      #{idx + 1} {r.groupCode} &middot; {r.groupName}
                    </span>
                    <span className="font-mono text-[#52665a]">
                      Harvested: {formatKg(r.totalHarvestedKg)} &middot; Clean:{" "}
                      <strong className="text-emerald-700">
                        {formatKg(r.totalCleanKg)}
                      </strong>{" "}
                      ({r.cleaningEfficiencyPercent}%)
                    </span>
                  </div>
                  <div className="h-4 w-full bg-[#eef2ec] rounded-full overflow-hidden flex">
                    <div
                      style={{ width: `${cleanPct}%` }}
                      className="bg-[#2d6a4f] h-full"
                      title={`Clean: ${r.totalCleanKg} KG`}
                    />
                    <div
                      style={{ width: `${rejPct}%` }}
                      className="bg-rose-500 h-full"
                      title={`Rejected: ${r.totalRejectedKg} KG`}
                    />
                    <div
                      style={{ width: `${pendPct}%` }}
                      className="bg-amber-400 h-full"
                      title={`Pending: ${r.pendingKg} KG`}
                    />
                  </div>
                </div>
              );
            })}
            <div className="flex gap-5 pt-2 text-xs text-[#52665a]">
              <span className="flex items-center gap-1.5">
                <span className="w-3 h-3 rounded-xs bg-[#2d6a4f] inline-block" />
                Clean / Accepted
              </span>
              <span className="flex items-center gap-1.5">
                <span className="w-3 h-3 rounded-xs bg-rose-500 inline-block" />
                Rejected / Discarded
              </span>
              <span className="flex items-center gap-1.5">
                <span className="w-3 h-3 rounded-xs bg-amber-400 inline-block" />
                Pending Processing
              </span>
            </div>
          </div>
        </Card>

        {/* Detailed Comparison Table */}
        <Card title="Ranked Group Comparison Table">
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead>
                <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                  <th className="py-2 pr-3">Rank</th>
                  <th className="py-2 px-3">Group</th>
                  <th className="py-2 px-3 text-right">Harvests</th>
                  <th className="py-2 px-3 text-right">Harvested KG</th>
                  <th className="py-2 px-3 text-right">Processed KG</th>
                  <th className="py-2 px-3 text-right">Clean KG</th>
                  <th className="py-2 px-3 text-right">Rejected KG</th>
                  <th className="py-2 px-3 text-right">Efficiency %</th>
                  <th className="py-2 pl-3 text-right">Rejection %</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#f0f4ef]">
                {rows.map((r, idx) => (
                  <tr key={r.groupId}>
                    <td className="py-2.5 pr-3 font-bold">#{idx + 1}</td>
                    <td className="py-2.5 px-3 font-semibold">
                      {r.groupCode} &middot; {r.groupName}
                    </td>
                    <td className="py-2.5 px-3 text-right">{r.harvestTransactions}</td>
                    <td className="py-2.5 px-3 text-right font-mono">
                      {r.totalHarvestedKg.toFixed(2)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono">
                      {r.totalProcessedKg.toFixed(2)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono text-emerald-700 font-semibold">
                      {r.totalCleanKg.toFixed(2)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono text-rose-700">
                      {r.totalRejectedKg.toFixed(2)}
                    </td>
                    <td className="py-2.5 px-3 text-right font-semibold">
                      {r.cleaningEfficiencyPercent.toFixed(1)}%
                    </td>
                    <td className="py-2.5 pl-3 text-right">
                      {r.rejectionRatePercent.toFixed(1)}%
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
