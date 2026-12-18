import { z } from "zod";
import { todayInClinic } from "./time";

export const PASSWORD_REGEX = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$/;
export const PASSWORD_MESSAGE =
  "At least 8 characters with uppercase, lowercase and a number";

export const GENDER_OPTIONS = [
  { value: "", label: "Prefer not to say / Skip" },
  { value: "Male", label: "Male" },
  { value: "Female", label: "Female" },
  { value: "Other", label: "Other" },
  { value: "PreferNotToSay", label: "Prefer not to say" },
];

const optionalGenderSchema = z
  .enum(["", "Male", "Female", "Other", "PreferNotToSay"])
  .optional()
  .transform((val) => (val ? val : undefined));

const notFutureDateSchema = (requiredMessage) =>
  z
    .string()
    .trim()
    .min(1, requiredMessage)
    .refine((val) => /^\d{4}-\d{2}-\d{2}$/.test(val), "Enter a valid date")
    .refine(
      (val) => val <= todayInClinic(),
      "Date of birth cannot be in the future"
    );

const optionalNotFutureDateSchema = z
  .string()
  .trim()
  .optional()
  .refine(
    (val) => !val || /^\d{4}-\d{2}-\d{2}$/.test(val),
    "Enter a valid date"
  )
  .refine(
    (val) => !val || val <= todayInClinic(),
    "Date of birth cannot be in the future"
  )
  .transform((val) => (val ? val : undefined));

export const loginSchema = z.object({
  email: z.string().trim().email("Enter a valid email address").max(255),
  password: z.string().min(1, "Password is required"),
});

export const registerSchema = z
  .object({
    fullName: z
      .string()
      .trim()
      .min(2, "Full name must be at least 2 characters")
      .max(150, "Full name must be at most 150 characters"),
    email: z.string().trim().email("Enter a valid email address").max(255),
    phoneNumber: z
      .string()
      .trim()
      .min(5, "Phone number is required")
      .max(30, "Phone number must be at most 30 characters"),
    dateOfBirth: notFutureDateSchema("Date of birth is required"),
    gender: optionalGenderSchema,
    password: z.string().regex(PASSWORD_REGEX, PASSWORD_MESSAGE),
    confirmPassword: z.string().min(1, "Please confirm your password"),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"],
  });

export const patientProfileSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, "Full name must be at least 2 characters")
    .max(150, "Full name must be at most 150 characters"),
  phoneNumber: z
    .string()
    .trim()
    .min(5, "Phone number is required")
    .max(30, "Phone number must be at most 30 characters"),
  dateOfBirth: notFutureDateSchema("Date of birth is required"),
  gender: optionalGenderSchema,
});

export const dependentSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, "Full name must be at least 2 characters")
    .max(150, "Full name must be at most 150 characters"),
  relationship: z
    .string()
    .trim()
    .min(2, "Relationship must be at least 2 characters")
    .max(50, "Relationship must be at most 50 characters"),
  phoneNumber: z
    .string()
    .trim()
    .max(30, "Phone number must be at most 30 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  dateOfBirth: optionalNotFutureDateSchema,
  gender: optionalGenderSchema,
});

export const walkInPatientSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, "Full name must be at least 2 characters")
    .max(150, "Full name must be at most 150 characters"),
  phoneNumber: z
    .string()
    .trim()
    .min(5, "Phone number is required")
    .max(30, "Phone number must be at most 30 characters"),
  dateOfBirth: optionalNotFutureDateSchema,
  gender: optionalGenderSchema,
});

export const DAYS_OF_WEEK = [
  "Monday",
  "Tuesday",
  "Wednesday",
  "Thursday",
  "Friday",
  "Saturday",
  "Sunday",
];

const optionalAbsoluteUrlSchema = z
  .string()
  .trim()
  .max(500, "Photo URL must be at most 500 characters")
  .optional()
  .refine(
    (val) => !val || /^(https?:\/\/.+|\/api\/uploads\/.+|\/images\/.+)$/i.test(val),
    "Upload an image or enter a valid photo URL"
  )
  .transform((val) => (val ? val : undefined));

