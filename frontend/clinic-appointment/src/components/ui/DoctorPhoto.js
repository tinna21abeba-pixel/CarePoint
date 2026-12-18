"use client";

import { useState } from "react";
import Image from "next/image";

const PLACEHOLDER = "/images/doctor-placeholder.png";

export default function DoctorPhoto({
  src,
  alt,
  sizes = "(max-width: 640px) 100vw, (max-width: 1024px) 50vw, 25vw",
  priority = false,
  className = "object-cover object-top",
}) {
  const [failedSrc, setFailedSrc] = useState(null);
  const candidate = src && src.trim() ? src.trim() : PLACEHOLDER;
  const resolvedSrc = failedSrc === candidate ? PLACEHOLDER : candidate;

  return (
    <Image
      src={resolvedSrc}
      alt={alt}
      fill
      priority={priority}
      sizes={sizes}
      unoptimized={resolvedSrc !== PLACEHOLDER}
      onError={() => {
        if (resolvedSrc !== PLACEHOLDER) {
          setFailedSrc(candidate);
        }
      }}
      className={className}
    />
  );
}
