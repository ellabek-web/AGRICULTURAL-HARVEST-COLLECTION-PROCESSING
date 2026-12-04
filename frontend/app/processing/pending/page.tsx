"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card, StatusBadge } from "@/components/Ui";
import { apiFetch, formatKg } from "@/lib/api";
import type { HarvestItem } from "@/lib/types";

export default function PendingProcessingPage() {
  const { hasPermission } = useAuth();
  const canProcess = hasPermission("processing.create");
  const [items, setItems] = useState<HarvestItem[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    apiFetch<HarvestItem[]>("/harvests/pending")
      .then(setItems)
      .catch((err) =>
        setError(
          err instanceof Error
            ? err.message
            : "Failed to load pending harvests"
        )
      );
  }, []);

  return (
    <AppShell
      title="Pending Processing Records"
      subtitle="Harvest transactions awaiting full or partial cleaning and sorting"
      requiredPermission="processing.view"
    >
      {error && (
        <div className="mb-4 p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
          {error}
        </div>
      )}

      <Card title={`Awaiting Processing (${items.length})`}>
        <div className="overflow-x-auto">
          <table className="w-full text-sm text-left">
            <thead>
              <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                <th className="py-2 pr-3">Harvest Ref</th>
                <th className="py-2 px-3">Date</th>
                <th className="py-2 px-3">Group</th>
                <th className="py-2 px-3 text-right">Total Harvested</th>
                <th className="py-2 px-3 text-right">Already Processed</th>
                <th className="py-2 px-3 text-right">Remaining KG</th>
                <th className="py-2 px-3">Status</th>
                {canProcess && <th className="py-2 pl-3 text-right">Action</th>}
              </tr>
            </thead>
            <tbody className="divide-y divide-[#f0f4ef]">
              {items.map((h) => (
                <tr key={h.harvestId} className="hover:bg-[#f9fbf8]">
                  <td className="py-3 pr-3 font-mono text-xs font-semibold">
                    {h.transactionRef}
                  </td>
                  <td className="py-3 px-3">{h.harvestDate}</td>
                  <td className="py-3 px-3 font-medium">
                    {h.groupCode} &middot; {h.groupName}
                  </td>
                  <td className="py-3 px-3 text-right font-mono">
                    {formatKg(h.totalKg)}
                  </td>
                  <td className="py-3 px-3 text-right font-mono text-[#52665a]">
                    {formatKg(h.processedKg)}
                  </td>
                  <td className="py-3 px-3 text-right font-mono font-bold text-amber-700">
                    {formatKg(h.remainingKg)}
                  </td>
                  <td className="py-3 px-3">
                    <StatusBadge status={h.status} />
                  </td>
                  {canProcess && (
                    <td className="py-3 pl-3 text-right">
                      <Link
                        href={`/processing/register?harvestId=${h.harvestId}`}
                        className="inline-block px-3 py-1.5 rounded-md bg-[#2d6a4f] hover:bg-[#1b4332] text-white text-xs font-semibold"
                      >
                        Process Batch
                      </Link>
                    </td>
                  )}
                </tr>
              ))}
              {items.length === 0 && (
                <tr>
                  <td colSpan={8} className="py-6 text-center text-[#647a6c]">
                    All recorded harvests have been completely processed.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </Card>
    </AppShell>
  );
}