export const scheduleSchema = z
  .object({
    dayOfWeek: z.enum([
      "Sunday",
      "Monday",
      "Tuesday",
      "Wednesday",
      "Thursday",
      "Friday",
      "Saturday",
    ]),
    startTime: z.string().min(1, "Start time is required"),
    endTime: z.string().min(1, "End time is required"),
    appointmentDuration: z.coerce
      .number()
      .int("Must be a whole number")
      .min(5, "Minimum duration is 5 minutes")
      .max(240, "Maximum duration is 240 minutes"),
    isActive: z.boolean().default(true),
  })
  .refine((data) => data.endTime > data.startTime, {
    message: "End time must be after start time",
    path: ["endTime"],
  });

export const dayOffSchema = z
  .object({
    startDate: z.string().min(1, "Start date is required"),
    endDate: z.string().min(1, "End date is required"),
    reason: z
      .string()
      .trim()
      .max(250, "Reason must be at most 250 characters")
      .optional()
      .transform((val) => (val ? val : undefined)),
  })
  .refine((data) => data.endDate >= data.startDate, {
    message: "End date must be on or after start date",
    path: ["endDate"],
  });

export const doctorProfileSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, "Full name must be at least 2 characters")
    .max(150, "Full name must be at most 150 characters"),
  phoneNumber: z
    .string()
    .trim()
    .max(30, "Phone number must be at most 30 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  bio: z
    .string()
    .trim()
    .max(2000, "Bio must be at most 2000 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  photoUrl: optionalAbsoluteUrlSchema,
});

export const createDoctorAdminSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, "Full name must be at least 2 characters")
    .max(150, "Full name must be at most 150 characters"),
  email: z.string().trim().email("Enter a valid email address").max(255),
  phoneNumber: z
    .string()
    .trim()
    .max(30, "Phone number must be at most 30 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  password: z.string().regex(PASSWORD_REGEX, PASSWORD_MESSAGE),
  specialtyId: z.string().min(1, "Specialty is required"),
  bio: z
    .string()
    .trim()
    .max(2000, "Bio must be at most 2000 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  photoUrl: optionalAbsoluteUrlSchema,
});

export const updateDoctorAdminSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, "Full name must be at least 2 characters")
    .max(150, "Full name must be at most 150 characters"),
  phoneNumber: z
    .string()
    .trim()
    .max(30, "Phone number must be at most 30 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  specialtyId: z.string().min(1, "Specialty is required"),
  bio: z
    .string()
    .trim()
    .max(2000, "Bio must be at most 2000 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  photoUrl: optionalAbsoluteUrlSchema,
  isActive: z.boolean().default(true),
});

export const specialtySchema = z.object({
  name: z
    .string()
    .trim()
    .min(2, "Name must be at least 2 characters")
    .max(100, "Name must be at most 100 characters"),
  description: z
    .string()
    .trim()
    .max(1000, "Description must be at most 1000 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  isActive: z.boolean().optional(),
});

export const createStaffSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(2, "Full name must be at least 2 characters")
    .max(150, "Full name must be at most 150 characters"),
  email: z.string().trim().email("Enter a valid email address").max(255),
  phoneNumber: z
    .string()
    .trim()
    .max(30, "Phone number must be at most 30 characters")
    .optional()
    .transform((val) => (val ? val : undefined)),
  password: z.string().regex(PASSWORD_REGEX, PASSWORD_MESSAGE),
  role: z.enum(["Receptionist", "Admin"]),
});

export const visitNoteSchema = z.object({
  note: z
    .string()
    .trim()
    .min(1, "Visit note cannot be empty")
    .max(4000, "Visit note must be at most 4000 characters"),
});

export function applyApiFieldErrors(error, setError) {
  if (!error || !error.fieldErrors || typeof error.fieldErrors !== "object") {
    return;
  }
  for (const [field, msg] of Object.entries(error.fieldErrors)) {
    if (field && msg) {
      setError(field, { type: "server", message: String(msg) });
    }
  }
}
