"use client";

import { LoadingBlock } from "@/components/common/Page";
import { useWorkspace } from "@/context/WorkspaceContext";
import dynamic from "next/dynamic";
import {
  Activity,
  Suspense,
  useEffect,
  useLayoutEffect,
  useRef,
  type ComponentType,
} from "react";

const loading = () => <LoadingBlock rows={6} />;

type RecordPage = ComponentType<{ params: Promise<{ id: string }> }>;

/**
 * The screens that can stay open in a tab. Next.js unmounts a page when the address changes, which would
 * lose a half-completed form, so the workspace renders these itself. A route missing here still works, but
 * its page starts afresh each time its tab is opened.
 */
const SCREENS: Record<string, ComponentType> = {
  "/": dynamic(() => import("@/app/[locale]/(admin)/page"), { loading }),
  "/names": dynamic(() => import("@/app/[locale]/(admin)/names/page"), {
    loading,
  }),
  "/applications": dynamic(
    () => import("@/app/[locale]/(admin)/applications/page"),
    { loading },
  ),
  "/applications/new": dynamic(
    () => import("@/app/[locale]/(admin)/applications/new/page"),
    { loading },
  ),
  "/register": dynamic(() => import("@/app/[locale]/(admin)/register/page"), {
    loading,
  }),
  "/documents": dynamic(() => import("@/app/[locale]/(admin)/documents/page"), {
    loading,
  }),
  "/reports": dynamic(() => import("@/app/[locale]/(admin)/reports/page"), {
    loading,
  }),
  "/notifications": dynamic(
    () => import("@/app/[locale]/(admin)/notifications/page"),
    { loading },
  ),
  "/activities": dynamic(
    () => import("@/app/[locale]/(admin)/activities/page"),
    { loading },
  ),
  "/configuration": dynamic(
    () => import("@/app/[locale]/(admin)/configuration/page"),
    { loading },
  ),
};

const RECORD_SCREENS: { pattern: RegExp; Page: RecordPage }[] = [
  {
    pattern: /^\/applications\/([^/]+)$/,
    Page: dynamic(
      () => import("@/app/[locale]/(admin)/applications/[id]/page"),
      { loading },
    ),
  },
  {
    pattern: /^\/applications\/([^/]+)\/edit$/,
    Page: dynamic(
      () => import("@/app/[locale]/(admin)/applications/[id]/edit/page"),
      { loading },
    ),
  },
  {
    pattern: /^\/register\/([^/]+)$/,
    Page: dynamic(() => import("@/app/[locale]/(admin)/register/[id]/page"), {
      loading,
    }),
  },
];

// Pages read `params` with use(), which needs the same promise on every render
const paramsById = new Map<string, Promise<{ id: string }>>();
function paramsFor(id: string) {
  let params = paramsById.get(id);
  if (!params) paramsById.set(id, (params = Promise.resolve({ id })));
  return params;
}

function isScreen(path: string) {
  return path in SCREENS || RECORD_SCREENS.some((s) => s.pattern.test(path));
}

function Screen({ path }: { path: string }) {
  const Page = SCREENS[path];
  if (Page) return <Page />;
  for (const { pattern, Page: Record } of RECORD_SCREENS) {
    const id = pattern.exec(path)?.[1];
    if (id) return <Record params={paramsFor(id)} />;
  }
  return null;
}

/** Shows the current tab's screen and keeps the others as they were left, with their effects paused. */
export default function WorkspacePages({
  children,
}: {
  children: React.ReactNode;
}) {
  const { tabs, activeKey } = useWorkspace();
  const active = tabs.find((t) => t.key === activeKey);
  useTabScroll(activeKey, active?.path);

  return (
    <>
      {tabs
        .filter((t) => isScreen(t.path))
        .map((t) => (
          <Activity
            key={t.key}
            mode={t.key === activeKey ? "visible" : "hidden"}
          >
            <Suspense fallback={loading()}>
              <Screen path={t.path} />
            </Suspense>
          </Activity>
        ))}
      {active && !isScreen(active.path) && children}
    </>
  );
}

/** All tabs scroll the same window, so each tab's position is put back when it is shown again. */
function useTabScroll(activeKey: string, path: string | undefined) {
  const positions = useRef(new Map<string, number>());
  const shown = useRef({ key: activeKey, path });

  useEffect(() => {
    const remember = () =>
      positions.current.set(shown.current.key, window.scrollY);
    window.addEventListener("scroll", remember, { passive: true });
    return () => window.removeEventListener("scroll", remember);
  }, []);

  useLayoutEffect(() => {
    const previous = shown.current;
    if (previous.key === activeKey && previous.path === path) return;
    shown.current = { key: activeKey, path };
    window.scrollTo(
      0,
      previous.key === activeKey ? 0 : (positions.current.get(activeKey) ?? 0),
    );
  }, [activeKey, path]);
}
