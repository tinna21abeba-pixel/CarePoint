export const APPOINTMENT_STATUS = {
  Confirmed: {
    label: "Confirmed",
    tone: "blue",
    badgeClass: "bg-blue-50 text-blue-700 ring-1 ring-inset ring-blue-200",
    dotClass: "bg-blue-600",
  },
  CheckedIn: {
    label: "Checked in",
    tone: "amber",
    badgeClass: "bg-amber-50 text-amber-700 ring-1 ring-inset ring-amber-200",
    dotClass: "bg-amber-500",
  },
  Completed: {
    label: "Completed",
    tone: "green",
    badgeClass: "bg-emerald-50 text-emerald-700 ring-1 ring-inset ring-emerald-200",
    dotClass: "bg-emerald-600",
  },
  Cancelled: {
    label: "Cancelled",
    tone: "red",
    badgeClass: "bg-red-50 text-red-700 ring-1 ring-inset ring-red-200",
    dotClass: "bg-red-500",
  },
  NoShow: {
    label: "No-show",
    tone: "gray",
    badgeClass: "bg-slate-100 text-slate-600 ring-1 ring-inset ring-slate-200",
    dotClass: "bg-slate-400",
  },
};

export const NOTIFICATION_STATUS = {
  Pending: {
    label: "Pending",
    tone: "amber",
    badgeClass: "bg-amber-50 text-amber-700 ring-1 ring-inset ring-amber-200",
    dotClass: "bg-amber-500",
  },
  Sent: {
    label: "Sent",
    tone: "green",
    badgeClass: "bg-emerald-50 text-emerald-700 ring-1 ring-inset ring-emerald-200",
    dotClass: "bg-emerald-600",
  },
  Failed: {
    label: "Failed",
    tone: "red",
    badgeClass: "bg-red-50 text-red-700 ring-1 ring-inset ring-red-200",
    dotClass: "bg-red-500",
  },
  Cancelled: {
    label: "Cancelled",
    tone: "gray",
    badgeClass: "bg-slate-100 text-slate-600 ring-1 ring-inset ring-slate-200",
    dotClass: "bg-slate-400",
  },
};

export function getStatusLabel(status) {
  return APPOINTMENT_STATUS[status]?.label || status || "Unknown";
}

export function getStatusMeta(status) {
  return (
    APPOINTMENT_STATUS[status] || {
      label: status || "Unknown",
      tone: "gray",
      badgeClass: "bg-slate-100 text-slate-600 ring-1 ring-inset ring-slate-200",
      dotClass: "bg-slate-400",
    }
  );
}
