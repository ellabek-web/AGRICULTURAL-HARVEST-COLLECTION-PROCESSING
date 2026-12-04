"use client";

import React, { useEffect, useState, useCallback } from "react";
import { AppShell } from "@/components/AppShell";
import { Card, StatusBadge } from "@/components/Ui";
import { apiFetch } from "@/lib/api";
import type { RoleItem, UserSummary } from "@/lib/types";

export default function UsersManagementPage() {
  const [users, setUsers] = useState<UserSummary[]>([]);
  const [roles, setRoles] = useState<RoleItem[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [editingUser, setEditingUser] = useState<UserSummary | null>(null);
  const [username, setUsername] = useState("");
  const [fullName, setFullName] = useState("");
  const [password, setPassword] = useState("");
  const [selectedRoleIds, setSelectedRoleIds] = useState<number[]>([]);
  const [isActive, setIsActive] = useState(true);
  const [resettingUser, setResettingUser] = useState<UserSummary | null>(null);
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [resettingPassword, setResettingPassword] = useState(false);

  const loadAll = useCallback(async () => {
    try {
      const [uList, rList] = await Promise.all([
        apiFetch<UserSummary[]>("/users"),
        apiFetch<RoleItem[]>("/roles"),
      ]);
      setUsers(uList);
      setRoles(rList);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to load users");
    }
  }, []);

  useEffect(() => {
    void loadAll();
  }, [loadAll]);

  const resetForm = () => {
    setEditingUser(null);
    setUsername("");
    setFullName("");
    setPassword("");
    setSelectedRoleIds([]);
    setIsActive(true);
  };

  const toggleRole = (roleId: number) => {
    setSelectedRoleIds((prev) =>
      prev.includes(roleId)
        ? prev.filter((id) => id !== roleId)
        : [...prev, roleId]
    );
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setNotice(null);

    if (selectedRoleIds.length === 0) {
      setError("Select at least one role for this user.");
      return;
    }

    try {
      if (editingUser) {
        await apiFetch(`/users/${editingUser.userId}`, {
          method: "PUT",
          body: JSON.stringify({
            fullName,
            roleIds: selectedRoleIds,
            isActive,
          }),
        });
        setNotice(`Updated user '${editingUser.username}'.`);
      } else {
        await apiFetch("/users", {
          method: "POST",
          body: JSON.stringify({
            username,
            fullName,
            password,
            roleIds: selectedRoleIds,
            isActive,
          }),
        });
        setNotice(`Created user '${username}'.`);
      }
      resetForm();
      await loadAll();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to save user");
    }
  };

  const handleResetPassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resettingUser) return;
    setError(null);
    setNotice(null);

    if (newPassword.length < 6) {
      setError("The new password must contain at least 6 characters.");
      return;
    }
    if (newPassword !== confirmPassword) {
      setError("The password confirmation does not match.");
      return;
    }

    setResettingPassword(true);
    try {
      await apiFetch(`/users/${resettingUser.userId}/reset-password`, {
        method: "POST",
        body: JSON.stringify({ newPassword }),
      });
      setNotice(`Password reset for '${resettingUser.username}'.`);
      setResettingUser(null);
      setNewPassword("");
      setConfirmPassword("");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to reset password");
    } finally {
      setResettingPassword(false);
    }
  };

  return (
    <AppShell
      title="User Management"
      subtitle="Register system users, assign operational roles, and manage account status"
      requiredPermission="users.manage"
    >
      {error && (
        <div className="mb-4 p-3 rounded-lg bg-rose-50 border border-rose-200 text-sm text-rose-800">
          {error}
        </div>
      )}
      {notice && (
        <div className="mb-4 p-3 rounded-lg bg-emerald-50 border border-emerald-200 text-sm text-emerald-800">
          {notice}
        </div>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2">
          <Card title={`System Users (${users.length})`}>
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-left">
                <thead>
                  <tr className="border-b border-[#e8eee7] text-xs uppercase text-[#5a6f62]">
                    <th className="py-2 pr-3">Username</th>
                    <th className="py-2 px-3">Full Name</th>
                    <th className="py-2 px-3">Assigned Roles</th>
                    <th className="py-2 px-3">Status</th>
                    <th className="py-2 pl-3 text-right">Action</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f4ef]">
                  {users.map((u) => (
                    <tr key={u.userId}>
                      <td className="py-2.5 pr-3 font-mono font-semibold">
                        {u.username}
                      </td>
                      <td className="py-2.5 px-3">{u.fullName}</td>
                      <td className="py-2.5 px-3 text-xs">
                        {u.roles.join(", ")}
                      </td>
                      <td className="py-2.5 px-3">
                        <StatusBadge status={u.isActive ? "Active" : "Inactive"} />
                      </td>
                      <td className="py-2.5 pl-3 text-right space-x-2 whitespace-nowrap">
                        <button
                          onClick={() => {
                            setEditingUser(u);
                            setUsername(u.username);
                            setFullName(u.fullName);
                            setSelectedRoleIds(u.roleIds);
                            setIsActive(u.isActive);
                          }}
                          className="text-xs font-semibold text-sky-700 hover:underline cursor-pointer"
                        >
                          Edit
                        </button>
                        <button
                          onClick={() => {
                            setResettingUser(u);
                            setNewPassword("");
                            setConfirmPassword("");
                          }}
                          className="text-xs font-semibold text-amber-700 hover:underline cursor-pointer"
                        >
                          Reset Password
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Card>
        </div>

        <Card title={editingUser ? `Edit User: ${editingUser.username}` : "Create User"}>
          <form onSubmit={handleSubmit} className="space-y-4">
            {!editingUser && (
              <>
                <div>
                  <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                    Username
                  </label>
                  <input
                    required
                    value={username}
                    onChange={(e) => setUsername(e.target.value)}
                    className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                    Initial Password (min 6 chars)
                  </label>
                  <input
                    type="password"
                    required
                    minLength={6}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                  />
                </div>
              </>
            )}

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
                Assigned Roles
              </label>
              <div className="space-y-1.5 border border-[#dde5dc] rounded-lg p-3">
                {roles.map((r) => (
                  <label
                    key={r.roleId}
                    className="flex items-center gap-2 text-sm cursor-pointer"
                  >
                    <input
                      type="checkbox"
                      checked={selectedRoleIds.includes(r.roleId)}
                      onChange={() => toggleRole(r.roleId)}
                    />
                    <span>{r.roleName}</span>
                  </label>
                ))}
              </div>
            </div>

            <label className="flex items-center gap-2 text-sm cursor-pointer">
              <input
                type="checkbox"
                checked={isActive}
                onChange={(e) => setIsActive(e.target.checked)}
              />
              <span>Account Active</span>
            </label>

            <div className="flex gap-2">
              <button
                type="submit"
                className="flex-1 py-2 px-4 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] text-white text-sm font-semibold cursor-pointer"
              >
                {editingUser ? "Update User" : "Create User"}
              </button>
              {editingUser && (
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
      </div>

      {resettingUser && (
        <div className="mt-6 max-w-xl">
          <Card title={`Reset Password: ${resettingUser.username}`}>
            <form onSubmit={handleResetPassword} className="space-y-4">
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  New Password
                </label>
                <input
                  type="password"
                  required
                  minLength={6}
                  autoComplete="new-password"
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold uppercase text-[#42574a] mb-1">
                  Confirm New Password
                </label>
                <input
                  type="password"
                  required
                  minLength={6}
                  autoComplete="new-password"
                  value={confirmPassword}
                  onChange={(e) => setConfirmPassword(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-[#cad6ca] text-sm"
                />
              </div>
              <div className="flex gap-2">
                <button
                  type="submit"
                  disabled={resettingPassword}
                  className="py-2 px-4 rounded-lg bg-amber-700 hover:bg-amber-800 text-white text-sm font-semibold disabled:opacity-60 cursor-pointer"
                >
                  {resettingPassword ? "Resetting..." : "Reset Password"}
                </button>
                <button
                  type="button"
                  onClick={() => setResettingUser(null)}
                  className="py-2 px-4 rounded-lg border border-[#cad6ca] text-sm cursor-pointer"
                >
                  Cancel
                </button>
              </div>
            </form>
          </Card>
        </div>
      )}
    </AppShell>
  );
}
