import { cn } from "@/utils";
import type { ButtonHTMLAttributes, ReactNode } from "react";

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  size?: "sm" | "md";
  variant?: "primary" | "outline" | "danger" | "ghost";
  startIcon?: ReactNode;
  endIcon?: ReactNode;
  loading?: boolean;
}

const sizeClasses = {
  sm: "h-9 px-3.5 text-theme-sm",
  md: "h-11 px-5 text-sm",
};

const variantClasses = {
  primary: "bg-brand-500 text-white shadow-theme-xs hover:bg-brand-600 disabled:bg-brand-300",
  outline:
    "bg-white text-gray-700 ring-1 ring-inset ring-gray-300 hover:bg-gray-50 dark:bg-gray-800 dark:text-gray-300 dark:ring-gray-700 dark:hover:bg-white/3",
  danger: "bg-error-500 text-white shadow-theme-xs hover:bg-error-600 disabled:bg-error-300",
  ghost: "text-gray-600 hover:bg-gray-100 dark:text-gray-400 dark:hover:bg-white/5",
};

const Button: React.FC<ButtonProps> = ({
  children,
  size = "md",
  variant = "primary",
  startIcon,
  endIcon,
  loading = false,
  disabled,
  className,
  type = "button",
  ...rest
}) => (
  <button
    type={type}
    disabled={disabled || loading}
    aria-busy={loading || undefined}
    className={cn(
      "inline-flex items-center justify-center gap-2 rounded-lg font-medium whitespace-nowrap transition focus-visible:ring-3 focus-visible:ring-brand-500/30 focus-visible:outline-hidden disabled:cursor-not-allowed disabled:opacity-60",
      sizeClasses[size],
      variantClasses[variant],
      className,
    )}
    {...rest}
  >
    {loading ? (
      <span
        aria-hidden="true"
        className="size-4 animate-spin rounded-full border-2 border-current border-t-transparent"
      />
    ) : (
      startIcon && <span className="flex items-center">{startIcon}</span>
    )}
    {children}
    {endIcon && <span className="flex items-center">{endIcon}</span>}
  </button>
);

export default Button;
