"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Pencil, Plus, Trash2 } from "lucide-react";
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
import {
  addDependent,
  getMyDependents,
  removeDependent,
  updateDependent,
} from "@/lib/api/patients";
import { formatDate, todayInClinic } from "@/lib/time";
import {
  applyApiFieldErrors,
  dependentSchema,
  GENDER_OPTIONS,
} from "@/lib/validators";

const EMPTY_FORM = {
  fullName: "",
  relationship: "",
  phoneNumber: "",
  dateOfBirth: "",
  gender: "",
};

export default function PatientDependentsPage() {
  const queryClient = useQueryClient();
  const toast = useToast();

  const [formOpen, setFormOpen] = useState(false);
  const [editingDependent, setEditingDependent] = useState(null);
  const [formError, setFormError] = useState("");

  const [deletingDependent, setDeletingDependent] = useState(null);
  const [deleteError, setDeleteError] = useState("");
  const [deleting, setDeleting] = useState(false);

  const dependentsQuery = useQuery({
    queryKey: ["patients", "me", "dependents"],
    queryFn: getMyDependents,
  });

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm({
    resolver: zodResolver(dependentSchema),
    defaultValues: EMPTY_FORM,
  });

  const openAddModal = () => {
    setEditingDependent(null);
    setFormError("");
    reset(EMPTY_FORM);
    setFormOpen(true);
  };

  const openEditModal = (dep) => {
    setEditingDependent(dep);
    setFormError("");
    reset({
      fullName: dep.fullName || "",
      relationship: dep.relationship || "",
      phoneNumber: dep.phoneNumber || "",
      dateOfBirth: dep.dateOfBirth || "",
      gender: dep.gender || "",
    });
    setFormOpen(true);
  };

  const onSubmit = async (values) => {
    setFormError("");
    const payload = {
      fullName: values.fullName,
      relationship: values.relationship,
      ...(values.phoneNumber ? { phoneNumber: values.phoneNumber } : {}),
      ...(values.dateOfBirth ? { dateOfBirth: values.dateOfBirth } : {}),
      ...(values.gender ? { gender: values.gender } : {}),
    };

    try {
      if (editingDependent) {
        await updateDependent(editingDependent.dependentId, payload);
        toast.success("Dependent updated.");
      } else {
        await addDependent(payload);
        toast.success("Dependent added.");
      }
      setFormOpen(false);
      queryClient.invalidateQueries({
        queryKey: ["patients", "me", "dependents"],
      });
    } catch (err) {
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || "Unable to save dependent.");
    }
  };

  const handleConfirmDelete = async () => {
    if (!deletingDependent) return;
    setDeleteError("");
    setDeleting(true);
    try {
      await removeDependent(deletingDependent.dependentId);
      setDeletingDependent(null);
      queryClient.invalidateQueries({
        queryKey: ["patients", "me", "dependents"],
      });
      toast.success("Dependent removed.");
    } catch (err) {
      const msg = err?.message || "Unable to remove dependent.";
      setDeleteError(msg);
      toast.error(msg);
    } finally {
      setDeleting(false);
    }
  };

  const dependents = dependentsQuery.data || [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            My Dependents
          </h1>
          <p className="mt-1 text-sm text-muted">
            Manage family members you book clinic appointments for.
          </p>
        </div>
        <Button type="button" variant="primary" size="md" onClick={openAddModal}>
          <span className="inline-flex items-center gap-1.5">
            <Plus className="h-4 w-4" aria-hidden="true" />
            <span>Add Dependent</span>
          </span>
        </Button>
      </div>

      {dependentsQuery.isLoading ? (
        <div className="grid gap-4 sm:grid-cols-2">
          <Skeleton className="h-36 rounded-3xl" />
          <Skeleton className="h-36 rounded-3xl" />
        </div>
      ) : dependentsQuery.isError ? (
        <ErrorState
          title="Could not load dependents"
          message={dependentsQuery.error?.message}
          onRetry={() => dependentsQuery.refetch()}
        />
      ) : dependents.length === 0 ? (
        <EmptyState
          title="No dependents added yet"
          description="Add a child, parent, or family member so you can book appointments on their behalf."
          action={
            <Button
              type="button"
              variant="primary"
              size="sm"
              onClick={openAddModal}
            >
              Add Dependent
            </Button>
          }
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2">
          {dependents.map((dep) => (
            <Card key={dep.dependentId} padding="md" className="rounded-3xl">
              <div className="flex items-start justify-between gap-3">
                <div className="space-y-1.5">
                  <Pill variant="soft">{dep.relationship}</Pill>
                  <h2 className="text-lg font-bold text-navy">
                    {dep.fullName}
                  </h2>
                </div>
                <div className="flex items-center gap-1.5">
                  <button
                    type="button"
                    onClick={() => openEditModal(dep)}
                    aria-label={`Edit ${dep.fullName}`}
                    className="inline-flex h-8 w-8 items-center justify-center rounded-full border border-blue-100 text-navy hover:bg-sky-50 cursor-pointer"
                  >
                    <Pencil className="h-3.5 w-3.5" aria-hidden="true" />
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setDeleteError("");
                      setDeletingDependent(dep);
                    }}
                    aria-label={`Remove ${dep.fullName}`}
                    className="inline-flex h-8 w-8 items-center justify-center rounded-full border border-red-100 text-danger hover:bg-red-50 cursor-pointer"
                  >
                    <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
                  </button>
                </div>
              </div>

              <dl className="mt-4 space-y-1 text-xs text-muted">
                <div className="flex justify-between">
                  <dt>Phone:</dt>
                  <dd className="font-medium text-navy">
                    {dep.phoneNumber || "Not set"}
                  </dd>
                </div>
                <div className="flex justify-between">
                  <dt>Date of birth:</dt>
                  <dd className="font-medium text-navy">
                    {dep.dateOfBirth ? formatDate(dep.dateOfBirth) : "Not set"}
                  </dd>
                </div>
                <div className="flex justify-between">
                  <dt>Gender:</dt>
                  <dd className="font-medium text-navy">
                    {dep.gender || "Not set"}
                  </dd>
                </div>
              </dl>
            </Card>
          ))}
        </div>
      )}

      <Modal
        open={formOpen}
        onClose={() => setFormOpen(false)}
        title={editingDependent ? "Edit Dependent" : "Add Dependent"}
      >
        <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
          {formError && (
            <p role="alert" className="text-xs font-semibold text-danger">
              {formError}
            </p>
          )}

          <Input
            label="Full Name"
            placeholder="Dependent's full name"
            error={errors.fullName?.message}
            required
            {...register("fullName")}
          />

          <Input
            label="Relationship"
            placeholder="e.g. Child, Parent, Spouse"
            error={errors.relationship?.message}
            required
            {...register("relationship")}
          />

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Phone Number"
              type="tel"
              placeholder="Optional"
              error={errors.phoneNumber?.message}
              {...register("phoneNumber")}
            />
            <Input
              label="Date of Birth"
              type="date"
              max={todayInClinic()}
              error={errors.dateOfBirth?.message}
              {...register("dateOfBirth")}
            />
          </div>

          <Select label="Gender" error={errors.gender?.message} {...register("gender")}>
            {GENDER_OPTIONS.map((opt) => (
              <option key={opt.value || "skip"} value={opt.value}>
                {opt.label}
              </option>
            ))}
          </Select>

          <div className="flex justify-end gap-2.5 pt-2">
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setFormOpen(false)}
            >
              Cancel
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              loading={isSubmitting}
            >
              {editingDependent ? "Save Changes" : "Add Dependent"}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        open={Boolean(deletingDependent)}
        onClose={() => setDeletingDependent(null)}
        title="Remove Dependent"
      >
        {deletingDependent && (
          <div className="space-y-4">
            <p className="text-sm text-muted">
              Are you sure you want to unlink{" "}
              <span className="font-bold text-navy">
                {deletingDependent.fullName}
              </span>{" "}
              from your account?
            </p>

            {deleteError && (
              <div
                role="alert"
                className="rounded-xl border border-red-200 bg-red-50 px-3.5 py-2.5 text-xs font-semibold text-danger"
              >
                {deleteError}
              </div>
            )}

            <div className="flex justify-end gap-2.5">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => setDeletingDependent(null)}
              >
                Cancel
              </Button>
              <Button
                type="button"
                variant="danger"
                size="sm"
                loading={deleting}
                onClick={handleConfirmDelete}
              >
                Remove
              </Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
