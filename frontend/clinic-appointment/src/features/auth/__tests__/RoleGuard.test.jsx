import { beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";

const mockReplace = vi.fn();
const mockUseAuth = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: mockReplace }),
  usePathname: () => "/admin/doctors",
}));

vi.mock("../AuthProvider", () => ({
  useAuth: () => mockUseAuth(),
}));

import RoleGuard from "../RoleGuard";

describe("RoleGuard", () => {
  beforeEach(() => {
    mockReplace.mockReset();
    mockUseAuth.mockReset();
  });

  it("renders loading state while auth session is loading", () => {
    mockUseAuth.mockReturnValue({ user: null, role: null, loading: true });

    render(
      <RoleGuard allowedRoles={["Patient"]}>
        <div>Protected Content</div>
      </RoleGuard>
    );

    expect(screen.getByText(/Verifying your session/i)).toBeInTheDocument();
    expect(screen.queryByText("Protected Content")).not.toBeInTheDocument();
    expect(mockReplace).not.toHaveBeenCalled();
  });

  it("redirects unauthenticated users to /login?next=...", async () => {
    mockUseAuth.mockReturnValue({ user: null, role: null, loading: false });

    render(
      <RoleGuard allowedRoles={["Admin"]}>
        <div>Admin Secret</div>
      </RoleGuard>
    );

    expect(screen.queryByText("Admin Secret")).not.toBeInTheDocument();
    await waitFor(() => {
      expect(mockReplace).toHaveBeenCalledWith(
        "/login?next=%2Fadmin%2Fdoctors"
      );
    });
  });

  it("redirects users with the wrong role to /forbidden", async () => {
    mockUseAuth.mockReturnValue({
      user: { userId: "u1", fullName: "Patient One", role: "Patient" },
      role: "Patient",
      loading: false,
    });

    render(
      <RoleGuard allowedRoles={["Admin"]}>
        <div>Admin Secret</div>
      </RoleGuard>
    );

    expect(screen.queryByText("Admin Secret")).not.toBeInTheDocument();
    await waitFor(() => {
      expect(mockReplace).toHaveBeenCalledWith("/forbidden");
    });
  });

  it("renders children when user has an allowed role", () => {
    mockUseAuth.mockReturnValue({
      user: { userId: "u2", fullName: "Admin User", role: "Admin" },
      role: "Admin",
      loading: false,
    });

    render(
      <RoleGuard allowedRoles={["Admin"]}>
        <div>Admin Secret</div>
      </RoleGuard>
    );

    expect(screen.getByText("Admin Secret")).toBeInTheDocument();
    expect(mockReplace).not.toHaveBeenCalled();
  });
});
