"use client";

import { TextField } from "@/components/form/Field";
import Button from "@/components/ui/button/Button";
import { ChevronDownIcon } from "@/icons";
import type { Schemas } from "@/lib/api/client";
import { cn } from "@/utils";
import { useTranslations } from "next-intl";
import { useState, type ReactNode } from "react";

type Section = Schemas["ClassificationSectionDto"];
export type ClassificationClass = Schemas["ActivityDto"];

/** Lower-case without accents, so "restauracao" finds "Restauração". */
const fold = (s: string) => s.normalize("NFD").replace(/\p{M}/gu, "").toLowerCase();

type Division = Section["divisions"][number];

const classesIn = (groups: Division["groups"]) => groups.reduce((n, g) => n + g.classes.length, 0);
const countClasses = (sections: Section[]) =>
  sections.reduce((n, s) => n + s.divisions.reduce((m, d) => m + classesIn(d.groups), 0), 0);

/** Every class of the tree, in the decree's order. */
export const classesOf = (sections: Section[]) =>
  sections.flatMap((s) => s.divisions.flatMap((d) => d.groups.flatMap((g) => g.classes)));

/**
 * Keeps the classes that match every search term. A term may match the class or any heading above it,
 * so "56" lists the whole restaurant division and "comercio farmaceuticos" finds 4772.
 */
function filterTree(sections: Section[], terms: string[]): Section[] {
  if (terms.length === 0) return sections;
  const matches = (text: string) => terms.every((term) => text.includes(term));
  return sections
    .map((s) => {
      const sectionText = fold(`${s.code} ${s.name}`);
      const divisions = s.divisions
        .map((d) => {
          const divisionText = `${sectionText} ${fold(`${d.code} ${d.name}`)}`;
          const groups = d.groups
            .map((g) => {
              const groupText = `${divisionText} ${fold(`${g.code} ${g.name}`)}`;
              return { ...g, classes: g.classes.filter((c) => matches(`${groupText} ${fold(`${c.code} ${c.name}`)}`)) };
            })
            .filter((g) => g.classes.length > 0);
          return { ...d, groups };
        })
        .filter((d) => d.groups.length > 0);
      return { ...s, divisions };
    })
    .filter((s) => s.divisions.length > 0);
}

/** A section or division row: a toggle while browsing, a plain heading while a search shows everything. */
function HeadingRow({
  open,
  toggle,
  className,
  children,
}: {
  open: boolean;
  toggle?: () => void;
  className: string;
  children: ReactNode;
}) {
  if (!toggle) return <div className={cn("flex w-full items-center gap-3", className)}>{children}</div>;
  return (
    <button
      type="button"
      aria-expanded={open}
      onClick={toggle}
      className={cn("flex w-full items-center gap-3 text-start hover:bg-gray-50 dark:hover:bg-white/3", className)}
    >
      {children}
      <span aria-hidden="true" className={cn("shrink-0 text-gray-400 transition-transform", open && "rotate-180")}>
        <ChevronDownIcon />
      </span>
    </button>
  );
}

/**
 * The Classificação das Atividades Económicas de Timor-Leste as Decree-Law 83/2022 lists it: sections
 * (A), divisions (01), groups (011) and classes (0111). Sections and divisions fold open; a search
 * narrows the tree and opens every branch with a match.
 */
