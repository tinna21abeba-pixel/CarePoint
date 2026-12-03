"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Pencil, Plus, Trash2 } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import Input from "@/components/ui/Input";
import Textarea from "@/components/ui/Textarea";
import Modal from "@/components/ui/Modal";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import { useToast } from "@/components/ui/Toast";
import {
  createSpecialty,
  deactivateSpecialty,
  deleteSpecialty,
  getSpecialties,
  updateSpecialty,
} from "@/lib/api/specialties";
import { applyApiFieldErrors, specialtySchema } from "@/lib/validators";

export default function AdminSpecialtiesPage() {
  const queryClient = useQueryClient();
  const toast = useToast();

  const [modalOpen, setModalOpen] = useState(false);
  const [editingSpec, setEditingSpec] = useState(null);
  const [formError, setFormError] = useState("");
  const [busyId, setBusyId] = useState(null);

  const specialtiesQuery = useQuery({
    queryKey: ["specialties", "admin-list"],
    queryFn: () => getSpecialties({ includeInactive: true }),
  });

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm({
    resolver: zodResolver(specialtySchema),
    defaultValues: { name: "", description: "", isActive: true },
  });

  const openCreate = () => {
    setEditingSpec(null);
    setFormError("");
    reset({ name: "", description: "", isActive: true });
    setModalOpen(true);
  };

  const openEdit = (spec) => {
    setEditingSpec(spec);
    setFormError("");
    reset({
      name: spec.name || "",
      description: spec.description || "",
      isActive: Boolean(spec.isActive),
    });
    setModalOpen(true);
  };

  const onSubmit = async (values) => {
    setFormError("");
    try {
      if (editingSpec) {
        await updateSpecialty(editingSpec.specialtyId, {
          name: values.name,
          ...(values.description ? { description: values.description } : {}),
          isActive: Boolean(values.isActive),
        });
        toast.success("Specialty updated.");
      } else {
        await createSpecialty({
          name: values.name,
          ...(values.description ? { description: values.description } : {}),
        });
        toast.success("Specialty created.");
      }
      setModalOpen(false);
      queryClient.invalidateQueries({ queryKey: ["specialties"] });
    } catch (err) {
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || "Unable to save specialty.");
    }
  };

  const handleDeactivate = async (specialtyId) => {
    setBusyId(specialtyId);
    try {
      await deactivateSpecialty(specialtyId);
      queryClient.invalidateQueries({ queryKey: ["specialties"] });
      toast.success("Specialty deactivated.");
    } catch (err) {
      toast.error(err?.message || "Unable to deactivate specialty.");
    } finally {
      setBusyId(null);
    }
  };

  const handleDelete = async (spec) => {
    setBusyId(spec.specialtyId);
    try {
      const res = await deleteSpecialty(spec.specialtyId);
      queryClient.invalidateQueries({ queryKey: ["specialties"] });
      if (spec.doctorCount > 0) {
        toast.info(
          res?.message ||
            "Specialty is assigned to doctors and was deactivated instead."
        );
      } else {
        toast.success(res?.message || "Specialty deleted.");
      }
    } catch (err) {
      toast.error(err?.message || "Unable to delete specialty.");
    } finally {
      setBusyId(null);
    }
  };

  const specialties = specialtiesQuery.data || [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            Manage Specialties
          </h1>
          <p className="mt-1 text-sm text-muted">
            Configure medical departments offered across the clinic.
          </p>
        </div>

        <Button type="button" variant="primary" size="md" onClick={openCreate}>
          <span className="inline-flex items-center gap-1.5">
            <Plus className="h-4 w-4" aria-hidden="true" />
            <span>Add Specialty</span>
          </span>
        </Button>
      </div>

      {specialtiesQuery.isLoading ? (
        <Skeleton className="h-56 rounded-3xl" />
      ) : specialtiesQuery.isError ? (
        <ErrorState
          title="Could not load specialties"
          message={specialtiesQuery.error?.message}
          onRetry={() => specialtiesQuery.refetch()}
        />
      ) : specialties.length === 0 ? (
        <EmptyState
          title="No specialties created"
          description="Add your first medical specialty to assign doctors to departments."
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2">
          {specialties.map((spec) => (
            <Card key={spec.specialtyId} padding="md" className="rounded-3xl">
              <div className="flex items-start justify-between gap-3">
                <div>
                  <div className="flex flex-wrap items-center gap-2">
                    <h2 className="text-lg font-bold text-navy">{spec.name}</h2>
                    <span
                      className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                        spec.isActive
                          ? "bg-emerald-50 text-emerald-700"
                          : "bg-slate-100 text-slate-600"
                      }`}
                    >
                      {spec.isActive ? "Active" : "Inactive"}
                    </span>
                  </div>
                  <p className="mt-1 text-xs font-semibold text-primary">
                    {spec.doctorCount} doctor{spec.doctorCount === 1 ? "" : "s"}
                  </p>
                </div>

                <div className="flex items-center gap-1.5">
                  <button
                    type="button"
                    onClick={() => openEdit(spec)}
                    aria-label={`Edit ${spec.name}`}
                    className="inline-flex h-8 w-8 items-center justify-center rounded-full border border-blue-100 text-navy hover:bg-sky-50 cursor-pointer"
                  >
                    <Pencil className="h-3.5 w-3.5" aria-hidden="true" />
                  </button>
                  <button
                    type="button"
                    disabled={busyId === spec.specialtyId}
                    onClick={() => handleDelete(spec)}
                    aria-label={`Delete ${spec.name}`}
                    className="inline-flex h-8 w-8 items-center justify-center rounded-full border border-red-100 text-danger hover:bg-red-50 disabled:opacity-50 cursor-pointer"
                  >
                    <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
                  </button>
                </div>
              </div>

              <p className="mt-3 text-sm text-muted">
                {spec.description || "No description provided."}
              </p>

              {spec.isActive && (
                <div className="mt-4 flex justify-end">
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    disabled={busyId === spec.specialtyId}
                    onClick={() => handleDeactivate(spec.specialtyId)}
                  >
                    Deactivate
                  </Button>
                </div>
              )}
            </Card>
          ))}
        </div>
      )}

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editingSpec ? "Edit Specialty" : "Add Specialty"}
      >
        <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
          {formError && (
            <p role="alert" className="text-xs font-semibold text-danger">
              {formError}
            </p>
          )}

          <Input
            label="Specialty Name"
            placeholder="e.g. Cardiology"
            error={errors.name?.message}
            required
            {...register("name")}
          />

          <Textarea
            label="Description (Optional)"
            rows={3}
            maxLength={1000}
            error={errors.description?.message}
            {...register("description")}
          />

          {editingSpec && (
            <label className="flex items-center gap-2 text-sm font-semibold text-navy cursor-pointer">
              <input
                type="checkbox"
                className="h-4 w-4 rounded border-blue-200 text-primary"
                {...register("isActive")}
              />
              <span>Active</span>
            </label>
          )}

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
              {editingSpec ? "Save Changes" : "Create Specialty"}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  );
}
