"use client";

import Link from "next/link";
import { ArrowRight } from "lucide-react";
import Spinner from "./Spinner";

const VARIANT_CLASSES = {
  primary:
    "bg-primary text-white hover:bg-bright shadow-[0_8px_20px_rgba(21,101,216,0.26)] active:translate-y-px",
  secondary:
    "bg-white text-navy border border-blue-100 hover:bg-sky-50 shadow-sm",
  ghost: "bg-transparent text-navy hover:bg-sky-50",
  danger: "bg-danger text-white hover:bg-red-600 shadow-sm",
};

const SIZE_CLASSES = {
  sm: "px-4 py-1.5 text-xs gap-1.5",
  md: "px-5 py-2.5 text-sm gap-2",
  lg: "px-7 py-3.5 text-base gap-2.5",
};

export default function Button({
  variant = "primary",
  size = "md",
  rightArrow = false,
  loading = false,
  href,
  className = "",
  disabled = false,
  type = "button",
  children,
  ...props
}) {
  const isDisabled = disabled || loading;
  const baseClasses =
    "inline-flex items-center justify-center rounded-full font-semibold transition-all duration-150 select-none disabled:opacity-55 disabled:pointer-events-none cursor-pointer";
  const classes = `${baseClasses} ${VARIANT_CLASSES[variant] || VARIANT_CLASSES.primary} ${SIZE_CLASSES[size] || SIZE_CLASSES.md} ${className}`;

  const content = (
    <>
      {loading && <Spinner size="sm" label="Submitting" />}
      <span>{children}</span>
      {rightArrow && !loading && (
        <ArrowRight className="h-4 w-4 shrink-0" aria-hidden="true" />
      )}
    </>
  );

  if (href && !isDisabled) {
    return (
      <Link href={href} className={classes} {...props}>
        {content}
      </Link>
    );
  }

  return (
    <button
      type={type}
      disabled={isDisabled}
      aria-busy={loading || undefined}
      className={classes}
      {...props}
    >
      {content}
    </button>
  );
}
