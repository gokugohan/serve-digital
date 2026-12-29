import { ChevronDownIcon } from "@/icons";
import { cn } from "@/utils";
import { useId, type ReactNode } from "react";

// Controlled, labelled form fields in TailAdmin styling. Each field wires its label, hint
// and error to the control (htmlFor / aria-describedby / aria-invalid).

const controlBase =
  "w-full rounded-lg border bg-transparent text-sm text-gray-800 shadow-theme-xs placeholder:text-gray-400 focus:ring-3 focus:outline-hidden dark:bg-gray-900 dark:text-white/90 dark:placeholder:text-white/30 disabled:cursor-not-allowed disabled:opacity-60";
const controlOk =
  "border-gray-300 focus:border-brand-300 focus:ring-brand-500/15 dark:border-gray-700 dark:focus:border-brand-800";
const controlError = "border-error-500 focus:border-error-300 focus:ring-error-500/15 dark:border-error-500";

type FieldShellProps = {
  label: ReactNode;
  hint?: ReactNode;
  error?: string | null;
  optional?: boolean;
  optionalLabel?: string;
  className?: string;
  children: (ids: { id: string; describedBy?: string; invalid: boolean }) => ReactNode;
};

export function FieldShell({ label, hint, error, optional, optionalLabel = "optional", className, children }: FieldShellProps) {
  const id = useId();
  const hintId = hint ? `${id}-hint` : undefined;
  const errorId = error ? `${id}-error` : undefined;
  const describedBy = [hintId, errorId].filter(Boolean).join(" ") || undefined;

  return (
    <div className={className}>
      <label htmlFor={id} className="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400">
        {label}
        {optional && <span className="ms-1 font-normal text-gray-400">({optionalLabel})</span>}
      </label>
      {children({ id, describedBy, invalid: !!error })}
      {hint && !error && (
        <p id={hintId} className="mt-1.5 text-theme-xs text-gray-500 dark:text-gray-400">
          {hint}
        </p>
      )}
      {error && (
        <p id={errorId} className="mt-1.5 text-theme-xs text-error-500">
          {error}
        </p>
      )}
    </div>
  );
}

type Common = Omit<FieldShellProps, "children"> & { required?: boolean; disabled?: boolean; placeholder?: string };

export function TextField({
  value,
  onChange,
  type = "text",
  maxLength,
  autoComplete,
  inputMode,
  required,
  disabled,
  placeholder,
  ...shell
}: Common & {
  value: string;
  onChange: (value: string) => void;
  type?: "text" | "email" | "password" | "date" | "search";
  maxLength?: number;
  autoComplete?: string;
  inputMode?: "text" | "decimal" | "numeric";
}) {
  return (
    <FieldShell {...shell}>
      {({ id, describedBy, invalid }) => (
        <input
          id={id}
          type={type}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          maxLength={maxLength}
          autoComplete={autoComplete}
          inputMode={inputMode}
          required={required}
          disabled={disabled}
          placeholder={placeholder}
          aria-describedby={describedBy}
          aria-invalid={invalid || undefined}
          className={cn(controlBase, "h-11 px-4", invalid ? controlError : controlOk)}
        />
      )}
    </FieldShell>
  );
}

export function TextAreaField({
  value,
  onChange,
  rows = 3,
  maxLength,
  required,
  disabled,
  placeholder,
  ...shell
}: Common & { value: string; onChange: (value: string) => void; rows?: number; maxLength?: number }) {
  return (
    <FieldShell {...shell}>
      {({ id, describedBy, invalid }) => (
        <textarea
          id={id}
          rows={rows}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          maxLength={maxLength}
          required={required}
          disabled={disabled}
          placeholder={placeholder}
          aria-describedby={describedBy}
          aria-invalid={invalid || undefined}
          className={cn(controlBase, "px-4 py-2.5", invalid ? controlError : controlOk)}
        />
      )}
    </FieldShell>
  );
}

/** A select option; options sharing a `group` are shown together under that heading. */
export type Option = { value: string; label: string; group?: string };

/** Splits options into runs of the same group, keeping their order. */
function groupOptions(options: Option[]) {
  const groups: { group?: string; options: Option[] }[] = [];
  for (const o of options) {
    const last = groups.at(-1);
    if (last && last.group === o.group) last.options.push(o);
    else groups.push({ group: o.group, options: [o] });
  }
  return groups;
}

function OptionList({ options }: { options: Option[] }) {
  return options.map((o) => (
    <option key={o.value} value={o.value} className="dark:bg-gray-900">
      {o.label}
    </option>
  ));
}

export function SelectField({
  value,
  onChange,
  options,
  placeholder,
  required,
  disabled,
  ...shell
}: Common & { value: string; onChange: (value: string) => void; options: Option[] }) {
  return (
    <FieldShell {...shell}>
      {({ id, describedBy, invalid }) => (
        <div className="relative">
          <select
            id={id}
            value={value}
            onChange={(e) => onChange(e.target.value)}
            required={required}
            disabled={disabled}
            aria-describedby={describedBy}
            aria-invalid={invalid || undefined}
            className={cn(controlBase, "h-11 appearance-none ps-4 pe-10", invalid ? controlError : controlOk)}
          >
            {placeholder !== undefined && <option value="">{placeholder}</option>}
            {groupOptions(options).map((g, i) =>
              g.group === undefined ? (
                <OptionList key={i} options={g.options} />
              ) : (
                <optgroup key={i} label={g.group} className="dark:bg-gray-900">
                  <OptionList options={g.options} />
                </optgroup>
              ),
            )}
          </select>
          <span className="pointer-events-none absolute inset-e-3 top-1/2 -translate-y-1/2 text-gray-500 dark:text-gray-400">
            <ChevronDownIcon />
          </span>
        </div>
      )}
    </FieldShell>
  );
}

/** Radio cards: a labelled group of mutually exclusive choices. */
export function ChoiceGroup<T extends string>({
  legend,
  value,
  onChange,
  options,
  name,
}: {
  legend: ReactNode;
  value: T;
  onChange: (value: T) => void;
  options: { value: T; label: ReactNode; tone?: "default" | "danger"; disabled?: boolean }[];
  name: string;
}) {
  // Several applications can be open in tabs; a shared name would make their radio buttons one group
  const groupName = `${name}-${useId()}`;
  return (
    <fieldset>
      <legend className="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400">{legend}</legend>
      <div className="grid gap-2 sm:grid-cols-2">
        {options.map((o) => {
          const checked = value === o.value;
          return (
            <label
              key={o.value}
              className={cn(
                "flex cursor-pointer items-center gap-3 rounded-lg border px-4 py-3 text-sm transition",
                o.disabled && "cursor-not-allowed opacity-50",
                checked
                  ? o.tone === "danger"
                    ? "border-error-500 bg-error-50 text-error-700 dark:bg-error-500/10 dark:text-error-400"
                    : "border-brand-500 bg-brand-50 text-brand-700 dark:bg-brand-500/10 dark:text-brand-400"
                  : "border-gray-300 text-gray-700 hover:bg-gray-50 dark:border-gray-700 dark:text-gray-300 dark:hover:bg-white/3",
              )}
            >
              <input
                type="radio"
                name={groupName}
                value={o.value}
                checked={checked}
                disabled={o.disabled}
                onChange={() => onChange(o.value)}
                className="size-4 accent-brand-500"
              />
              {o.label}
            </label>
          );
        })}
      </div>
    </fieldset>
  );
}
