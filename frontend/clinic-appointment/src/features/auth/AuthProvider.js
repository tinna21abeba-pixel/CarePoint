"use client";

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import { useQueryClient } from "@tanstack/react-query";
import { setUnauthorizedHandler } from "@/lib/api";
import {
  getMe,
  login as apiLogin,
  logout as apiLogout,
  registerPatient as apiRegisterPatient,
} from "@/lib/api/auth";
import { getMyProfile } from "@/lib/api/patients";
import { getMyDailyAgenda } from "@/lib/api/schedules";

const AuthContext = createContext(null);

const ROLE_HOME = {
  Patient: "/patient",
  Doctor: "/doctor",
  Receptionist: "/reception",
  Admin: "/admin",
};

export function getRoleHomeRoute(role) {
  return ROLE_HOME[role] || "/";
}

export function getRoleProfileRoute(role) {
  switch (role) {
    case "Patient":
      return "/patient/profile";
    case "Doctor":
      return "/doctor/profile";
    case "Receptionist":
      return "/reception";
    case "Admin":
      return "/admin";
    default:
      return "/login";
  }
}

export function isNextPathForRole(nextPath, role) {
  if (!nextPath || typeof nextPath !== "string") return false;
  if (!nextPath.startsWith("/") || nextPath.startsWith("//")) return false;
  const prefix = ROLE_HOME[role];
  if (!prefix) return false;
  const pathnameOnly = nextPath.split("?")[0];
  return pathnameOnly === prefix || pathnameOnly.startsWith(`${prefix}/`);
}

export function resolvePostLoginDestination(role, nextPath) {
  if (isNextPathForRole(nextPath, role)) {
    return nextPath;
  }
  return getRoleHomeRoute(role);
}

export function AuthProvider({ children }) {
  const queryClient = useQueryClient();
  const [user, setUser] = useState(null);
  const [patientId, setPatientId] = useState(null);
  const [doctorId, setDoctorId] = useState(null);
  const [loading, setLoading] = useState(true);

  const clearAuthState = useCallback(() => {
    setUser(null);
    setPatientId(null);
    setDoctorId(null);
  }, []);

  const loadRoleExtras = useCallback(async (me, knownPatientId = null) => {
    if (!me) {
      setPatientId(null);
      setDoctorId(null);
      return { patientId: null, doctorId: null };
    }

    if (me.role === "Patient") {
      if (knownPatientId) {
        setPatientId(knownPatientId);
        setDoctorId(null);
        return { patientId: knownPatientId, doctorId: null };
      }
      try {
        const profile = await getMyProfile();
        setPatientId(profile?.patientId || null);
        setDoctorId(null);
        return { patientId: profile?.patientId || null, doctorId: null };
      } catch {
        setPatientId(null);
        setDoctorId(null);
        return { patientId: null, doctorId: null };
      }
    }

    if (me.role === "Doctor") {
      try {
        const agenda = await getMyDailyAgenda();
        setDoctorId(agenda?.doctorId || null);
        setPatientId(null);
        return { patientId: null, doctorId: agenda?.doctorId || null };
      } catch {
        setDoctorId(null);
        setPatientId(null);
        return { patientId: null, doctorId: null };
      }
    }

    setPatientId(null);
    setDoctorId(null);
    return { patientId: null, doctorId: null };
  }, []);

  const syncFromAuthResponse = useCallback(
    async (authRes) => {
      let currentUser = {
        userId: authRes.userId,
        fullName: authRes.fullName,
        email: authRes.email,
        phoneNumber: null,
        role: authRes.role,
        isActive: true,
      };
      try {
        currentUser = await getMe();
      } catch {
      }
      setUser(currentUser);
      const extras = await loadRoleExtras(currentUser, authRes.patientId);
      setLoading(false);
      queryClient.invalidateQueries();
      return {
        user: currentUser,
        role: currentUser.role,
        patientId: extras.patientId,
        doctorId: extras.doctorId,
        authResponse: authRes,
      };
    },
    [loadRoleExtras, queryClient]
  );

  const refreshAuth = useCallback(async () => {
    setLoading(true);
    try {
      const me = await getMe();
      setUser(me);
      await loadRoleExtras(me);
      return me;
    } catch {
      clearAuthState();
      return null;
    } finally {
      setLoading(false);
    }
  }, [clearAuthState, loadRoleExtras]);

  useEffect(() => {
    let active = true;
    setUnauthorizedHandler(clearAuthState);

    (async () => {
      try {
        const me = await getMe();
        if (!active) return;
        setUser(me);
        await loadRoleExtras(me);
      } catch {
        if (!active) return;
        clearAuthState();
      } finally {
        if (active) setLoading(false);
      }
    })();

    return () => {
      active = false;
      setUnauthorizedHandler(null);
    };
  }, [clearAuthState, loadRoleExtras]);

  const login = useCallback(
    async (payload) => {
      const authRes = await apiLogin(payload);
      return syncFromAuthResponse(authRes);
    },
    [syncFromAuthResponse]
  );

  const register = useCallback(
    async (payload) => {
      const authRes = await apiRegisterPatient(payload);
      return syncFromAuthResponse(authRes);
    },
    [syncFromAuthResponse]
  );

  const logout = useCallback(async () => {
    try {
      await apiLogout();
    } finally {
      clearAuthState();
      queryClient.clear();
    }
  }, [clearAuthState, queryClient]);

  const value = useMemo(
    () => ({
      user,
      role: user?.role || null,
      patientId,
      doctorId,
      loading,
      login,
      register,
      logout,
      refreshAuth,
    }),
    [user, patientId, doctorId, loading, login, register, logout, refreshAuth]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error("useAuth must be used within an AuthProvider");
  }
  return ctx;
}
