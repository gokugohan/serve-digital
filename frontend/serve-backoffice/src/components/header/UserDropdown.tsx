"use client";

import { ChevronDownIcon } from "@/icons";
import { useAuth } from "@/lib/auth";
import { initials } from "@/lib/format";
import { useTranslations } from "next-intl";
import { useState } from "react";
import { Dropdown } from "../ui/dropdown/Dropdown";

export default function UserDropdown() {
  const t = useTranslations("auth");
  const tRoles = useTranslations("roles");
  const { user, signOut } = useAuth();
  const [isOpen, setIsOpen] = useState(false);

  if (!user) return null;
  const roleLabels = user.roles.map((r) => (tRoles.has(r) ? tRoles(r) : r)).join(", ");

  return (
    <div className="relative">
      <button
        type="button"
        onClick={() => setIsOpen((o) => !o)}
        aria-expanded={isOpen}
        aria-haspopup="menu"
        className="dropdown-toggle flex items-center gap-3 text-gray-700 dark:text-gray-400"
      >
        <span
          aria-hidden="true"
          className="flex size-11 items-center justify-center rounded-full bg-brand-50 text-sm font-semibold text-brand-600 dark:bg-brand-500/15 dark:text-brand-400"
        >
          {initials(user.displayName)}
        </span>
        <span className="hidden text-start sm:block">
          <span className="block text-theme-sm font-medium">{user.displayName}</span>
          <span className="block text-theme-xs text-gray-500 dark:text-gray-400">{roleLabels}</span>
        </span>
        <ChevronDownIcon
          aria-hidden="true"
          className={`size-5 text-gray-500 transition-transform duration-200 dark:text-gray-400 ${isOpen ? "rotate-180" : ""}`}
        />
      </button>

      <Dropdown
        isOpen={isOpen}
        onClose={() => setIsOpen(false)}
        className="absolute mt-4 flex w-65 flex-col rounded-2xl border border-gray-200 bg-white p-3 shadow-theme-lg ltr:right-0 rtl:left-0 dark:border-gray-800 dark:bg-gray-dark"
      >
        <div className="border-b border-gray-200 px-1 pb-3 dark:border-gray-800">
          <span className="block text-theme-sm font-medium text-gray-700 dark:text-gray-300">{user.displayName}</span>
          <span className="mt-0.5 block text-theme-xs text-gray-500 dark:text-gray-400">{user.email}</span>
          <span className="mt-1 block text-theme-xs text-gray-500 dark:text-gray-400">{roleLabels}</span>
        </div>
        <button
          type="button"
          onClick={() => {
            setIsOpen(false);
            void signOut();
          }}
          className="mt-3 flex items-center justify-center rounded-lg border border-gray-200 px-3 py-2 text-theme-sm font-medium text-gray-700 hover:bg-gray-100 dark:border-gray-800 dark:text-gray-400 dark:hover:bg-white/5"
        >
          {t("signOut")}
        </button>
      </Dropdown>
    </div>
  );
}
