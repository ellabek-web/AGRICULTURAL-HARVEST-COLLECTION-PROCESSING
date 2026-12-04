"use client";

import React, { Suspense, useEffect, useState, useCallback } from "react";
import { useParams } from "next/navigation";
import Link from "next/link";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card, StatCard, StatusBadge } from "@/components/Ui";
import { apiFetch, formatKg } from "@/lib/api";
import type { GroupDetail, MemberItem } from "@/lib/types";

export default function GroupDetailPage() {
  return (
    <Suspense fallback={<GroupDetailLoading />}>
      <GroupDetailContent />
    </Suspense>
  );
}

function GroupDetailLoading() {
  return (
    <main className="min-h-screen bg-[#f7faf6] p-6">
      <div className="text-sm text-[#52665a]">Loading group details...</div>
    </main>
  );
}

function GroupDetailContent() {
  const params = useParams<{ id: string }>();
  const groupId = Number(params.id);
  const { hasPermission } = useAuth();
  const canManageMembers = hasPermission("members.manage");

  const [group, setGroup] = useState<GroupDetail | null>(null);
  const [error, setError] = useState<string | null>(null);

  const [editingMemberId, setEditingMemberId] = useState<number | null>(null);
  const [fullName, setFullName] = useState("");
  const [memberCode, setMemberCode] = useState("");
  const [phone, setPhone] = useState("");
  const [isActive, setIsActive] = useState(true);
  const [saving, setSaving] = useState(false);

  const loadGroup = useCallback(async () => {
    try {
      const data = await apiFetch<GroupDetail>(`/groups/${groupId}`);
      setGroup(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load group");
    }
  }, [groupId]);

  useEffect(() => {
    if (!Number.isNaN(groupId)) {
      void loadGroup();
    }
  }, [groupId, loadGroup]);

  const handleSaveMember = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSaving(true);
    try {
      if (editingMemberId) {
        await apiFetch(`/groups/${groupId}/members/${editingMemberId}`, {
          method: "PUT",
          body: JSON.stringify({ fullName, memberCode, phone, isActive }),
        });
      } else {
        await apiFetch(`/groups/${groupId}/members`, {
          method: "POST",
          body: JSON.stringify({ fullName, memberCode, phone, isActive }),
        });
      }
      resetForm();
      await loadGroup();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to save member");
    } finally {
      setSaving(false);
    }
  };

  const resetForm = () => {
    setEditingMemberId(null);
    setFullName("");
    setMemberCode("");
    setPhone("");
    setIsActive(true);
  };

  const startEdit = (m: MemberItem) => {
    setEditingMemberId(m.memberId);
    setFullName(m.fullName);
    setMemberCode(m.memberCode);
    setPhone(m.phone);
    setIsActive(m.isActive);
  };

  return (
    <AppShell
      title={group ? `${group.groupCode} · ${group.groupName}` : "Group Details"}
      subtitle="Group production summary and member roster (member-level productivity is outside system scope)"
      requiredPermission="groups.view"
    >
      <div className="mb-4">
        <Link
          href="/groups"
          className="text-sm font-semibold text-[#2d6a4f] hover:underline"
        >
          &larr; Back to Group List
        </Link>
      </div>

      {error && (
        <div className="mb-4 p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
          {error}
        </div>
      )}

      {!group ? (
        <div className="text-sm text-[#52665a]">Loading group details...</div>
      ) : (
        <div className="space-y-6">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <StatCard
              label="Total Harvested"
              value={formatKg(group.totalHarvestedKg)}
            />
            <StatCard
              label="Total Clean Accepted"
              value={formatKg(group.totalCleanKg)}
              hint={`Cleaning Efficiency: ${group.cleaningEfficiencyPercent}%`}
              tone="green"
            />
            <StatCard
              label="Total Rejected / Discarded"
              value={formatKg(group.totalRejectedKg)}
              hint={`Rejection Rate: ${group.rejectionRatePercent}%`}
              tone="red"
            />
            <StatCard
              label="Registered Members"
              value={`${group.members.filter((m) => m.isActive).length} Active`}
              hint={`${group.members.length} total members in roster`}
            />
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
            <div className={canManageMembers ? "lg:col-span-2" : "lg:col-span-3"}>
              <Card title="Group Member Roster">
                <div className="overflow-x-auto">
                  <table className="w-full text-sm text-left">
                    <thead>
                      <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                        <th className="py-2 pr-3">Member Code</th>
                        <th className="py-2 px-3">Full Name</th>
                        <th className="py-2 px-3">Phone</th>
                        <th className="py-2 px-3">Status</th>
                        {canManageMembers && (
                          <th className="py-2 pl-3 text-right">Action</th>
                        )}
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-[#f0f4ef]">
                      {group.members.map((m) => (
                        <tr key={m.memberId}>
                          <td className="py-2.5 pr-3 font-mono text-xs">
                            {m.memberCode}
                          </td>
                          <td className="py-2.5 px-3 font-semibold">
                            {m.fullName}
                          </td>
                          <td className="py-2.5 px-3 text-[#52665a]">
                            {m.phone || "-"}
                          </td>
                          <td className="py-2.5 px-3">
                            <StatusBadge
                              status={m.isActive ? "Active" : "Inactive"}
                            />
                          </td>
                          {canManageMembers && (
                            <td className="py-2.5 pl-3 text-right">
                              <button
                                onClick={() => startEdit(m)}
                                className="text-xs font-semibold text-sky-700 hover:underline cursor-pointer"
                              >
                                Edit
                              </button>
                            </td>
                          )}
                        </tr>
                      ))}
                      {group.members.length === 0 && (
                        <tr>
                          <td
                            colSpan={5}
                            className="py-4 text-center text-[#647a6c]"
                          >
                            No members registered in this group yet.
                          </td>
                        </tr>
                      )}
                    </tbody>
                  </table>
                </div>
              </Card>
            </div>

            {canManageMembers && (
              <Card
                title={editingMemberId ? "Edit Member" : "Add Group Member"}
              >
                <form onSubmit={handleSaveMember} className="space-y-4">
                  <div>
                    <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                      Full Name
                    </label>
                    <input
                      required
                      value={fullName}
                      onChange={(e) => setFullName(e.target.value)}
                      className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                      Member Code
                    </label>
                    <input
                      value={memberCode}
                      onChange={(e) => setMemberCode(e.target.value)}
                      placeholder="Auto-generated if blank"
                      className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                      Phone
                    </label>
                    <input
                      value={phone}
                      onChange={(e) => setPhone(e.target.value)}
                      className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                    />
                  </div>
                  <label className="flex items-center gap-2 text-sm">
                    <input
                      type="checkbox"
                      checked={isActive}
                      onChange={(e) => setIsActive(e.target.checked)}
                    />
                    <span>Active member</span>
                  </label>
                  <div className="flex gap-2">
                    <button
                      type="submit"
                      disabled={saving}
                      className="flex-1 py-2 px-4 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] text-white text-sm font-semibold cursor-pointer"
                    >
                      {saving
                        ? "Saving..."
                        : editingMemberId
                        ? "Update Member"
                        : "Add Member"}
                    </button>
                    {editingMemberId && (
                      <button
                        type="button"
                        onClick={resetForm}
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
        </div>
      )}
    </AppShell>
  );
}