export function ClassificationTree({
  sections,
  onSelect,
  selectedId,
  renderActions,
  initiallyOpen = [],
  listClassName,
}: {
  sections: Section[];
  /** Makes each class row a button that picks the class. */
  onSelect?: (activity: ClassificationClass) => void;
  selectedId?: string;
  /** Extra content at the end of each class row, e.g. status badges and actions. */
  renderActions?: (activity: ClassificationClass) => ReactNode;
  /** Section and division codes to show open at first, e.g. those of the current choice. */
  initiallyOpen?: string[];
  listClassName?: string;
}) {
  const t = useTranslations("classification");
  const [query, setQuery] = useState("");
  const [open, setOpen] = useState(() => new Set(initiallyOpen));
  const terms = fold(query).split(/\s+/).filter(Boolean);
  const searching = terms.length > 0;
  const shown = filterTree(sections, terms);

  const isOpen = (code: string) => searching || open.has(code);
  const toggle = (code: string) =>
    searching
      ? undefined
      : () =>
          setOpen((prev) => {
            const next = new Set(prev);
            if (!next.delete(code)) next.add(code);
            return next;
          });

  return (
    <div>
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start">
        <TextField
          className="flex-1"
          type="search"
          label={t("search")}
          placeholder={t("searchPlaceholder")}
          maxLength={100}
          value={query}
          onChange={setQuery}
          hint={searching ? t("matches", { count: countClasses(shown) }) : t("hint")}
        />
        {!searching && (
          <div className="flex gap-2 sm:mt-7">
            <Button
              size="sm"
              variant="outline"
              onClick={() => setOpen(new Set(sections.flatMap((s) => [s.code, ...s.divisions.map((d) => d.code)])))}
            >
              {t("expandAll")}
            </Button>
            <Button size="sm" variant="ghost" onClick={() => setOpen(new Set())}>
              {t("collapseAll")}
            </Button>
          </div>
        )}
      </div>

      {shown.length === 0 ? (
        <p className="mt-4 rounded-xl border border-dashed border-gray-300 px-4 py-6 text-center text-sm text-gray-500 dark:border-gray-700">
          {t("noMatch")}
        </p>
      ) : (
        <ul
          className={cn(
            "mt-4 divide-y divide-gray-100 overflow-hidden rounded-xl border border-gray-200 dark:divide-gray-800 dark:border-gray-800",
            listClassName,
          )}
        >
          {shown.map((s) => (
            <li key={s.code}>
              <HeadingRow open={isOpen(s.code)} toggle={toggle(s.code)} className="px-3 py-3 sm:px-4">
                <span className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-brand-50 text-sm font-semibold text-brand-600 dark:bg-brand-500/15 dark:text-brand-400">
                  {s.code}
                </span>
                <span className="flex-1 text-sm font-semibold text-gray-800 dark:text-white/90">{s.name}</span>
                <span className="hidden shrink-0 text-theme-xs text-gray-500 sm:inline">
                  {t("classes", { count: countClasses([s]) })}
                </span>
              </HeadingRow>

              {isOpen(s.code) && (
                <ul className="border-t border-gray-100 bg-gray-50/60 dark:border-gray-800 dark:bg-white/2">
                  {s.divisions.map((d) => (
                    <li key={d.code} className="border-b border-gray-100 last:border-b-0 dark:border-gray-800">
                      <HeadingRow
                        open={isOpen(d.code)}
                        toggle={toggle(d.code)}
                        className="py-2.5 ps-6 pe-3 sm:ps-15 sm:pe-4"
                      >
                        <span className="w-7 shrink-0 font-mono text-theme-sm font-semibold text-gray-700 dark:text-gray-300">
                          {d.code}
                        </span>
                        <span className="flex-1 text-sm font-medium text-gray-800 dark:text-white/90">{d.name}</span>
                        <span className="hidden shrink-0 text-theme-xs text-gray-500 sm:inline">
                          {t("classes", { count: classesIn(d.groups) })}
                        </span>
                      </HeadingRow>

                      {isOpen(d.code) && (
                        <div className="bg-white pb-2 dark:bg-gray-900">
                          {d.groups.map((g) => (
                            <section key={g.code} aria-label={`${g.code} ${g.name}`}>
                              <h4 className="flex gap-3 pt-3 pb-1 ps-10 pe-3 text-theme-xs font-medium text-gray-500 uppercase sm:ps-25 sm:pe-4 dark:text-gray-400">
                                <span className="w-8 shrink-0 font-mono">{g.code}</span>
                                <span>{g.name}</span>
                              </h4>
                              <ul>
                                {g.classes.map((c) => (
                                  <ClassRow
                                    key={c.id}
                                    activity={c}
                                    selected={c.id === selectedId}
                                    onSelect={onSelect}
                                    actions={renderActions?.(c)}
                                    selectedLabel={t("selected")}
                                  />
                                ))}
                              </ul>
                            </section>
                          ))}
                        </div>
                      )}
                    </li>
                  ))}
                </ul>
              )}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

function ClassRow({
  activity: c,
  selected,
  onSelect,
  actions,
  selectedLabel,
}: {
  activity: ClassificationClass;
  selected: boolean;
  onSelect?: (activity: ClassificationClass) => void;
  actions?: ReactNode;
  selectedLabel: string;
}) {
  const label = (
    <>
      <span className="w-10 shrink-0 font-mono text-theme-sm text-gray-500 dark:text-gray-400">{c.code}</span>
      <span className={cn("min-w-0 flex-1 text-sm", c.isActive ? "text-gray-800 dark:text-white/90" : "text-gray-400 line-through")}>
        {c.name}
      </span>
    </>
  );
  const rowClass = "flex flex-wrap items-center gap-x-3 gap-y-2 py-2 ps-10 pe-3 sm:ps-25 sm:pe-4";

  if (onSelect) {
    return (
      <li>
        <button
          type="button"
          onClick={() => onSelect(c)}
          aria-pressed={selected}
          className={cn(
            rowClass,
            "w-full text-start",
            selected ? "bg-brand-50 dark:bg-brand-500/10" : "hover:bg-gray-50 dark:hover:bg-white/3",
          )}
        >
          {label}
          {selected && <span className="text-theme-xs font-medium text-brand-600 dark:text-brand-400">{selectedLabel}</span>}
        </button>
      </li>
    );
  }
  return (
    <li className={rowClass}>
      {label}
      {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
    </li>
  );
}
