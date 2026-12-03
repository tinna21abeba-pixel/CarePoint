"use client";

import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useState,
} from "react";
import { X } from "lucide-react";

const ToastContext = createContext(null);

const TONE_CLASSES = {
  success: "border-emerald-200 bg-white text-navy",
  error: "border-red-200 bg-white text-navy",
  info: "border-blue-200 bg-white text-navy",
};

const DOT_CLASSES = {
  success: "bg-emerald-500",
  error: "bg-danger",
  info: "bg-primary",
};

export function ToastProvider({ children }) {
  const [toasts, setToasts] = useState([]);

  const dismiss = useCallback((id) => {
    setToasts((prev) => prev.filter((item) => item.id !== id));
  }, []);

  const pushToast = useCallback(
    ({ type = "info", title, message, duration = 4500 }) => {
      const id = `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`;
      setToasts((prev) => [...prev, { id, type, title, message }]);

      if (duration > 0) {
        setTimeout(() => {
          dismiss(id);
        }, duration);
      }
      return id;
    },
    [dismiss]
  );

  const api = useMemo(
    () => ({
      push: pushToast,
      dismiss,
      success: (message, title = "Success") =>
        pushToast({ type: "success", title, message }),
      error: (message, title = "Error") =>
        pushToast({ type: "error", title, message }),
      info: (message, title = "Notice") =>
        pushToast({ type: "info", title, message }),
    }),
    [pushToast, dismiss]
  );

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div
        aria-live="polite"
        aria-atomic="true"
        className="pointer-events-none fixed right-4 bottom-4 z-50 flex w-full max-w-sm flex-col gap-2.5"
      >
        {toasts.map((item) => (
          <div
            key={item.id}
            role="status"
            className={`pointer-events-auto flex items-start gap-3 rounded-2xl border p-4 shadow-card ${TONE_CLASSES[item.type] || TONE_CLASSES.info}`}
          >
            <span
              className={`mt-1.5 h-2.5 w-2.5 shrink-0 rounded-full ${DOT_CLASSES[item.type] || DOT_CLASSES.info}`}
              aria-hidden="true"
            />
            <div className="min-w-0 flex-1">
              {item.title && (
                <p className="text-sm font-bold text-navy">{item.title}</p>
              )}
              {item.message && (
                <p className="mt-0.5 text-xs text-muted">{item.message}</p>
              )}
            </div>
            <button
              type="button"
              onClick={() => dismiss(item.id)}
              aria-label="Dismiss notification"
              className="rounded-full p-1 text-muted hover:bg-sky-50 hover:text-navy cursor-pointer"
            >
              <X className="h-3.5 w-3.5" aria-hidden="true" />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast() {
  const ctx = useContext(ToastContext);
  if (!ctx) {
    throw new Error("useToast must be used within a ToastProvider");
  }
  return ctx;
}
