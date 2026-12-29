"use client";

import { usePathname, useRouter } from "@/i18n/navigation";
import { STAGE_QUEUES } from "@/lib/domain";
import { useSearchParams } from "next/navigation";
import { createContext, useContext, useState } from "react";

export type WorkspaceTab = {
  /** What the tab is for; opening the same screen or record again returns to its tab. */
  key: string;
  path: string;
  /** Last address shown in the tab, including list filters, so returning restores them. */
  href: string;
};

type WorkspaceContextType = {
  tabs: WorkspaceTab[];
  activeKey: string;
  closeTab: (key: string) => void;
  /** Finishes with the current tab and continues at `href`, e.g. once a form has been saved. */
  leaveTab: (href: string) => void;
  /** The address a menu item should open: where its tab was left, or the item's own path. */
  hrefFor: (path: string) => string;
};

export const HOME_KEY = "/";

/**
 * One tab per menu item and per record. Workflow queues share the applications page but are separate
 * menu items, so each has its own tab; a record's edit form stays in the record's tab.
 */
export function tabKeyOf(path: string, query: URLSearchParams): string {
  const queue = query.get("tab");
  if (path === "/applications" && queue && queue in STAGE_QUEUES)
    return `${path}?tab=${queue}`;
  return path.replace(/^(\/applications\/[^/]+)\/edit$/, "$1");
}

const WorkspaceContext = createContext<WorkspaceContextType | undefined>(
  undefined,
);

export function useWorkspace() {
  const context = useContext(WorkspaceContext);
  if (!context)
    throw new Error("useWorkspace must be used within a WorkspaceProvider");
  return context;
}

/** Tracks the screens the user has open. Mounted inside the signed-in layout, so signing out closes them all. */
export function WorkspaceProvider({ children }: { children: React.ReactNode }) {
  const path = usePathname();
  const params = useSearchParams();
  const router = useRouter();
  const [tabs, setTabs] = useState<WorkspaceTab[]>([]);
  const [closing, setClosing] = useState<string | null>(null);

  const activeKey = tabKeyOf(path, params);
  const query = params.toString();
  const href = query ? `${path}?${query}` : path;

  // Follow the address bar: open a tab for a new screen, or remember where an open one now is
  const current = tabs.find((t) => t.key === activeKey);
  if (!current) setTabs([...tabs, { key: activeKey, path, href }]);
  else if (current.href !== href)
    setTabs(tabs.map((t) => (t === current ? { ...t, path, href } : t)));

  // The current tab is only removed once navigation has left it; otherwise it would reopen at once
  if (closing !== null && closing !== activeKey) {
    setClosing(null);
    setTabs((list) => list.filter((t) => t.key !== closing));
  }

  const leaveTab = (to: string) => {
    setClosing(activeKey);
    router.push(to);
  };

  const closeTab = (key: string) => {
    if (key !== activeKey) {
      setTabs((list) => list.filter((t) => t.key !== key));
      return;
    }
    const index = tabs.findIndex((t) => t.key === key);
    leaveTab((tabs[index - 1] ?? tabs[index + 1])?.href ?? HOME_KEY);
  };

  const hrefFor = (itemPath: string) => {
    const [itemRoute = "", itemQuery] = itemPath.split("?");
    const key = tabKeyOf(itemRoute, new URLSearchParams(itemQuery));
    return tabs.find((t) => t.key === key)?.href ?? itemPath;
  };

  return (
    <WorkspaceContext.Provider
      value={{ tabs, activeKey, closeTab, leaveTab, hrefFor }}
    >
      {children}
    </WorkspaceContext.Provider>
  );
}
