export default function Skeleton({ className = "h-5 w-full" }) {
  return (
    <div
      aria-hidden="true"
      className={`animate-pulse rounded-xl bg-sky-100/90 ${className}`}
    />
  );
}
