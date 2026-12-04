"use client";

import React, { useEffect, useState, useCallback } from "react";
import { AppShell } from "@/components/AppShell";
import { useAuth } from "@/components/AuthContext";
import { Card } from "@/components/Ui";
import { apiFetch } from "@/lib/api";
import type { PermissionDefinition, RoleItem } from "@/lib/types";

export default function RolesPermissionsPage() {
  const { refreshUser } = useAuth();
  const [roles, setRoles] = useState<RoleItem[]>([]);
  const [catalog, setCatalog] = useState<PermissionDefinition[]>([]);
  const [savingRoleId, setSavingRoleId] = useState<number | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    try {
      const [rList, pList] = await Promise.all([
        apiFetch<RoleItem[]>("/roles"),
        apiFetch<PermissionDefinition[]>("/roles/permissions"),
      ]);
      setRoles(rList);
      setCatalog(pList);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Failed to load role permissions"
      );
    }
  }, []);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  const togglePermission = (roleId: number, permKey: string) => {
    setRoles((prev) =>
      prev.map((r) => {
        if (r.roleId !== roleId) return r;
        const has = r.permissions.includes(permKey);
        return {
          ...r,
          permissions: has
            ? r.permissions.filter((p) => p !== permKey)
            : [...r.permissions, permKey],
        };
      })
    );
  };

  const saveRole = async (role: RoleItem) => {
    setError(null);
    setNotice(null);
    setSavingRoleId(role.roleId);
    try {
      await apiFetch(`/roles/${role.roleId}/permissions`, {
        method: "PUT",
        body: JSON.stringify({ permissions: role.permissions }),
      });
      setNotice(`Saved permissions for '${role.roleName}'.`);
      await refreshUser();
      await loadData();
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Failed to update permissions"
      );
    } finally {
      setSavingRoleId(null);
    }
  };

  return (
    <AppShell
      title="Role &amp; Permission Management"
      subtitle="Configure role access permissions dynamically across the system"
      requiredPermission="roles.manage"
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

      <div className="space-y-5">
        {roles.map((role) => (
          <Card
            key={role.roleId}
            title={`${role.roleName} (${role.assignedUserCount} user${
              role.assignedUserCount === 1 ? "" : "s"
            })`}
            action={
              <button
                onClick={() => saveRole(role)}
                disabled={savingRoleId === role.roleId}
                className="px-4 py-1.5 rounded-lg bg-[#1b4332] hover:bg-[#2d6a4f] text-white text-xs font-semibold cursor-pointer"
              >
                {savingRoleId === role.roleId
                  ? "Saving..."
                  : "Save Permissions"}
              </button>
            }
          >
            <p className="text-xs text-[#52665a] mb-3">{role.description}</p>
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2.5">
              {catalog.map((perm) => (
                <label
                  key={perm.key}
                  className="flex items-start gap-2.5 p-2.5 rounded-lg border border-[#e3eae2] hover:bg-[#f8faf7] cursor-pointer text-xs"
                >
                  <input
                    type="checkbox"
                    checked={role.permissions.includes(perm.key)}
                    onChange={() => togglePermission(role.roleId, perm.key)}
                    className="mt-0.5"
                  />
                  <div>
                    <div className="font-semibold text-[#143326]">
                      {perm.label}
                    </div>
                    <div className="text-[#647a6c]">{perm.description}</div>
                  </div>
                </label>
              ))}
            </div>
          </Card>
        ))}
      </div>
    </AppShell>
  );
}
