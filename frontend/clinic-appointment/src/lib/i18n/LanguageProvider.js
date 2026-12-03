"use client";

import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useSyncExternalStore,
} from "react";
import { en } from "./en";
import { am } from "./am";

const COOKIE_NAME = "carepoint_lang";
const LANG_EVENT = "carepoint-lang-change";
const DICTIONARIES = { en, am };

const LanguageContext = createContext(null);

function readLangCookie() {
  if (typeof document === "undefined") return "en";
  const match = document.cookie
    .split("; ")
    .find((row) => row.startsWith(`${COOKIE_NAME}=`));
  const value = match ? decodeURIComponent(match.split("=")[1] || "") : "";
  return value === "am" ? "am" : "en";
}

function subscribeLangCookie(callback) {
  if (typeof window === "undefined") return () => {};
  window.addEventListener(LANG_EVENT, callback);
  return () => window.removeEventListener(LANG_EVENT, callback);
}

function getNested(obj, path) {
  return String(path)
    .split(".")
    .reduce((acc, key) => (acc && acc[key] !== undefined ? acc[key] : undefined), obj);
}

export function LanguageProvider({ children }) {
  const lang = useSyncExternalStore(
    subscribeLangCookie,
    readLangCookie,
    () => "en"
  );

  const setLang = useCallback((nextLang) => {
    const normalized = nextLang === "am" ? "am" : "en";
    if (typeof document !== "undefined") {
      document.cookie = `${COOKIE_NAME}=${normalized}; path=/; max-age=31536000; SameSite=Lax`;
      window.dispatchEvent(new Event(LANG_EVENT));
    }
  }, []);

  const t = useCallback(
    (key, vars) => {
      const dict = DICTIONARIES[lang] || en;
      let text = getNested(dict, key);
      if (text === undefined) {
        text = getNested(en, key);
      }
      if (typeof text !== "string") return key;

      if (!vars) return text;
      return text.replace(/\{\{(\w+)\}\}/g, (_, k) =>
        vars[k] !== undefined ? String(vars[k]) : ""
      );
    },
    [lang]
  );

  const value = useMemo(
    () => ({
      lang,
      setLang,
      t,
      dict: DICTIONARIES[lang] || en,
    }),
    [lang, setLang, t]
  );

  return (
    <LanguageContext.Provider value={value}>
      {children}
    </LanguageContext.Provider>
  );
}

export function useLanguage() {
  const ctx = useContext(LanguageContext);
  if (!ctx) {
    throw new Error("useLanguage must be used within a LanguageProvider");
  }
  return ctx;
}
