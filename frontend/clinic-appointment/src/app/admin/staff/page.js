"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Plus } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import Pill from "@/components/ui/Pill";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Modal from "@/components/ui/Modal";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { useToast } from "@/components/ui/Toast";
import { useAuth } from "@/features/auth/AuthProvider";
import {
  createStaffAccount,
  getStaffAccounts,
  updateStaffStatus,
} from "@/lib/api/staff";
import { formatDateTime } from "@/lib/time";
import { applyApiFieldErrors, createStaffSchema } from "@/lib/validators";

export default function AdminStaffPage() {
  const queryClient = useQueryClient();
  const toast = useToast();
  const { user } = useAuth();

  const [roleFilter, setRoleFilter] = useState("");
  const [modalOpen, setModalOpen] = useState(false);
  const [formError, setFormError] = useState("");
  const [togglingId, setTogglingId] = useState(null);

  const staffQuery = useQuery({
    queryKey: ["staff", { role: roleFilter }],
    queryFn: () => getStaffAccounts({ role: roleFilter || undefined }),
  });

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm({
    resolver: zodResolver(createStaffSchema),
    defaultValues: {
      fullName: "",
      email: "",
      phoneNumber: "",
      password: "",
      role: "Receptionist",
    },
  });

  const handleCreate = async (values) => {
    setFormError("");
    try {
      await createStaffAccount({
        fullName: values.fullName,
        email: values.email,
        password: values.password,
        role: values.role,
        ...(values.phoneNumber ? { phoneNumber: values.phoneNumber } : {}),
      });
      setModalOpen(false);
      reset();
      queryClient.invalidateQueries({ queryKey: ["staff"] });
      toast.success("Staff account created.");
    } catch (err) {
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || "Unable to create staff account.");
    }
  };

  const handleToggleStatus = async (member) => {
    setTogglingId(member.userId);
    try {
      await updateStaffStatus(member.userId, { isActive: !member.isActive });
      queryClient.invalidateQueries({ queryKey: ["staff"] });
      toast.success(
        `${member.fullName} is now ${!member.isActive ? "active" : "disabled"}.`
      );
    } catch (err) {
      toast.error(err?.message || "Unable to update account status.");
    } finally {
      setTogglingId(null);
    }
  };

  const staff = staffQuery.data || [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            Staff Accounts
          </h1>
          <p className="mt-1 text-sm text-muted">
            Create and manage Receptionist and Admin accounts.
          </p>
        </div>

        <Button
          type="button"
          variant="primary"
          size="md"
          onClick={() => {
            setFormError("");
            reset();
            setModalOpen(true);
          }}
        >
          <span className="inline-flex items-center gap-1.5">
            <Plus className="h-4 w-4" aria-hidden="true" />
            <span>Add Staff</span>
          </span>
        </Button>
      </div>

      <Card padding="md" className="max-w-xs rounded-3xl">
        <Select
          label="Filter by Role"
          value={roleFilter}
          onChange={(e) => setRoleFilter(e.target.value)}
        >
          <option value="">All staff roles</option>
          <option value="Receptionist">Receptionist</option>
          <option value="Admin">Admin</option>
        </Select>
      </Card>

      {staffQuery.isLoading ? (
        <Skeleton className="h-56 rounded-3xl" />
      ) : staffQuery.isError ? (
        <ErrorState
          title="Could not load staff accounts"
          message={staffQuery.error?.message}
          onRetry={() => staffQuery.refetch()}
        />
      ) : staff.length === 0 ? (
        <EmptyState
          title="No staff accounts found"
          description="Try clearing the role filter or add a new staff member."
        />
      ) : (
        <Card padding="none" className="overflow-hidden rounded-3xl">
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-sm">
              <thead className="border-b border-blue-100 bg-sky-50/70 text-xs font-bold uppercase tracking-wide text-navy">
                <tr>
                  <th className="px-5 py-3.5">Name</th>
                  <th className="px-5 py-3.5">Email</th>
                  <th className="px-5 py-3.5">Role</th>
                  <th className="px-5 py-3.5">Status</th>
                  <th className="px-5 py-3.5">Created</th>
                  <th className="px-5 py-3.5 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-blue-50">
                {staff.map((member) => {
                  const isSelf = member.userId === user?.userId;
                  return (
                    <tr key={member.userId} className="hover:bg-sky-50/30">
                      <td className="px-5 py-3.5 font-bold text-navy">
                        {member.fullName}
                        {isSelf && (
                          <span className="ml-1.5 text-xs font-medium text-primary">
                            (You)
                          </span>
                        )}
                      </td>
                      <td className="px-5 py-3.5 text-muted">{member.email}</td>
                      <td className="px-5 py-3.5">
                        <Pill variant="soft">{member.role}</Pill>
                      </td>
                      <td className="px-5 py-3.5">
                        <span
                          className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                            member.isActive
                              ? "bg-emerald-50 text-emerald-700"
                              : "bg-slate-100 text-slate-600"
                          }`}
                        >
                          {member.isActive ? "Active" : "Disabled"}
                        </span>
                      </td>
                      <td className="whitespace-nowrap px-5 py-3.5 text-xs text-muted">
                        {formatDateTime(member.createdAtUtc)}
                      </td>
                      <td className="px-5 py-3.5 text-right">
                        <Button
                          type="button"
                          variant={member.isActive ? "secondary" : "primary"}
                          size="sm"
                          disabled={isSelf}
                          loading={togglingId === member.userId}
                          onClick={() => handleToggleStatus(member)}
                        >
                          {member.isActive ? "Disable" : "Enable"}
                        </Button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </Card>
      )}

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title="Add Staff Account"
      >
        <form
          onSubmit={handleSubmit(handleCreate)}
          noValidate
          className="space-y-4"
        >
          {formError && (
            <p role="alert" className="text-xs font-semibold text-danger">
              {formError}
            </p>
          )}

          <Input
            label="Full Name"
            placeholder="Staff member full name"
            error={errors.fullName?.message}
            required
            {...register("fullName")}
          />

          <Input
            label="Email Address"
            type="email"
            placeholder="staff@carepoint.et"
            error={errors.email?.message}
            required
            {...register("email")}
          />

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Phone Number"
              type="tel"
              placeholder="Optional"
              error={errors.phoneNumber?.message}
              {...register("phoneNumber")}
            />
            <Select
              label="Role"
              error={errors.role?.message}
              required
              {...register("role")}
            >
              <option value="Receptionist">Receptionist</option>
              <option value="Admin">Admin</option>
            </Select>
          </div>

          <Input
            label="Temporary Password"
            type="password"
            hint="At least 8 chars with upper, lower, and number"
            error={errors.password?.message}
            required
            {...register("password")}
          />

          <div className="flex justify-end gap-2.5">
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setModalOpen(false)}
            >
              Cancel
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              loading={isSubmitting}
            >
              Create Account
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
