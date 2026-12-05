"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useAuth } from "@/components/AuthContext";

interface NavItem {
  label: string;
  href: string;
  permission?: string;
  section: string;
}

const NAV_ITEMS: NavItem[] = [
  { label: "Dashboard", href: "/", permission: "reports.view", section: "Overview" },
  { label: "Group List", href: "/groups", permission: "groups.view", section: "Groups" },
  { label: "Register Harvest", href: "/harvest/register", permission: "harvest.create", section: "Harvest" },
  { label: "Harvest History", href: "/harvest/history", permission: "harvest.view", section: "Harvest" },
  { label: "Pending Processing", href: "/processing/pending", permission: "processing.view", section: "Cleaning & Sorting" },
  { label: "Register Cleaning", href: "/processing/register", permission: "processing.create", section: "Cleaning & Sorting" },
  { label: "Processing History", href: "/processing/history", permission: "processing.view", section: "Cleaning & Sorting" },
  { label: "Rejection & Disposal", href: "/rejections", permission: "rejections.view", section: "Cleaning & Sorting" },
  { label: "Production Reports", href: "/reports", permission: "reports.view", section: "Analytics" },
  { label: "Group Comparison", href: "/reports/comparison", permission: "reports.view", section: "Analytics" },
  { label: "User Management", href: "/admin/users", permission: "users.manage", section: "Administration" },
  { label: "Roles & Permissions", href: "/admin/roles", permission: "roles.manage", section: "Administration" },
  { label: "Audit Logs", href: "/admin/audit-logs", permission: "audit.view", section: "Administration" },
];

