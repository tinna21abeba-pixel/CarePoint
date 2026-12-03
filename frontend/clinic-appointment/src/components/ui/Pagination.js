"use client";

import { ChevronLeft, ChevronRight } from "lucide-react";
import Button from "./Button";

export default function Pagination({
  page,
  pageSize,
  totalCount,
  onPageChange,
  className = "",
}) {
  const totalPages = Math.max(1, Math.ceil(totalCount / Math.max(1, pageSize)));
  const canPrev = page > 1;
  const canNext = page < totalPages;

  return (
    <nav
      aria-label="Pagination"
      className={`flex flex-wrap items-center justify-between gap-3 text-sm text-muted ${className}`}
    >
      <p>
        Page <span className="font-semibold text-navy">{page}</span> of{" "}
        <span className="font-semibold text-navy">{totalPages}</span>{" "}
        <span className="text-xs">({totalCount} total)</span>
      </p>
      <div className="flex items-center gap-2">
        <Button
          variant="secondary"
          size="sm"
          disabled={!canPrev}
          onClick={() => onPageChange(page - 1)}
          aria-label="Previous page"
        >
          <span className="inline-flex items-center gap-1">
            <ChevronLeft className="h-4 w-4" aria-hidden="true" />
            <span>Previous</span>
          </span>
        </Button>
        <Button
          variant="secondary"
          size="sm"
          disabled={!canNext}
          onClick={() => onPageChange(page + 1)}
          aria-label="Next page"
        >
          <span className="inline-flex items-center gap-1">
            <span>Next</span>
            <ChevronRight className="h-4 w-4" aria-hidden="true" />
          </span>
        </Button>
      </div>
    </nav>
  );
}
