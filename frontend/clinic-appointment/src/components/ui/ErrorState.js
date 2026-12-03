"use client";

import Button from "./Button";

export default function ErrorState({
  title = "Unable to load data",
  message = "Something went wrong while fetching this information.",
  onRetry,
  retryLabel = "Try again",
  className = "",
}) {
  return (
    <div
      role="alert"
      className={`rounded-2xl border border-red-200 bg-red-50/70 px-6 py-8 text-center ${className}`}
    >
      <p className="text-base font-bold text-navy">{title}</p>
      {message && (
        <p className="mx-auto mt-1.5 max-w-md text-sm text-muted">{message}</p>
      )}
      {onRetry && (
        <div className="mt-4 flex justify-center">
          <Button variant="secondary" size="sm" onClick={onRetry}>
            {retryLabel}
          </Button>
        </div>
      )}
    </div>
  );
}
