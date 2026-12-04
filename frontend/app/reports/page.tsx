"use client";

import React, { Suspense, useEffect, useState, useCallback } from "react";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card, StatCard } from "@/components/Ui";
import { apiFetch, downloadCsvReport, formatKg } from "@/lib/api";
import type {
  AnnualProductionSummary,
  GroupSummary,
  HarvestItem,
  MonthlyProductionRow,
  ProcessingItem,
} from "@/lib/types";

type ReportTab = "daily-harvest" | "daily-processing" | "monthly" | "annual" | "rejections";

export default function ProductionReportsPage() {
  return (
    <Suspense
      fallback={
        <main className="min-h-screen bg-[#f7faf6] p-6">
          <div className="text-sm text-[#52665a]">
            Loading production reports...
          </div>
        </main>
      }
    >
      <ProductionReportsContent />
    </Suspense>
  );
}

function ProductionReportsContent() {
  const { hasPermission } = useAuth();
  const canExport = hasPermission("reports.export");

  const [tab, setTab] = useState<ReportTab>("daily-harvest");
  const [groups, setGroups] = useState<GroupSummary[]>([]);
  const [groupId, setGroupId] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [year, setYear] = useState(String(new Date().getFullYear()));

  const [harvestRows, setHarvestRows] = useState<HarvestItem[]>([]);
  const [procRows, setProcRows] = useState<ProcessingItem[]>([]);
  const [monthlyRows, setMonthlyRows] = useState<MonthlyProductionRow[]>([]);
  const [annualData, setAnnualData] = useState<AnnualProductionSummary | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    apiFetch<GroupSummary[]>("/groups").then(setGroups).catch(() => {});
  }, []);

  const loadReport = useCallback(async () => {
    setError(null);
    const params = new URLSearchParams();
    if (groupId) params.set("groupId", groupId);
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);

    try {
      if (tab === "daily-harvest") {
        setHarvestRows(await apiFetch<HarvestItem[]>(`/harvests?${params.toString()}`));
      } else if (tab === "daily-processing") {
        setProcRows(await apiFetch<ProcessingItem[]>(`/processing?${params.toString()}`));
      } else if (tab === "rejections") {
        setProcRows(
          await apiFetch<ProcessingItem[]>(`/processing/rejections?${params.toString()}`)
        );
      } else if (tab === "monthly") {
        const mp = new URLSearchParams({ year });
        if (groupId) mp.set("groupId", groupId);
        setMonthlyRows(
          await apiFetch<MonthlyProductionRow[]>(`/reports/monthly?${mp.toString()}`)
        );
      } else if (tab === "annual") {
        setAnnualData(
          await apiFetch<AnnualProductionSummary>(`/reports/annual?year=${year}`)
        );
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load report");
    }
  }, [tab, groupId, fromDate, toDate, year]);

  useEffect(() => {
    void loadReport();
  }, [loadReport]);

  const handleExport = async () => {
    const type =
      tab === "daily-harvest"
        ? "harvest"
        : tab === "daily-processing"
        ? "processing"
        : tab === "rejections"
        ? "rejections"
        : tab;

    const params = new URLSearchParams({ type });
    if (groupId) params.set("groupId", groupId);
    if (fromDate) params.set("fromDate", fromDate);
    if (toDate) params.set("toDate", toDate);
    if (tab === "monthly" || tab === "annual") params.set("year", year);

    try {
      await downloadCsvReport(
        `/reports/export?${params.toString()}`,
        `harvest-report-${type}.csv`
      );
    } catch (err) {
      setError(err instanceof Error ? err.message : "Export failed");
    }
  };

  return (
    <AppShell
      title="Production Reports"
      subtitle="Daily harvest, cleaning & sorting, monthly, annual, and rejection reports"
      requiredPermission="reports.view"
    >
      <div className="space-y-5">
        {error && (
          <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
            {error}
          </div>
        )}

        <div className="flex flex-wrap items-center justify-between gap-3 print:hidden">
          <div className="flex flex-wrap gap-2">
            {(
              [
                ["daily-harvest", "Daily Harvest"],
                ["daily-processing", "Daily Cleaning & Sorting"],
                ["monthly", "Monthly Production"],
                ["annual", "Annual Summary"],
                ["rejections", "Rejection Report"],
              ] as [ReportTab, string][]
            ).map(([key, label]) => (
              <button
                key={key}
                onClick={() => setTab(key)}
                className={`px-3.5 py-2 rounded-lg text-xs font-semibold transition cursor-pointer ${
                  tab === key
                    ? "bg-[#1b4332] text-white"
                    : "bg-white border border-[#cad6ca] text-[#143326] hover:bg-[#f0f5f1]"
                }`}
              >
                {label}
              </button>
            ))}
          </div>

          <div className="flex gap-2">
            {canExport && (
              <button
                onClick={handleExport}
                className="px-3.5 py-2 rounded-lg bg-[#2d6a4f] hover:bg-[#1b4332] text-white text-xs font-semibold cursor-pointer"
              >
                Export CSV
              </button>
            )}
            <button
              onClick={() => window.print()}
              className="px-3.5 py-2 rounded-lg bg-white border border-[#cad6ca] text-[#143326] text-xs font-semibold cursor-pointer"
            >
              Print / PDF
            </button>
          </div>
        </div>

        <Card title="Report Parameters">
          <div className="grid grid-cols-1 sm:grid-cols-4 gap-3">
            {tab !== "annual" && (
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
            )}
            {(tab === "monthly" || tab === "annual") && (
              <input
                type="number"
                min="2020"
                max="2100"
                value={year}
                onChange={(e) => setYear(e.target.value)}
                className="px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
              />
            )}
            {tab !== "monthly" && tab !== "annual" && (
              <>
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
              </>
            )}
          </div>
        </Card>

        {tab === "daily-harvest" && (
          <Card title={`Daily Harvest Report (${harvestRows.length} transactions)`}>
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead>
                  <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                    <th className="py-2 pr-3">Date</th>
                    <th className="py-2 px-3">Ref</th>
                    <th className="py-2 px-3">Group</th>
                    <th className="py-2 px-3 text-right">Harvested KG</th>
                    <th className="py-2 px-3 text-right">Processed KG</th>
                    <th className="py-2 px-3 text-right">Pending KG</th>
                    <th className="py-2 pl-3">Registrar</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f4ef]">
                  {harvestRows.map((h) => (
                    <tr key={h.harvestId}>
                      <td className="py-2 pr-3">{h.harvestDate}</td>
                      <td className="py-2 px-3 font-mono text-xs">{h.transactionRef}</td>
                      <td className="py-2 px-3 font-medium">{h.groupName}</td>
                      <td className="py-2 px-3 text-right font-mono font-semibold">
                        {h.totalKg.toFixed(2)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono">{h.processedKg.toFixed(2)}</td>
                      <td className="py-2 px-3 text-right font-mono text-amber-700">
                        {h.remainingKg.toFixed(2)}
                      </td>
                      <td className="py-2 pl-3 text-xs">{h.recordedByName}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>
        )}

        {(tab === "daily-processing" || tab === "rejections") && (
          <Card
            title={
              tab === "rejections"
                ? `Rejection Report (${procRows.length} events)`
                : `Daily Cleaning & Sorting Report (${procRows.length} batches)`
            }
          >
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead>
                  <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                    <th className="py-2 pr-3">Date</th>
                    <th className="py-2 px-3">Batch Ref</th>
                    <th className="py-2 px-3">Group</th>
                    <th className="py-2 px-3 text-right">Clean KG</th>
                    <th className="py-2 px-3 text-right">Rejected KG</th>
                    <th className="py-2 px-3 text-right">Eff %</th>
                    <th className="py-2 px-3 text-right">Rej %</th>
                    <th className="py-2 pl-3">Rejection Reason</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f4ef]">
                  {procRows.map((p) => (
                    <tr key={p.processingId}>
                      <td className="py-2 pr-3">{p.processingDate}</td>
                      <td className="py-2 px-3 font-mono text-xs">{p.processingRef}</td>
                      <td className="py-2 px-3 font-medium">{p.groupName}</td>
                      <td className="py-2 px-3 text-right font-mono text-emerald-700 font-semibold">
                        {p.cleanKg.toFixed(2)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono text-rose-700">
                        {p.rejectedKg.toFixed(2)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono">
                        {p.cleaningEfficiencyPercent.toFixed(1)}%
                      </td>
                      <td className="py-2 px-3 text-right font-mono">
                        {p.rejectionRatePercent.toFixed(1)}%
                      </td>
                      <td className="py-2 pl-3 text-xs">{p.rejectionReason ?? "-"}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>
        )}

        {tab === "monthly" && (
          <Card title={`Monthly Production Breakdown (${year})`}>
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead>
                  <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                    <th className="py-2 pr-3">Month</th>
                    <th className="py-2 px-3">Scope</th>
                    <th className="py-2 px-3 text-right">Harvested KG</th>
                    <th className="py-2 px-3 text-right">Processed KG</th>
                    <th className="py-2 px-3 text-right">Clean KG</th>
                    <th className="py-2 px-3 text-right">Rejected KG</th>
                    <th className="py-2 px-3 text-right">Efficiency %</th>
                    <th className="py-2 pl-3 text-right">Rejection %</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f4ef]">
                  {monthlyRows.map((m) => (
                    <tr key={m.month}>
                      <td className="py-2 pr-3 font-semibold">{m.monthLabel}</td>
                      <td className="py-2 px-3 text-xs text-[#52665a]">{m.groupName}</td>
                      <td className="py-2 px-3 text-right font-mono">{m.totalHarvestedKg.toFixed(2)}</td>
                      <td className="py-2 px-3 text-right font-mono">{m.totalProcessedKg.toFixed(2)}</td>
                      <td className="py-2 px-3 text-right font-mono text-emerald-700 font-semibold">
                        {m.totalCleanKg.toFixed(2)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono text-rose-700">
                        {m.totalRejectedKg.toFixed(2)}
                      </td>
                      <td className="py-2 px-3 text-right font-mono">
                        {m.cleaningEfficiencyPercent.toFixed(1)}%
                      </td>
                      <td className="py-2 pl-3 text-right font-mono">
                        {m.rejectionRatePercent.toFixed(1)}%
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>
        )}

        {tab === "annual" && annualData && (
          <div className="space-y-5">
            <div className="grid grid-cols-1 sm:grid-cols-4 gap-4">
              <StatCard label={`${annualData.year} Harvested`} value={formatKg(annualData.totalHarvestedKg)} />
              <StatCard
                label={`${annualData.year} Clean Accepted`}
                value={formatKg(annualData.totalCleanKg)}
                hint={`Efficiency: ${annualData.cleaningEfficiencyPercent}%`}
                tone="green"
              />
              <StatCard
                label={`${annualData.year} Rejected`}
                value={formatKg(annualData.totalRejectedKg)}
                hint={`Rejection Rate: ${annualData.rejectionRatePercent}%`}
                tone="red"
              />
              <StatCard label={`${annualData.year} Processed`} value={formatKg(annualData.totalProcessedKg)} />
            </div>

            <Card title={`Annual Group Totals (${annualData.year})`}>
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left">
                  <thead>
                    <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                      <th className="py-2 pr-3">Group</th>
                      <th className="py-2 px-3 text-right">Harvested KG</th>
                      <th className="py-2 px-3 text-right">Clean KG</th>
                      <th className="py-2 px-3 text-right">Rejected KG</th>
                      <th className="py-2 pl-3 text-right">Efficiency %</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[#f0f4ef]">
                    {annualData.groupTotals.map((g) => (
                      <tr key={g.groupId}>
                        <td className="py-2 pr-3 font-semibold">{g.groupCode} &middot; {g.groupName}</td>
                        <td className="py-2 px-3 text-right font-mono">{g.totalHarvestedKg.toFixed(2)}</td>
                        <td className="py-2 px-3 text-right font-mono text-emerald-700 font-semibold">
                          {g.totalCleanKg.toFixed(2)}
                        </td>
                        <td className="py-2 px-3 text-right font-mono text-rose-700">
                          {g.totalRejectedKg.toFixed(2)}
                        </td>
                        <td className="py-2 pl-3 text-right font-mono">
                          {g.cleaningEfficiencyPercent.toFixed(1)}%
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </Card>
          </div>
        )}
      </div>
    </AppShell>
  );
}
