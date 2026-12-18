"use client";

import { useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Controller, useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Pencil, Plus } from "lucide-react";
import Card from "@/components/ui/Card";
import Button from "@/components/ui/Button";
import Pill from "@/components/ui/Pill";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Textarea from "@/components/ui/Textarea";
import Modal from "@/components/ui/Modal";
import Skeleton from "@/components/ui/Skeleton";
import EmptyState from "@/components/ui/EmptyState";
import ErrorState from "@/components/ui/ErrorState";
import DoctorPhoto from "@/components/ui/DoctorPhoto";
import DoctorPhotoField from "@/components/ui/DoctorPhotoField";
import { useToast } from "@/components/ui/Toast";
import {
  createDoctor,
  getDoctorById,
  getDoctors,
  updateDoctor,
} from "@/lib/api/doctors";
import { getSpecialties } from "@/lib/api/specialties";
import {
  applyApiFieldErrors,
  createDoctorAdminSchema,
  updateDoctorAdminSchema,
} from "@/lib/validators";

export default function AdminDoctorsPage() {
  const queryClient = useQueryClient();
  const toast = useToast();

  const [createOpen, setCreateOpen] = useState(false);
  const [createError, setCreateError] = useState("");

  const [editingDoctorId, setEditingDoctorId] = useState(null);
  const [editError, setEditError] = useState("");

  const doctorsQuery = useQuery({
    queryKey: ["doctors", "admin-list"],
    queryFn: () => getDoctors({ includeInactive: true }),
  });

  const specialtiesQuery = useQuery({
    queryKey: ["specialties", "admin-select"],
    queryFn: () => getSpecialties({ includeInactive: true }),
  });

  const editDetailQuery = useQuery({
    queryKey: ["doctors", "detail", editingDoctorId],
    queryFn: () => getDoctorById(editingDoctorId),
    enabled: Boolean(editingDoctorId),
  });

  const createForm = useForm({
    resolver: zodResolver(createDoctorAdminSchema),
    defaultValues: {
      fullName: "",
      email: "",
      phoneNumber: "",
      password: "",
      specialtyId: "",
      bio: "",
      photoUrl: "",
    },
  });

  const editDetail = editDetailQuery.data;

  const editForm = useForm({
    resolver: zodResolver(updateDoctorAdminSchema),
    values: editDetail
      ? {
          fullName: editDetail.fullName || "",
          phoneNumber: editDetail.phoneNumber || "",
          specialtyId: editDetail.specialtyId || "",
          bio: editDetail.bio || "",
          photoUrl: editDetail.photoUrl || "",
          isActive: Boolean(editDetail.isActive),
        }
      : {
          fullName: "",
          phoneNumber: "",
          specialtyId: "",
          bio: "",
          photoUrl: "",
          isActive: true,
        },
  });

  const handleCreate = async (values) => {
    setCreateError("");
    try {
      await createDoctor({
        fullName: values.fullName,
        email: values.email,
        password: values.password,
        specialtyId: values.specialtyId,
        ...(values.phoneNumber ? { phoneNumber: values.phoneNumber } : {}),
        ...(values.bio ? { bio: values.bio } : {}),
        ...(values.photoUrl ? { photoUrl: values.photoUrl } : {}),
      });
      setCreateOpen(false);
      createForm.reset();
      queryClient.invalidateQueries({ queryKey: ["doctors"] });
      toast.success("Doctor created.");
    } catch (err) {
      applyApiFieldErrors(err, createForm.setError);
      setCreateError(err?.message || "Unable to create doctor.");
    }
  };

  const handleEdit = async (values) => {
    if (!editingDoctorId) return;
    setEditError("");
    try {
      await updateDoctor(editingDoctorId, {
        fullName: values.fullName,
        specialtyId: values.specialtyId,
        isActive: Boolean(values.isActive),
        ...(values.phoneNumber ? { phoneNumber: values.phoneNumber } : {}),
        ...(values.bio ? { bio: values.bio } : {}),
        ...(values.photoUrl ? { photoUrl: values.photoUrl } : {}),
      });
      setEditingDoctorId(null);
      queryClient.invalidateQueries({ queryKey: ["doctors"] });
      toast.success("Doctor updated.");
    } catch (err) {
      applyApiFieldErrors(err, editForm.setError);
      setEditError(err?.message || "Unable to update doctor.");
    }
  };

  const doctors = doctorsQuery.data || [];
  const specialties = specialtiesQuery.data || [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
            Manage Doctors
          </h1>
          <p className="mt-1 text-sm text-muted">
            Create physician accounts, reassign specialties, or toggle active
            status.
          </p>
        </div>

        <Button
          type="button"
          variant="primary"
          size="md"
          onClick={() => {
            setCreateError("");
            createForm.reset();
            setCreateOpen(true);
          }}
        >
          <span className="inline-flex items-center gap-1.5">
            <Plus className="h-4 w-4" aria-hidden="true" />
            <span>Add Doctor</span>
          </span>
        </Button>
      </div>

      {doctorsQuery.isLoading ? (
        <Skeleton className="h-64 rounded-3xl" />
      ) : doctorsQuery.isError ? (
        <ErrorState
          title="Could not load doctors"
          message={doctorsQuery.error?.message}
          onRetry={() => doctorsQuery.refetch()}
        />
      ) : doctors.length === 0 ? (
        <EmptyState
          title="No doctors yet"
          description="Create your first doctor profile to begin configuring clinic schedules."
        />
      ) : (
        <Card padding="none" className="overflow-hidden rounded-3xl">
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-sm">
              <thead className="border-b border-blue-100 bg-sky-50/70 text-xs font-bold uppercase tracking-wide text-navy">
                <tr>
                  <th className="px-5 py-3.5">Doctor</th>
                  <th className="px-5 py-3.5">Specialty</th>
                  <th className="px-5 py-3.5">Status</th>
                  <th className="px-5 py-3.5 text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-blue-50">
                {doctors.map((doc) => (
                  <tr key={doc.doctorId} className="hover:bg-sky-50/30">
                    <td className="px-5 py-3.5">
                      <div className="flex items-center gap-3">
                        <div className="relative h-10 w-10 shrink-0 overflow-hidden rounded-xl bg-sky-50">
                          <DoctorPhoto
                            src={doc.photoUrl}
                            alt={doc.fullName}
                            sizes="40px"
                          />
                        </div>
                        <span className="font-bold text-navy">
                          {doc.fullName}
                        </span>
                      </div>
                    </td>
                    <td className="px-5 py-3.5">
                      <Pill variant="soft">{doc.specialtyName}</Pill>
                    </td>
                    <td className="px-5 py-3.5">
                      <span
                        className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                          doc.isActive
                            ? "bg-emerald-50 text-emerald-700"
                            : "bg-slate-100 text-slate-600"
                        }`}
                      >
                        {doc.isActive ? "Active" : "Inactive"}
                      </span>
                    </td>
                    <td className="px-5 py-3.5 text-right">
                      <Button
                        type="button"
                        variant="secondary"
                        size="sm"
                        onClick={() => {
                          setEditError("");
                          setEditingDoctorId(doc.doctorId);
                        }}
                      >
                        <span className="inline-flex items-center gap-1.5">
                          <Pencil className="h-3.5 w-3.5" aria-hidden="true" />
                          <span>Edit</span>
                        </span>
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      )}

      <Modal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        title="Add New Doctor"
        size="lg"
      >
        <form
          onSubmit={createForm.handleSubmit(handleCreate)}
          noValidate
          className="space-y-4"
        >
          {createError && (
            <p role="alert" className="text-xs font-semibold text-danger">
              {createError}
            </p>
          )}

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Full Name"
              placeholder="Dr. Abebe Kebede"
              error={createForm.formState.errors.fullName?.message}
              required
              {...createForm.register("fullName")}
            />
            <Input
              label="Email Address"
              type="email"
              placeholder="abebe@carepoint.et"
              error={createForm.formState.errors.email?.message}
              required
              {...createForm.register("email")}
            />
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <Input
              label="Phone Number"
              type="tel"
              placeholder="+251 91 000 0000"
              error={createForm.formState.errors.phoneNumber?.message}
              {...createForm.register("phoneNumber")}
            />
            <Input
              label="Temporary Password"
              type="password"
              hint="At least 8 chars with upper, lower, and number"
              error={createForm.formState.errors.password?.message}
              required
              {...createForm.register("password")}
            />
          </div>

          <Select
            label="Specialty"
            error={createForm.formState.errors.specialtyId?.message}
            required
            {...createForm.register("specialtyId")}
          >
            <option value="">Select specialty</option>
            {specialties.map((s) => (
              <option key={s.specialtyId} value={s.specialtyId}>
                {s.name}
                {!s.isActive ? " (Inactive)" : ""}
              </option>
            ))}
          </Select>

          <Controller
            name="photoUrl"
            control={createForm.control}
            render={({ field }) => (
              <DoctorPhotoField
                label="Doctor Photo"
                value={field.value || ""}
                onChange={field.onChange}
                error={createForm.formState.errors.photoUrl?.message}
              />
            )}
          />

          <Textarea
            label="Biography"
            rows={3}
            maxLength={2000}
            error={createForm.formState.errors.bio?.message}
            {...createForm.register("bio")}
          />

          <div className="flex justify-end gap-2.5">
            <Button
              type="button"
              variant="ghost"
              size="sm"
              onClick={() => setCreateOpen(false)}
            >
              Cancel
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              loading={createForm.formState.isSubmitting}
            >
              Create Doctor
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        open={Boolean(editingDoctorId)}
        onClose={() => setEditingDoctorId(null)}
        title="Edit Doctor"
        size="lg"
      >
        {editDetailQuery.isLoading ? (
          <Skeleton className="h-56 rounded-2xl" />
        ) : (
          <form
            onSubmit={editForm.handleSubmit(handleEdit)}
            noValidate
            className="space-y-4"
          >
            {editError && (
              <p role="alert" className="text-xs font-semibold text-danger">
                {editError}
              </p>
            )}

            <div className="grid gap-3 sm:grid-cols-2">
              <Input
                label="Full Name"
                error={editForm.formState.errors.fullName?.message}
                required
                {...editForm.register("fullName")}
              />
              <Input
                label="Phone Number"
                type="tel"
                error={editForm.formState.errors.phoneNumber?.message}
                {...editForm.register("phoneNumber")}
              />
            </div>

            <Select
              label="Specialty"
              error={editForm.formState.errors.specialtyId?.message}
              required
              {...editForm.register("specialtyId")}
            >
              {specialties.map((s) => (
                <option key={s.specialtyId} value={s.specialtyId}>
                  {s.name}
                  {!s.isActive ? " (Inactive)" : ""}
                </option>
              ))}
            </Select>

            <Controller
              name="photoUrl"
              control={editForm.control}
              render={({ field }) => (
                <DoctorPhotoField
                  label="Doctor Photo"
                  value={field.value || ""}
                  onChange={field.onChange}
                  error={editForm.formState.errors.photoUrl?.message}
                />
              )}
            />

            <Textarea
              label="Biography"
              rows={3}
              maxLength={2000}
              error={editForm.formState.errors.bio?.message}
              {...editForm.register("bio")}
            />

            <label className="flex items-center gap-2 text-sm font-semibold text-navy cursor-pointer">
              <input
                type="checkbox"
                className="h-4 w-4 rounded border-blue-200 text-primary"
                {...editForm.register("isActive")}
              />
              <span>Active (visible for booking)</span>
            </label>

            <div className="flex justify-end gap-2.5">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => setEditingDoctorId(null)}
              >
                Cancel
              </Button>
              <Button
                type="submit"
                variant="primary"
                size="sm"
                loading={editForm.formState.isSubmitting}
              >
                Save Changes
              </Button>
            </div>
          </form>
        )}
      </Modal>
    </div>
  );
}
