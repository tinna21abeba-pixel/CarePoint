const VARIANT_CLASSES = {
  soft: "bg-sky-100 text-primary",
  primary: "bg-primary text-white",
  white: "bg-white text-navy shadow-sm border border-blue-50",
  neutral: "bg-slate-100 text-muted",
};

export default function Pill({ variant = "soft", className = "", children }) {
  return (
    <span
      className={`inline-flex items-center gap-2 rounded-full px-3.5 py-1.5 text-xs font-semibold ${VARIANT_CLASSES[variant] || VARIANT_CLASSES.soft} ${className}`}
    >
      {children}
    </span>
  );
}
