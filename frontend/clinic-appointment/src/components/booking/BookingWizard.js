"use client";

import { useMemo, useState } from "react";
import { useSearchParams } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { CalendarPlus, CheckCircle2, Search } from "lucide-react";
import Button from "@/components/ui/Button";
import Input from "@/components/ui/Input";
import Select from "@/components/ui/Select";
import Textarea from "@/components/ui/Textarea";
import Skeleton from "@/components/ui/Skeleton";
import { useToast } from "@/components/ui/Toast";
import { useAuth } from "@/features/auth/AuthProvider";
import { getDoctorById } from "@/lib/api/doctors";
import {
  getMyDependents,
  registerWalkInPatient,
} from "@/lib/api/patients";
import { bookAppointment, getAppointments } from "@/lib/api/appointments";
import { formatDate, formatTime, todayInClinic } from "@/lib/time";
import { downloadAppointmentIcs } from "@/lib/ics";
import { useLanguage } from "@/lib/i18n/LanguageProvider";
import {
  applyApiFieldErrors,
  GENDER_OPTIONS,
  walkInPatientSchema,
} from "@/lib/validators";
import Stepper from "./Stepper";
import DoctorPicker from "./DoctorPicker";
import SlotPicker from "./SlotPicker";
import ReviewStep from "./ReviewStep";

