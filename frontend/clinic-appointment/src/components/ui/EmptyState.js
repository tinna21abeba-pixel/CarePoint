export default function EmptyState({
  title,
  description,
  action,
  className = "",
}) {
  return (
    <div
      className={`rounded-2xl border border-dashed border-blue-200 bg-white/80 px-6 py-10 text-center ${className}`}
    >
      <p className="text-base font-bold text-navy">{title}</p>
      {description && (
        <p className="mx-auto mt-1.5 max-w-md text-sm text-muted">
          {description}
        </p>
      )}
      {action && <div className="mt-5 flex justify-center">{action}</div>}
    </div>
  );
}
