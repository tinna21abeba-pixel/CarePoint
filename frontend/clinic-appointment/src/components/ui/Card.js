const PADDING_CLASSES = {
  none: "",
  sm: "p-4",
  md: "p-6",
  lg: "p-8",
};

export default function Card({
  padding = "md",
  hover = false,
  className = "",
  children,
}) {
  return (
    <div
      className={`rounded-2xl border border-blue-100/70 bg-white/95 shadow-card ${PADDING_CLASSES[padding] || PADDING_CLASSES.md} ${
        hover ? "transition-transform duration-150 hover:-translate-y-0.5" : ""
      } ${className}`}
    >
      {children}
    </div>
  );
}