export default function BookingWizard({ mode }) {
  const searchParams = useSearchParams();
  const initialDoctorId = searchParams.get("doctorId") || "";
  const initialPatientId = searchParams.get("patientId") || "";
  const initialPatientName = searchParams.get("patientName") || "";
  const queryClient = useQueryClient();
  const toast = useToast();
  const { user, patientId: selfPatientId } = useAuth();
  const { t } = useLanguage();

  const steps = useMemo(
    () => [
      { number: 1, title: t("booking.stepDoctor") },
      { number: 2, title: t("booking.stepDateTime") },
      { number: 3, title: t("booking.stepPatientReason") },
      { number: 4, title: t("booking.stepReview") },
    ],
    [t]
  );

  const [step, setStep] = useState(initialDoctorId ? 2 : 1);
  const [selectedDoctor, setSelectedDoctor] = useState(null);
  const [selectedDate, setSelectedDate] = useState(() => todayInClinic());
  const [selectedSlot, setSelectedSlot] = useState(null);
  const [visitReason, setVisitReason] = useState("");
  const [confirmError, setConfirmError] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [bookedAppointment, setBookedAppointment] = useState(null);

  const [patientChoice, setPatientChoice] = useState("self");

  const [staffTab, setStaffTab] = useState(
    initialPatientId ? "existing" : "walkin"
  );
  const [staffSelectedPatient, setStaffSelectedPatient] = useState(() =>
    initialPatientId
      ? {
          patientId: initialPatientId,
          patientName: initialPatientName || "Walk-in Patient",
        }
      : null
  );
  const [existingFilter, setExistingFilter] = useState("");
  const [walkInError, setWalkInError] = useState("");

  const preselectedDoctorQuery = useQuery({
    queryKey: ["doctors", "detail", initialDoctorId],
    queryFn: () => getDoctorById(initialDoctorId),
    enabled: Boolean(initialDoctorId && !selectedDoctor),
  });

  const activeDoctor = selectedDoctor || preselectedDoctorQuery.data || null;

  const dependentsQuery = useQuery({
    queryKey: ["patients", "me", "dependents"],
    queryFn: getMyDependents,
    enabled: mode === "patient",
  });

  const staffAppointmentsQuery = useQuery({
    queryKey: ["appointments", "staff-patient-lookup"],
    queryFn: () => getAppointments(),
    enabled: mode === "staff",
  });

  const existingPatients = useMemo(() => {
    const map = new Map();
    for (const appt of staffAppointmentsQuery.data || []) {
      if (appt.patientId && !map.has(appt.patientId)) {
        map.set(appt.patientId, {
          patientId: appt.patientId,
          patientName: appt.patientName,
        });
      }
    }
    const list = Array.from(map.values()).sort((a, b) =>
      a.patientName.localeCompare(b.patientName)
    );
    const term = existingFilter.trim().toLowerCase();
    return term
      ? list.filter((p) => p.patientName.toLowerCase().includes(term))
      : list;
  }, [staffAppointmentsQuery.data, existingFilter]);

  const walkInForm = useForm({
    resolver: zodResolver(walkInPatientSchema),
    defaultValues: {
      fullName: "",
      phoneNumber: "",
      dateOfBirth: "",
      gender: "",
    },
  });

  const dependents = useMemo(
    () => dependentsQuery.data || [],
    [dependentsQuery.data]
  );

  const availabilityPatientId = useMemo(() => {
    if (mode === "patient") {
      return patientChoice === "self"
        ? selfPatientId || undefined
        : patientChoice;
    }
    return staffSelectedPatient?.patientId || undefined;
  }, [mode, patientChoice, selfPatientId, staffSelectedPatient]);

  const patientLabel = useMemo(() => {
    if (mode === "patient") {
      if (patientChoice === "self") {
        return `${t("booking.myselfLabel")} (${user?.fullName || t("booking.myselfFallback")})`;
      }
      const dep = dependents.find(
        (d) => d.dependentPatientId === patientChoice
      );
      return dep ? `${dep.fullName} (${dep.relationship})` : t("booking.dependentPrefix");
    }
    return staffSelectedPatient?.patientName || t("booking.selectPatientError");
  }, [mode, patientChoice, user, dependents, staffSelectedPatient, t]);

  const handleWalkInSubmit = async (values) => {
    setWalkInError("");
    try {
      const created = await registerWalkInPatient({
        fullName: values.fullName,
        phoneNumber: values.phoneNumber,
        ...(values.dateOfBirth ? { dateOfBirth: values.dateOfBirth } : {}),
        ...(values.gender ? { gender: values.gender } : {}),
      });
      setStaffSelectedPatient({
        patientId: created.patientId,
        patientName: created.fullName,
      });
      toast.success(
        t("booking.walkInSuccessToast", { name: created.fullName })
      );
    } catch (err) {
      applyApiFieldErrors(err, walkInForm.setError);
      setWalkInError(err?.message || t("booking.walkInError"));
    }
  };

  const handleConfirm = async () => {
    if (!activeDoctor || !selectedSlot) return;
    setConfirmError("");
    setSubmitting(true);

    try {
      const payload = {
        doctorId: activeDoctor.doctorId,
        startTimeUtc: selectedSlot.startTimeUtc,
        ...(visitReason.trim() ? { visitReason: visitReason.trim() } : {}),
      };

      if (mode === "patient") {
        if (patientChoice !== "self") {
          payload.patientId = patientChoice;
        }
      } else {
        if (!staffSelectedPatient?.patientId) {
          setConfirmError(t("booking.selectPatientError"));
          setSubmitting(false);
          return;
        }
        payload.patientId = staffSelectedPatient.patientId;
      }

      const created = await bookAppointment(payload);
      setBookedAppointment(created);
      queryClient.invalidateQueries({ queryKey: ["appointments"] });
      toast.success(t("booking.bookingSuccessToast"));
    } catch (err) {
      if (err?.status === 409) {
        setConfirmError(t("booking.slotTakenError"));
        setSelectedSlot(null);
        queryClient.invalidateQueries({
          queryKey: ["available-slots", activeDoctor.doctorId, selectedDate],
        });
      } else {
        setConfirmError(err?.message || t("booking.bookingGenericError"));
      }
    } finally {
      setSubmitting(false);
    }
  };

  if (bookedAppointment) {
    const appointmentsHref =
      mode === "patient" ? "/patient/appointments" : "/reception";

    return (
      <div className="mx-auto max-w-2xl rounded-3xl border border-blue-100 bg-white p-6 shadow-card sm:p-8">
        <div className="flex flex-col items-center text-center">
          <div className="flex h-14 w-14 items-center justify-center rounded-full bg-emerald-50 text-emerald-600">
            <CheckCircle2 className="h-8 w-8" aria-hidden="true" />
          </div>
          <h1 className="mt-4 text-2xl font-extrabold text-navy">
            {t("booking.confirmedTitle")}
          </h1>
          <p className="mt-1.5 text-sm text-muted">
            {t("booking.confirmedSubtitle")}
          </p>
        </div>

        <dl className="mt-6 divide-y divide-blue-100 rounded-2xl border border-blue-100 bg-sky-50/50 text-sm">
          <div className="flex justify-between gap-2 px-4 py-3">
            <dt className="text-muted">{t("booking.labelDoctor")}</dt>
            <dd className="font-bold text-navy">
              {bookedAppointment.doctorName} ({bookedAppointment.specialtyName})
            </dd>
          </div>
          <div className="flex justify-between gap-2 px-4 py-3">
            <dt className="text-muted">{t("booking.labelPatient")}</dt>
            <dd className="font-bold text-navy">
              {bookedAppointment.patientName}
            </dd>
          </div>
          <div className="flex justify-between gap-2 px-4 py-3">
            <dt className="text-muted">{t("booking.labelDate")}</dt>
            <dd className="font-bold text-navy">
              {formatDate(bookedAppointment.startTimeUtc)}
            </dd>
          </div>
          <div className="flex justify-between gap-2 px-4 py-3">
            <dt className="text-muted">{t("booking.labelTime")}</dt>
            <dd className="font-bold text-navy">
              {formatTime(bookedAppointment.startTimeUtc)} –{" "}
              {formatTime(bookedAppointment.endTimeUtc)}
            </dd>
          </div>
        </dl>

        <div className="mt-6 flex flex-col gap-3 sm:flex-row">
          <Button
            href={appointmentsHref}
            variant="primary"
            size="lg"
            rightArrow
            className="flex-1"
          >
            {t("booking.viewAppointmentsBtn")}
          </Button>
          <Button
            type="button"
            variant="secondary"
            size="lg"
            onClick={() => downloadAppointmentIcs(bookedAppointment)}
            className="flex-1"
          >
            <span className="inline-flex items-center gap-2">
              <CalendarPlus className="h-4 w-4" aria-hidden="true" />
              <span>{t("booking.addToCalendarBtn")}</span>
            </span>
          </Button>
        </div>
      </div>
    );
  }

  const canProceedStep1 = Boolean(activeDoctor?.doctorId);
  const canProceedStep2 = Boolean(selectedDate && selectedSlot);
  const canProceedStep3 =
    mode === "patient" ? true : Boolean(staffSelectedPatient?.patientId);

  return (
    <div className="mx-auto max-w-3xl rounded-3xl border border-blue-100 bg-white p-5 shadow-card sm:p-8">
      <div className="space-y-2">
        <h1 className="text-2xl font-extrabold tracking-tight text-navy">
          {mode === "staff"
            ? t("booking.titleStaff")
            : t("booking.titlePatient")}
        </h1>
        <p className="text-sm text-muted">{t("booking.subtitle")}</p>
      </div>

      <div className="mt-6">
        <Stepper steps={steps} currentStep={step} />
      </div>

      <div className="mt-6 border-t border-blue-100 pt-6">
        {step === 1 && (
          <DoctorPicker
            selectedDoctorId={activeDoctor?.doctorId || ""}
            onSelectDoctor={(doc) => {
              setSelectedDoctor(doc);
              setSelectedSlot(null);
            }}
          />
        )}

        {step === 2 && (
          <div className="space-y-4">
            {preselectedDoctorQuery.isLoading && !activeDoctor ? (
              <Skeleton className="h-16 w-full rounded-2xl" />
            ) : (
              activeDoctor && (
                <div className="flex flex-wrap items-center justify-between gap-2 rounded-2xl bg-sky-50 px-4 py-3 text-sm">
                  <div>
                    <p className="font-bold text-navy">
                      {activeDoctor.fullName}
                    </p>
                    <p className="text-xs font-medium text-primary">
                      {activeDoctor.specialtyName}
                    </p>
                  </div>
                  <button
                    type="button"
                    onClick={() => setStep(1)}
                    className="text-xs font-semibold text-primary hover:underline cursor-pointer"
                  >
                    {t("booking.changeDoctor")}
                  </button>
                </div>
              )
            )}

            {activeDoctor && (
              <SlotPicker
                doctorId={activeDoctor.doctorId}
                patientId={availabilityPatientId}
                selectedDate={selectedDate}
                onDateChange={setSelectedDate}
                selectedSlot={selectedSlot}
                onSelectSlot={setSelectedSlot}
              />
            )}
          </div>
        )}

        {step === 3 && (
          <div className="space-y-5">
            {mode === "patient" ? (
              <div className="space-y-3">
                <h2 className="text-lg font-bold text-navy">
                  {t("booking.whoIsVisitFor")}
                </h2>
                {dependentsQuery.isLoading ? (
                  <p className="text-xs text-muted">
                    {t("booking.dependentsLoading")}
                  </p>
                ) : dependentsQuery.isError ? (
                  <p className="text-xs text-amber-700">
                    {t("booking.dependentsError")}
                  </p>
                ) : null}
                <div className="grid gap-2.5 sm:grid-cols-2">
                  <button
                    type="button"
                    onClick={() => setPatientChoice("self")}
                    className={`rounded-2xl border p-3.5 text-left transition-all cursor-pointer ${
                      patientChoice === "self"
                        ? "border-primary bg-sky-50 ring-1 ring-primary"
                        : "border-blue-100 bg-white hover:bg-sky-50/40"
                    }`}
                  >
                    <p className="text-sm font-bold text-navy">
                      {t("booking.myselfLabel")}
                    </p>
                    <p className="mt-0.5 text-xs text-muted">
                      {user?.fullName || t("booking.myselfFallback")}
                    </p>
                  </button>

                  {dependents.map((dep) => {
                    const active = patientChoice === dep.dependentPatientId;
                    return (
                      <button
                        key={dep.dependentId}
                        type="button"
                        onClick={() =>
                          setPatientChoice(dep.dependentPatientId)
                        }
                        className={`rounded-2xl border p-3.5 text-left transition-all cursor-pointer ${
                          active
                            ? "border-primary bg-sky-50 ring-1 ring-primary"
                            : "border-blue-100 bg-white hover:bg-sky-50/40"
                        }`}
                      >
                        <p className="text-sm font-bold text-navy">
                          {dep.fullName}
                        </p>
                        <p className="mt-0.5 text-xs text-muted">
                          {t("booking.dependentPrefix")} · {dep.relationship}
                        </p>
                      </button>
                    );
                  })}
                </div>
              </div>
            ) : (
              <div className="space-y-4">
                <div>
                  <h2 className="text-lg font-bold text-navy">
                    {t("booking.staffSelectPatientTitle")}
                  </h2>
                  {staffSelectedPatient && (
                    <p className="mt-1 text-xs font-semibold text-emerald-700">
                      {t("booking.staffSelectedLabel", {
                        name: staffSelectedPatient.patientName,
                      })}
                    </p>
                  )}
                </div>

                <div className="flex flex-wrap gap-2">
                  <button
                    type="button"
                    onClick={() => setStaffTab("walkin")}
                    className={`rounded-full px-4 py-1.5 text-xs font-semibold cursor-pointer ${
                      staffTab === "walkin"
                        ? "bg-primary text-white"
                        : "bg-sky-50 text-navy hover:bg-sky-100"
                    }`}
                  >
                    {t("booking.tabWalkIn")}
                  </button>
                  <button
                    type="button"
                    onClick={() => setStaffTab("existing")}
                    className={`rounded-full px-4 py-1.5 text-xs font-semibold cursor-pointer ${
                      staffTab === "existing"
                        ? "bg-primary text-white"
                        : "bg-sky-50 text-navy hover:bg-sky-100"
                    }`}
                  >
                    {t("booking.tabExisting")}
                  </button>
                </div>

                {staffTab === "walkin" ? (
                  <form
                    onSubmit={walkInForm.handleSubmit(handleWalkInSubmit)}
                    className="space-y-3 rounded-2xl border border-blue-100 bg-sky-50/40 p-4"
                  >
                    {walkInError && (
                      <p className="text-xs font-semibold text-danger">
                        {walkInError}
                      </p>
                    )}
                    <div className="grid gap-3 sm:grid-cols-2">
                      <Input
                        label={t("booking.walkInNameLabel")}
                        placeholder={t("booking.walkInNamePlaceholder")}
                        error={walkInForm.formState.errors.fullName?.message}
                        required
                        {...walkInForm.register("fullName")}
                      />
                      <Input
                        label={t("booking.walkInPhoneLabel")}
                        placeholder="+251 91 000 0000"
                        error={walkInForm.formState.errors.phoneNumber?.message}
                        required
                        {...walkInForm.register("phoneNumber")}
                      />
                      <Input
                        label={t("booking.walkInDobLabel")}
                        type="date"
                        max={todayInClinic()}
                        error={walkInForm.formState.errors.dateOfBirth?.message}
                        {...walkInForm.register("dateOfBirth")}
                      />
                      <Select
                        label={t("booking.walkInGenderLabel")}
                        error={walkInForm.formState.errors.gender?.message}
                        {...walkInForm.register("gender")}
                      >
                        {GENDER_OPTIONS.map((opt) => (
                          <option key={opt.value || "skip"} value={opt.value}>
                            {opt.label}
                          </option>
                        ))}
                      </Select>
                    </div>
                    <Button
                      type="submit"
                      variant="secondary"
                      size="sm"
                      loading={walkInForm.formState.isSubmitting}
                    >
                      {t("booking.saveWalkInBtn")}
                    </Button>
                  </form>
                ) : (
                  <div className="space-y-3 rounded-2xl border border-blue-100 bg-sky-50/40 p-4">
                    <div className="relative">
                      <input
                        type="search"
                        value={existingFilter}
                        onChange={(e) => setExistingFilter(e.target.value)}
                        placeholder={t("booking.existingFilterPlaceholder")}
                        aria-label={t("booking.existingFilterPlaceholder")}
                        className="w-full rounded-xl border border-blue-100 bg-white py-2 pr-9 pl-3.5 text-sm text-navy"
                      />
                      <Search
                        className="pointer-events-none absolute top-1/2 right-3 h-4 w-4 -translate-y-1/2 text-muted"
                        aria-hidden="true"
                      />
                    </div>
                    {staffAppointmentsQuery.isLoading ? (
                      <Skeleton className="h-24 w-full" />
                    ) : existingPatients.length === 0 ? (
                      <p className="text-xs text-muted">
                        {t("booking.existingEmpty")}
                      </p>
                    ) : (
                      <div className="max-h-48 space-y-1.5 overflow-y-auto">
                        {existingPatients.map((p) => {
                          const selected =
                            staffSelectedPatient?.patientId === p.patientId;
                          return (
                            <button
                              key={p.patientId}
                              type="button"
                              onClick={() => setStaffSelectedPatient(p)}
                              className={`flex w-full items-center justify-between rounded-xl border px-3 py-2 text-left text-sm cursor-pointer ${
                                selected
                                  ? "border-primary bg-white font-bold text-primary"
                                  : "border-blue-100 bg-white text-navy hover:bg-sky-50"
                              }`}
                            >
                              <span>{p.patientName}</span>
                              {selected && (
                                <span className="text-xs">
                                  {t("booking.existingSelected")}
                                </span>
                              )}
                            </button>
                          );
                        })}
                      </div>
                    )}
                  </div>
                )}
              </div>
            )}

            <Textarea
              label={t("booking.reasonLabel")}
              placeholder={t("booking.reasonPlaceholder")}
              maxLength={500}
              value={visitReason}
              onChange={(e) => setVisitReason(e.target.value)}
              hint={t("booking.reasonCount", { count: visitReason.length })}
            />
          </div>
        )}

        {step === 4 && activeDoctor && selectedSlot && (
          <ReviewStep
            doctorName={activeDoctor.fullName}
            specialtyName={activeDoctor.specialtyName}
            selectedDate={selectedDate}
            slot={selectedSlot}
            patientLabel={patientLabel}
            visitReason={visitReason}
            errorMessage={confirmError}
            submitting={submitting}
            onConfirm={handleConfirm}
          />
        )}
      </div>

      <div className="mt-6 flex items-center justify-between gap-3 border-t border-blue-100 pt-5">
        <Button
          type="button"
          variant="ghost"
          size="md"
          disabled={step === 1}
          onClick={() => {
            setConfirmError("");
            setStep((s) => Math.max(1, s - 1));
          }}
        >
          {t("booking.backBtn")}
        </Button>

        {step < 4 && (
          <Button
            type="button"
            variant="primary"
            size="md"
            rightArrow
            disabled={
              (step === 1 && !canProceedStep1) ||
              (step === 2 && !canProceedStep2) ||
              (step === 3 && !canProceedStep3)
            }
            onClick={() => setStep((s) => Math.min(4, s + 1))}
          >
            {t("booking.continueBtn")}
          </Button>
        )}
      </div>
    </div>
  );
}
