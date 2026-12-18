"use client";

import { useState } from "react";
import Image from "next/image";

const PLACEHOLDER = "/images/doctor-placeholder.png";

function normalizePhotoSrc(src) {
  const trimmed = typeof src === "string" ? src.trim() : "";
  if (!trimmed) return PLACEHOLDER;

  if (trimmed.startsWith("/") && !trimmed.startsWith("//")) {
    return trimmed;
  }

  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol === "http:" || parsed.protocol === "https:") {
      return parsed.href;
    }
  } catch {
    return PLACEHOLDER;
  }

  return PLACEHOLDER;
}

export default function DoctorPhoto({
  src,
  alt,
  sizes = "(max-width: 640px) 100vw, (max-width: 1024px) 50vw, 25vw",
  priority = false,
  className = "object-cover object-top",
  onImageError,
}) {
  const [failedSrc, setFailedSrc] = useState(null);
  const candidate = normalizePhotoSrc(src);
  const resolvedSrc = failedSrc === candidate ? PLACEHOLDER : candidate;

  if (resolvedSrc === PLACEHOLDER) {
    return (
      <Image
        src={PLACEHOLDER}
        alt={alt}
        fill
        priority={priority}
        sizes={sizes}
        className={className}
      />
    );
  }

  return (
    // Dynamic uploaded and external doctor photos render directly so Next's optimizer never blocks localhost or external image hosts.
    // eslint-disable-next-line @next/next/no-img-element
    <img
      src={resolvedSrc}
      alt={alt}
      onError={() => {
        setFailedSrc(candidate);
        onImageError?.(candidate);
      }}
      className={`absolute inset-0 h-full w-full ${className}`}
    />
  );
}
