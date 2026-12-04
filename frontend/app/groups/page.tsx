"use client";

import React, { useEffect, useState, useCallback } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card, StatusBadge } from "@/components/Ui";
import { apiFetch, formatKg } from "@/lib/api";
import type { GroupSummary } from "@/lib/types";

export default function GroupsPage() {
  const router = useRouter();
  const { hasPermission } = useAuth();
  const canManage = hasPermission("groups.manage");

  const [groups, setGroups] = useState<GroupSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [editingId, setEditingId] = useState<number | null>(null);
  const [groupCode, setGroupCode] = useState("");
  const [groupName, setGroupName] = useState("");
  const [description, setDescription] = useState("");
  const [saving, setSaving] = useState(false);

  const loadGroups = useCallback(async () => {
    setLoading(true);
    try {
      const list = await apiFetch<GroupSummary[]>("/groups");
      setGroups(list);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load groups");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadGroups();
  }, [loadGroups]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSaving(true);
    try {
      if (editingId) {
        await apiFetch(`/groups/${editingId}`, {
          method: "PUT",
          body: JSON.stringify({ groupCode, groupName, description }),
        });
      } else {
        const created = await apiFetch<GroupSummary>("/groups", {
          method: "POST",
          body: JSON.stringify({ groupCode, groupName, description }),
        });
        router.push(`/groups/${created.groupId}?new=1`);
        return;
      }
      setEditingId(null);
      setGroupCode("");
      setGroupName("");
      setDescription("");
      await loadGroups();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to save group");
    } finally {
      setSaving(false);
    }
  };

  const toggleStatus = async (group: GroupSummary) => {
    try {
      await apiFetch(`/groups/${group.groupId}/status`, {
        method: "PATCH",
        body: JSON.stringify({ isActive: !group.isActive }),
      });
      await loadGroups();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Status update failed");
    }
  };

  return (
    <AppShell
      title="Agricultural Groups"
      subtitle="Manage the six agricultural groups and review group-level production totals"
      requiredPermission="groups.view"
    >
      {error && (
        <div className="mb-4 p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
          {error}
        </div>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className={canManage ? "lg:col-span-2" : "lg:col-span-3"}>
          <Card title={`Registered Groups (${groups.length})`}>
            {loading ? (
              <div className="text-sm text-[#52665a]">Loading groups...</div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left">
                  <thead>
                    <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                      <th className="py-2 pr-3">Code &amp; Name</th>
                      <th className="py-2 px-3">Members</th>
                      <th className="py-2 px-3">Group Leader</th>
                      <th className="py-2 px-3 text-right">Harvested</th>
                      <th className="py-2 px-3 text-right">Clean</th>
                      <th className="py-2 px-3">Status</th>
                      <th className="py-2 pl-3 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[#f0f4ef]">
                    {groups.map((g) => (
                      <tr key={g.groupId} className="hover:bg-[#f9fbf8]">
                        <td className="py-3 pr-3">
                          <Link
                            href={`/groups/${g.groupId}`}
                            className="font-semibold text-[#1b4332] hover:underline"
                          >
                            {g.groupCode} &middot; {g.groupName}
                          </Link>
                          <div className="text-xs text-[#647a6c]">
                            {g.description}
                          </div>
                        </td>
                        <td className="py-3 px-3">
                          {g.activeMemberCount} active / {g.memberCount} total
                        </td>
                        <td className="py-3 px-3">
                          <div className="font-semibold text-[#1b4332]">
                            {g.groupLeaderName ?? "Not assigned"}
                          </div>
                          {g.groupLeaderPhone && (
                            <div className="text-xs text-[#647a6c]">{g.groupLeaderPhone}</div>
                          )}
                        </td>
                        <td className="py-3 px-3 text-right font-mono">
                          {formatKg(g.totalHarvestedKg)}
                        </td>
                        <td className="py-3 px-3 text-right font-mono text-emerald-700 font-semibold">
                          {formatKg(g.totalCleanKg)}
                        </td>
                        <td className="py-3 px-3">
                          <StatusBadge status={g.isActive ? "Active" : "Inactive"} />
                        </td>
                        <td className="py-3 pl-3 text-right space-x-2 whitespace-nowrap">
                          <Link
                            href={`/groups/${g.groupId}`}
                            className="text-xs font-semibold text-[#2d6a4f] hover:underline"
                          >
                            Details
                          </Link>
                          {canManage && (
                            <>
                              <button
                                onClick={() => {
                                  setEditingId(g.groupId);
                                  setGroupCode(g.groupCode);
                                  setGroupName(g.groupName);
                                  setDescription(g.description);
                                }}
                                className="text-xs font-semibold text-sky-700 hover:underline cursor-pointer"
                              >
                                Edit
                              </button>
                              <button
                                onClick={() => toggleStatus(g)}
                                className="text-xs font-semibold text-amber-700 hover:underline cursor-pointer"
                              >
                                {g.isActive ? "Deactivate" : "Activate"}
                              </button>
                            </>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </Card>
        </div>

        {canManage && (
          <Card title={editingId ? "Edit Group" : "Register New Group"}>
            <form onSubmit={handleSave} className="space-y-4">
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Group Code
                </label>
                <input
                  required
                  value={groupCode}
                  onChange={(e) => setGroupCode(e.target.value)}
                  placeholder="e.g. GRP-07"
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Group Name
                </label>
                <input
                  required
                  value={groupName}
                  onChange={(e) => setGroupName(e.target.value)}
                  placeholder="e.g. Cedar Ridge Growers"
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Description
                </label>
                <textarea
                  rows={3}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder="Zone, crop focus, or notes"
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
              <div className="flex gap-2">
                <button
                  type="submit"
                  disabled={saving}
                  className="flex-1 py-2 px-4 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] text-white text-sm font-semibold cursor-pointer"
                >
                  {saving ? "Saving..." : editingId ? "Update Group" : "Create Group"}
                </button>
                {editingId && (
                  <button
                    type="button"
                    onClick={() => {
                      setEditingId(null);
                      setGroupCode("");
                      setGroupName("");
                      setDescription("");
                    }}
                    className="py-2 px-3 rounded-lg border border-[#cad6ca] text-sm cursor-pointer"
                  >
                    Cancel
                  </button>
                )}
              </div>
            </form>
          </Card>
        )}
      </div>
    </AppShell>
  );
}