export function AppShell({
  title,
  subtitle,
  requiredPermission,
  children,
}: {
  title: string;
  subtitle?: string;
  requiredPermission?: string;
  children: React.ReactNode;
}) {
  const { user, loading, logout, hasPermission } = useAuth();
  const router = useRouter();
  const pathname = usePathname();
  const [menuOpen, setMenuOpen] = useState(false);

  useEffect(() => {
    if (!loading && !user) {
      router.replace("/login");
    }
  }, [loading, user, router]);

  // Close the mobile drawer whenever the route changes.
  useEffect(() => {
    setMenuOpen(false);
  }, [pathname]);

  // While the mobile drawer is open: Escape closes it and the page
  // behind it does not scroll.
  useEffect(() => {
    if (!menuOpen) {
      return;
    }
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setMenuOpen(false);
      }
    };
    document.addEventListener("keydown", onKeyDown);
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    return () => {
      document.removeEventListener("keydown", onKeyDown);
      document.body.style.overflow = previousOverflow;
    };
  }, [menuOpen]);

  if (loading || !user) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-[#f5f7f3] text-[#1b4332]">
        <div className="text-sm font-medium">Loading Harvest Management System...</div>
      </div>
    );
  }

  const allowedNav = NAV_ITEMS.filter(
    (item) => !item.permission || hasPermission(item.permission)
  );
  const sections = Array.from(new Set(allowedNav.map((n) => n.section)));

  const authorized = !requiredPermission || hasPermission(requiredPermission);

  return (
    <div className="min-h-screen flex bg-[#f5f7f3] text-[#18221c]">
      {/* Dimmed overlay behind the mobile drawer. */}
      {menuOpen && (
        <button
          type="button"
          aria-label="Close navigation menu"
          onClick={() => setMenuOpen(false)}
          className="fixed inset-0 z-40 bg-black/50 md:hidden print:hidden cursor-pointer"
        />
      )}

      {/*
        Sidebar: a slide-in drawer below md (off-canvas until the menu
        button opens it), and the fixed sidebar exactly as before at
        md and above.
      */}
      <aside
        id="app-sidebar"
        className={`fixed inset-y-0 left-0 z-50 w-64 max-w-[85vw] shrink-0 bg-[#143326] text-[#edf4ef] flex flex-col print:hidden transform transition-transform duration-200 ease-in-out md:static md:max-w-none md:translate-x-0 ${
          menuOpen ? "translate-x-0 shadow-xl" : "-translate-x-full"
        }`}
      >
        <div className="px-5 py-5 border-b border-[#244d3b] flex items-start justify-between gap-3">
          <div className="min-w-0">
            <div className="text-xs uppercase tracking-widest text-[#95d5b2] font-semibold">
              Herb Production Ledger
            </div>
            <div className="text-base font-bold mt-1 leading-tight">
              Agricultural Harvest &amp; Processing
            </div>
          </div>
          <button
            type="button"
            aria-label="Close navigation menu"
            onClick={() => setMenuOpen(false)}
            className="md:hidden shrink-0 -mr-1 -mt-1 p-1.5 rounded-md text-[#d8e8de] hover:bg-[#1e4635] cursor-pointer"
          >
            <svg
              aria-hidden="true"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              className="h-5 w-5"
            >
              <path d="M6 6l12 12M18 6L6 18" />
            </svg>
          </button>
        </div>

        <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-5">
          {sections.map((section) => (
            <div key={section}>
              <div className="px-3 mb-1.5 text-[11px] font-semibold uppercase tracking-wider text-[#8ab89d]">
                {section}
              </div>
              <div className="space-y-1">
                {allowedNav
                  .filter((i) => i.section === section)
                  .map((item) => {
                    const active =
                      item.href === "/"
                        ? pathname === "/"
                        : pathname === item.href ||
                          pathname.startsWith(`${item.href}/`);
                    return (
                      <Link
                        key={item.href}
                        href={item.href}
                        onClick={() => setMenuOpen(false)}
                        className={`block px-3 py-2 rounded-lg text-sm font-medium transition ${
                          active
                            ? "bg-[#2d6a4f] text-white shadow-sm"
                            : "text-[#d8e8de] hover:bg-[#1e4635]"
                        }`}
                      >
                        {item.label}
                      </Link>
                    );
                  })}
              </div>
            </div>
          ))}
        </nav>

        <div className="p-4 border-t border-[#244d3b] bg-[#10291e]">
          <div className="text-sm font-semibold truncate">{user.fullName}</div>
          <div className="text-xs text-[#95d5b2] truncate mt-0.5">
            {user.roles.join(", ")}
          </div>
          <button
            onClick={() => {
              setMenuOpen(false);
              logout();
              router.replace("/login");
            }}
            className="mt-3 w-full py-1.5 px-3 rounded-md text-xs font-semibold bg-[#244d3b] hover:bg-[#2d6a4f] text-white transition cursor-pointer"
          >
            Sign Out
          </button>
        </div>
      </aside>

      <div className="flex-1 flex flex-col min-w-0">
        <header className="bg-white border-b border-[#dde5dc] px-4 py-3 sm:px-6 sm:py-4 flex items-center justify-between gap-4 print:border-b-2">
          <div className="flex items-center gap-3 min-w-0">
            <button
              type="button"
              aria-label="Open navigation menu"
              aria-expanded={menuOpen}
              aria-controls="app-sidebar"
              onClick={() => setMenuOpen(true)}
              className="md:hidden shrink-0 -ml-1 p-1.5 rounded-md text-[#143326] hover:bg-[#f0f5f1] cursor-pointer print:hidden"
            >
              <svg
                aria-hidden="true"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                strokeWidth="2"
                strokeLinecap="round"
                className="h-6 w-6"
              >
                <path d="M4 6h16M4 12h16M4 18h16" />
              </svg>
            </button>
            <div className="min-w-0">
              <h1 className="text-lg sm:text-xl font-bold text-[#143326]">{title}</h1>
              {subtitle && (
                <p className="text-sm text-[#52665a] mt-0.5">{subtitle}</p>
              )}
            </div>
          </div>
          <div className="text-right hidden sm:block print:hidden shrink-0">
            <div className="text-xs uppercase tracking-wider text-[#647a6c] font-semibold">
              Unit: Kilograms (KG)
            </div>
            <div className="text-xs text-[#52665a]">
              Group-level monitoring only
            </div>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6 max-w-7xl w-full mx-auto">
          {authorized ? (
            children
          ) : (
            <div className="bg-white border border-red-200 rounded-xl p-4 sm:p-6 text-center max-w-lg mx-auto mt-10">
              <h2 className="text-lg font-bold text-red-800">Access Restricted</h2>
              <p className="text-sm text-gray-600 mt-2">
                Your assigned role ({user.roles.join(", ")}) does not have permission
                to view this screen.
              </p>
            </div>
          )}
        </main>
      </div>
    </div>
  );
}
