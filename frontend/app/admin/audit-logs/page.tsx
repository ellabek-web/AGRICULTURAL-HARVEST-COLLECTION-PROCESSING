"use client";

import React, { useEffect, useState, useCallback } from "react";
import { AppShell } from "@/components/AppShell";
import { Card } from "@/components/Ui";
import { apiFetch } from "@/lib/api";
import type { AuditLogItem } from "@/lib/types";

export default function AuditLogsPage() {
  const [logs, setLogs] = useState<AuditLogItem[]>([]);
  const [username, setUsername] = useState("");
  const [action, setAction] = useState("");
  const [entityName, setEntityName] = useState("");
  const [error, setError] = useState<string | null>(null);

  const loadLogs = useCallback(async () => {
    const params = new URLSearchParams();
    if (username) params.set("username", username);
    if (action) params.set("action", action);
    if (entityName) params.set("entityName", entityName);

    try {
      const data = await apiFetch<AuditLogItem[]>(
        `/audit-logs?${params.toString()}`
      );
      setLogs(data);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Failed to load audit logs"
      );
    }
  }, [username, action, entityName]);

  useEffect(() => {
    void loadLogs();
  }, [loadLogs]);

  return (
    <AppShell
      title="Audit Logs"
      subtitle="Immutable trail of authentication, group updates, harvest entries, and processing batches"
      requiredPermission="audit.view"
    >
      <div className="space-y-5">
        {error && (
          <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
            {error}
          </div>
        )}

        <Card title="Filter Audit Trail">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <input
              placeholder="Filter by username..."
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              className="px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
            />
            <input
              placeholder="Filter by action (e.g. CREATE_HARVEST)..."
              value={action}
              onChange={(e) => setAction(e.target.value)}
              className="px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
            />
            <select
              value={entityName}
              onChange={(e) => setEntityName(e.target.value)}
              className="px-3 py-2 rounded-lg border border-[#cad6ca] bg-white text-sm"
            >
              <option value="">All Entities</option>
              <option value="HarvestRecord">HarvestRecord</option>
              <option value="ProcessingRecord">ProcessingRecord</option>
              <option value="AgriculturalGroup">AgriculturalGroup</option>
              <option value="Member">Member</option>
              <option value="User">User</option>
              <option value="Role">Role</option>
            </select>
          </div>
        </Card>

        <Card title={`Audit Entries (${logs.length})`}>
          <div className="overflow-x-auto">
            <table className="w-full text-sm text-left">
              <thead>
                <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                  <th className="py-2 pr-3">Timestamp (UTC)</th>
                  <th className="py-2 px-3">User</th>
                  <th className="py-2 px-3">Action</th>
                  <th className="py-2 px-3">Entity</th>
                  <th className="py-2 pl-3">Details</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#f0f4ef]">
                {logs.map((log) => (
                  <tr key={log.logId} className="hover:bg-[#f9fbf8]">
                    <td className="py-2 pr-3 font-mono text-xs whitespace-nowrap">
                      {new Date(log.createdAt).toISOString().replace("T", " ").slice(0, 19)}
                    </td>
                    <td className="py-2 px-3 font-semibold">{log.username}</td>
                    <td className="py-2 px-3 font-mono text-xs text-[#1b4332]">
                      {log.action}
                    </td>
                    <td className="py-2 px-3 text-xs">
                      {log.entityName} #{log.entityId}
                    </td>
                    <td className="py-2 pl-3 text-xs text-[#3b4e42]">
                      {log.details}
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
