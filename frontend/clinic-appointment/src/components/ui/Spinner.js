"use client";

import { Loader2 } from "lucide-react";

const SIZE_CLASSES = {
  sm: "h-4 w-4",
  md: "h-5 w-5",
  lg: "h-7 w-7",
};

export default function Spinner({
  size = "md",
  className = "",
  label = "Loading",
}) {
  return (
    <span role="status" className={`inline-flex items-center ${className}`}>
      <Loader2
        className={`animate-spin text-current ${SIZE_CLASSES[size] || SIZE_CLASSES.md}`}
        aria-hidden="true"
      />
      <span className="sr-only">{label}</span>
    </span>
  );
}
