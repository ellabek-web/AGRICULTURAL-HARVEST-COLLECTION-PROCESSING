"use client";

import React, { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card, StatCard, StatusBadge } from "@/components/Ui";
import { apiFetch, formatKg, todayIsoDate } from "@/lib/api";
import type { DashboardSummary } from "@/lib/types";

export default function DashboardPage() {
  const { hasPermission } = useAuth();
  const [toDate, setToDate] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [data, setData] = useState<DashboardSummary | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setToDate(todayIsoDate());
    const date = new Date();
    date.setDate(date.getDate() - 29);
    setFromDate(date.toISOString().slice(0, 10));
  }, []);

  const loadDashboard = useCallback(async () => {
    if (!hasPermission("reports.view") || !fromDate || !toDate) return;
    setError(null);
    try {
      const params = new URLSearchParams({ fromDate, toDate });
      setData(await apiFetch<DashboardSummary>(`/reports/dashboard?${params}`));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load dashboard");
    }
  }, [fromDate, hasPermission, toDate]);

  useEffect(() => {
    void loadDashboard();
  }, [loadDashboard]);

  const periodLabel = `${fromDate} to ${toDate}`;

  return (
    <AppShell
      title="Production Dashboard"
      subtitle="Daily and selected-period group harvest, cleaning efficiency, and rejection overview"
      requiredPermission="reports.view"
    >
      {error && (
        <div className="mb-4 p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
          {error}
        </div>
      )}

      <div className="mb-5">
        <Card title="Dashboard Period">
          <div className="flex flex-wrap items-end gap-3">
            <label className="text-xs font-semibold uppercase text-[#42574a]">
              From
              <input
                type="date"
                value={fromDate}
                onChange={(e) => setFromDate(e.target.value)}
                className="mt-1 block px-3 py-2 rounded-lg border border-[#cad6ca] text-sm font-normal normal-case"
              />
            </label>
            <label className="text-xs font-semibold uppercase text-[#42574a]">
              To
              <input
                type="date"
                value={toDate}
                onChange={(e) => setToDate(e.target.value)}
                className="mt-1 block px-3 py-2 rounded-lg border border-[#cad6ca] text-sm font-normal normal-case"
              />
            </label>
            <span className="pb-2 text-sm text-[#52665a]">{periodLabel}</span>
          </div>
        </Card>
      </div>

      {!data ? (
        <div className="text-sm text-[#52665a]">Loading production metrics...</div>
      ) : (
        <div className="space-y-6">
          {/* Quick Actions */}
          <div className="flex flex-wrap gap-3">
            {hasPermission("harvest.create") && (
              <Link
                href="/harvest/register"
                className="px-4 py-2 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] text-white text-sm font-semibold"
              >
                + Register Harvest
              </Link>
            )}
            {hasPermission("processing.create") && (
              <Link
                href="/processing/pending"
                className="px-4 py-2 rounded-lg bg-[#2d6a4f] hover:bg-[#40916c] text-white text-sm font-semibold"
              >
                Process Pending Harvests ({data.pendingHarvestCount})
              </Link>
            )}
            <Link
              href="/reports/comparison"
              className="px-4 py-2 rounded-lg bg-white border border-[#cad6ca] hover:bg-[#f0f5f1] text-[#143326] text-sm font-semibold"
            >
              Compare All Groups
            </Link>
          </div>

          {/* KPI Cards */}
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <StatCard
              label="Today's Harvested"
              value={formatKg(data.todayHarvestedKg)}
              hint={`Selected period: ${formatKg(data.periodTotalHarvestedKg)}`}
            />
            <StatCard
              label="Period Clean Accepted"
              value={formatKg(data.periodTotalCleanKg)}
              hint={`Efficiency: ${data.periodCleaningEfficiencyPercent}%`}
              tone="green"
            />
            <StatCard
              label="Period Rejected / Discarded"
              value={formatKg(data.periodTotalRejectedKg)}
              hint={`Rejection rate: ${data.periodRejectionRatePercent}%`}
              tone="red"
            />
            <StatCard
              label="Pending Processing Queue"
              value={formatKg(data.pendingProcessingKg)}
              hint={`${data.pendingHarvestCount} harvest record(s) awaiting cleaning`}
              tone="amber"
            />
          </div>

          {/* Top Group Banner */}
          {data.topProducingGroupName && (
            <div className="bg-[#e9f5ee] border border-[#b7e4c7] rounded-xl px-5 py-3.5 flex flex-wrap items-center justify-between gap-3">
              <div>
                <div className="text-xs font-bold uppercase tracking-wider text-[#1b4332]">
                  Top Clean-Production Group (Selected Period)
                </div>
                <div className="text-base font-bold text-[#143326]">
                  {data.topProducingGroupName}
                </div>
              </div>
              <div className="text-lg font-bold text-[#2d6a4f]">
                {formatKg(data.topProducingGroupCleanKg)} Clean Herbs
              </div>
            </div>
          )}

          {/* Group Breakdown Table */}
          <Card
            title={`Group Production Summary (${periodLabel})`}
            action={
              <Link
                href="/reports"
                className="text-xs font-semibold text-[#2d6a4f] hover:underline"
              >
                Full Production Reports &rarr;
              </Link>
            }
          >
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead>
                  <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                    <th className="py-2 pr-3">Group</th>
                    <th className="py-2 px-3 text-right">Harvested</th>
                    <th className="py-2 px-3 text-right">Processed</th>
                    <th className="py-2 px-3 text-right">Clean</th>
                    <th className="py-2 px-3 text-right">Rejected</th>
                    <th className="py-2 px-3 text-right">Pending</th>
                    <th className="py-2 pl-3 text-right">Efficiency</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f4ef]">
                  {data.groupBreakdown.map((g) => (
                    <tr key={g.groupId} className="hover:bg-[#f9fbf8]">
                      <td className="py-2.5 pr-3">
                        <Link
                          href={`/groups/${g.groupId}`}
                          className="font-semibold text-[#1b4332] hover:underline"
                        >
                          {g.groupCode} &middot; {g.groupName}
                        </Link>
                      </td>
                      <td className="py-2.5 px-3 text-right font-mono">
                        {g.totalHarvestedKg.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-3 text-right font-mono">
                        {g.totalProcessedKg.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-3 text-right font-mono text-emerald-700 font-semibold">
                        {g.totalCleanKg.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-3 text-right font-mono text-rose-700">
                        {g.totalRejectedKg.toFixed(2)}
                      </td>
                      <td className="py-2.5 px-3 text-right font-mono text-amber-700">
                        {g.pendingKg.toFixed(2)}
                      </td>
                      <td className="py-2.5 pl-3 text-right font-semibold">
                        {g.cleaningEfficiencyPercent.toFixed(1)}%
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>

          {/* Recent Activity */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <Card
              title="Recent Harvest Transactions"
              action={
                <Link
                  href="/harvest/history"
                  className="text-xs font-semibold text-[#2d6a4f] hover:underline"
                >
                  View All
                </Link>
              }
            >
              <div className="space-y-3">
                {data.recentHarvests.map((h) => (
                  <div
                    key={h.harvestId}
                    className="flex items-center justify-between border-b border-[#f0f4ef] pb-2.5 last:border-0 last:pb-0 text-sm"
                  >
                    <div>
                      <div className="font-semibold text-[#143326]">
                        {h.transactionRef} &middot; {h.groupName}
                      </div>
                      <div className="text-xs text-[#647a6c]">
                        {h.harvestDate} &middot; By {h.recordedByName}
                      </div>
                    </div>
                    <div className="text-right">
                      <div className="font-mono font-bold">
                        {formatKg(h.totalKg)}
                      </div>
                      <StatusBadge status={h.status} />
                    </div>
                  </div>
                ))}
              </div>
            </Card>

            <Card
              title="Recent Cleaning &amp; Sorting Batches"
              action={
                <Link
                  href="/processing/history"
                  className="text-xs font-semibold text-[#2d6a4f] hover:underline"
                >
                  View All
                </Link>
              }
            >
              <div className="space-y-3">
                {data.recentProcessing.map((p) => (
                  <div
                    key={p.processingId}
                    className="flex items-center justify-between border-b border-[#f0f4ef] pb-2.5 last:border-0 last:pb-0 text-sm"
                  >
                    <div>
                      <div className="font-semibold text-[#143326]">
                        {p.processingRef} &middot; {p.groupName}
                      </div>
                      <div className="text-xs text-[#647a6c]">
                        {p.processingDate} &middot; Harvest {p.harvestTransactionRef}
                      </div>
                    </div>
                    <div className="text-right text-xs">
                      <div className="text-emerald-700 font-semibold">
                        Clean: {p.cleanKg.toFixed(2)} KG ({p.cleaningEfficiencyPercent}%)
                      </div>
                      <div className="text-rose-700">
                        Rejected: {p.rejectedKg.toFixed(2)} KG ({p.rejectionRatePercent}%)
                      </div>
                    </div>
                  </div>
                ))}
              </div>
            </Card>
          </div>
        </div>
      )}
    </AppShell>
  );
}
