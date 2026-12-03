"use client";

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { CheckCircle2 } from "lucide-react";
import Card from "@/components/ui/Card";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Button from "@/components/ui/Button";
import { useToast } from "@/components/ui/Toast";
import { registerWalkInPatient } from "@/lib/api/patients";
import { formatDate, todayInClinic } from "@/lib/time";
import {
  applyApiFieldErrors,
  GENDER_OPTIONS,
  walkInPatientSchema,
} from "@/lib/validators";

export default function ReceptionWalkInPage() {
  const toast = useToast();
  const [formError, setFormError] = useState("");
  const [createdPatient, setCreatedPatient] = useState(null);

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm({
    resolver: zodResolver(walkInPatientSchema),
    defaultValues: {
      fullName: "",
      phoneNumber: "",
      dateOfBirth: "",
      gender: "",
    },
  });

  const onSubmit = async (values) => {
    setFormError("");
    try {
      const patient = await registerWalkInPatient({
        fullName: values.fullName,
        phoneNumber: values.phoneNumber,
        ...(values.dateOfBirth ? { dateOfBirth: values.dateOfBirth } : {}),
        ...(values.gender ? { gender: values.gender } : {}),
      });
      setCreatedPatient(patient);
      toast.success(`Registered walk-in patient ${patient.fullName}.`);
    } catch (err) {
      applyApiFieldErrors(err, setError);
      setFormError(err?.message || "Unable to register walk-in patient.");
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-extrabold tracking-tight text-navy sm:text-3xl">
          Register Walk-in Patient
        </h1>
        <p className="mt-1 text-sm text-muted">
          Create a basic clinic record for an in-person patient without a portal
          login.
        </p>
      </div>

      {createdPatient ? (
        <Card padding="lg" className="max-w-xl rounded-3xl">
          <div className="flex items-start gap-3">
            <CheckCircle2
              className="mt-0.5 h-6 w-6 shrink-0 text-emerald-600"
              aria-hidden="true"
            />
            <div className="flex-1 space-y-4">
              <div>
                <h2 className="text-lg font-extrabold text-navy">
                  Walk-in Patient Registered
                </h2>
                <p className="text-sm text-muted">
                  Ready to schedule an appointment for this patient.
                </p>
              </div>

              <dl className="divide-y divide-blue-100 rounded-2xl border border-blue-100 bg-sky-50/50 text-sm">
                <div className="flex justify-between px-4 py-2.5">
                  <dt className="text-muted">Full Name</dt>
                  <dd className="font-bold text-navy">
                    {createdPatient.fullName}
                  </dd>
                </div>
                <div className="flex justify-between px-4 py-2.5">
                  <dt className="text-muted">Phone</dt>
                  <dd className="font-semibold text-navy">
                    {createdPatient.phoneNumber}
                  </dd>
                </div>
                {createdPatient.dateOfBirth && (
                  <div className="flex justify-between px-4 py-2.5">
                    <dt className="text-muted">Date of Birth</dt>
                    <dd className="font-semibold text-navy">
                      {formatDate(createdPatient.dateOfBirth)}
                    </dd>
                  </div>
                )}
                {createdPatient.gender && (
                  <div className="flex justify-between px-4 py-2.5">
                    <dt className="text-muted">Gender</dt>
                    <dd className="font-semibold text-navy">
                      {createdPatient.gender}
                    </dd>
                  </div>
                )}
              </dl>

              <div className="flex flex-wrap gap-3">
                <Button
                  href={`/reception/book?patientId=${encodeURIComponent(createdPatient.patientId)}&patientName=${encodeURIComponent(createdPatient.fullName)}`}
                  variant="primary"
                  size="md"
                  rightArrow
                >
                  Book appointment
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  size="md"
                  onClick={() => {
                    setCreatedPatient(null);
                    reset();
                  }}
                >
                  Register another
                </Button>
              </div>
            </div>
          </div>
        </Card>
      ) : (
        <Card padding="lg" className="max-w-xl rounded-3xl">
          <form onSubmit={handleSubmit(onSubmit)} noValidate className="space-y-4">
            {formError && (
              <div
                role="alert"
                className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-danger"
              >
                {formError}
              </div>
            )}

            <Input
              label="Full Name"
              placeholder="Patient full name"
              error={errors.fullName?.message}
              required
              {...register("fullName")}
            />

            <Input
              label="Phone Number"
              type="tel"
              placeholder="+251 91 000 0000"
              error={errors.phoneNumber?.message}
              required
              {...register("phoneNumber")}
            />

            <div className="grid gap-4 sm:grid-cols-2">
              <Input
                label="Date of Birth"
                type="date"
                max={todayInClinic()}
                error={errors.dateOfBirth?.message}
                {...register("dateOfBirth")}
              />

              <Select
                label="Gender"
                error={errors.gender?.message}
                {...register("gender")}
              >
                {GENDER_OPTIONS.map((opt) => (
                  <option key={opt.value || "skip"} value={opt.value}>
                    {opt.label}
                  </option>
                ))}
              </Select>
            </div>

            <div className="flex justify-end pt-2">
              <Button
                type="submit"
                variant="primary"
                size="md"
                rightArrow
                loading={isSubmitting}
              >
                Register Walk-in
              </Button>
            </div>
          </form>
        </Card>
      )}
    </div>
  );
}
