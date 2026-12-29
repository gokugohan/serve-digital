"use client";

import { cn } from "@/utils";
import type { ReactNode } from "react";

export type Column<T> = {
  key: string;
  header: ReactNode;
  cell: (row: T) => ReactNode;
  className?: string;
  /** Hidden below this breakpoint to keep tables readable on small screens. */
  hideBelow?: "sm" | "md" | "lg";
};

const hideClass = { sm: "hidden sm:table-cell", md: "hidden md:table-cell", lg: "hidden lg:table-cell" };

/**
 * TailAdmin-styled table. When `onRowClick` is set, rows are clickable and the first
 * cell should contain a real link so keyboard and screen-reader users can open the row.
 */
export function DataTable<T>({
  columns,
  rows,
  rowKey,
  onRowClick,
  caption,
}: {
  columns: Column<T>[];
  rows: T[];
  rowKey: (row: T) => string;
  onRowClick?: (row: T) => void;
  caption: string;
}) {
  return (
    <div className="overflow-x-auto">
      <table className="min-w-full text-start">
        <caption className="sr-only">{caption}</caption>
        <thead>
          <tr className="border-b border-gray-800 bg-gray-100 dark:border-gray-700 dark:bg-white/3">
            {columns.map((c) => (
              <th
                key={c.key}
                scope="col"
                className={cn(
                  "label-mono px-5 py-3 text-start text-gray-500 dark:text-gray-400",
                  c.hideBelow && hideClass[c.hideBelow],
                  c.className,
                )}
              >
                {c.header}
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
          {rows.map((row) => (
            <tr
              key={rowKey(row)}
              onClick={onRowClick ? () => onRowClick(row) : undefined}
              className={cn(onRowClick && "cursor-pointer hover:bg-gray-50 dark:hover:bg-white/2")}
            >
              {columns.map((c) => (
                <td
                  key={c.key}
                  className={cn(
                    "px-5 py-3.5 text-theme-sm text-gray-600 dark:text-gray-400",
                    c.hideBelow && hideClass[c.hideBelow],
                    c.className,
                  )}
                >
                  {c.cell(row)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
