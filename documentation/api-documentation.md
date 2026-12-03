# Clinic and Patient Appointment System — API Documentation

**Base URL (Development):** `http://localhost:5256` (or `https://localhost:7127`)  
**Swagger UI:** `GET /swagger`  
**OpenAPI Spec:** `GET /swagger/v1/swagger.json`

## Authentication & Security

- **Transport:** `POST /api/auth/register` and `POST /api/auth/login` issue a signed JWT stored in an `httpOnly` cookie (`clinic_auth_token`, `SameSite=Lax`). Clients may also pass `Authorization: Bearer <token>`.
- **Roles:** `Patient`, `Doctor`, `Receptionist`, `Admin`.
- **Deactivation:** Disabled accounts (`IsActive = false`) are rejected during login (`403`) and on token validation (`401`).
- **Privacy (BR-11):** Medical visit notes (`VisitNotes`) and `VisitSummary` fields are readable **only** by the treating `Doctor` and the owning `Patient`. `Receptionist` and `Admin` are denied (`403`).
- **Standard Error Responses:**
  - `400 Bad Request` — Validation or business-rule error (`{ "message": "..." }` or `ValidationProblemDetails`)
  - `401 Unauthorized` — Missing, expired, invalid, or deactivated-user token (`{ "message": "..." }`)
  - `403 Forbidden` — Authenticated user lacks required role or resource ownership (`{ "message": "..." }`)
  - `404 Not Found` — Resource does not exist
  - `409 Conflict` — Duplicate email/specialty, schedule overlap, or simultaneous double-booking
  - `500 Internal Server Error` — Safe generic error via `GlobalExceptionHandler`

---

## 1. Authentication (`/api/auth`)

| Method | Route | Access | Description |
|---|---|---|---|
| `POST` | `/api/auth/register` | Anonymous | Self-register a `Patient` account (creates `User` + `Patient`) and set `httpOnly` cookie |
| `POST` | `/api/auth/login` | Anonymous | Authenticate any role (`Patient`, `Doctor`, `Receptionist`, `Admin`) and set `httpOnly` cookie |
| `POST` | `/api/auth/logout` | Anonymous | Clear `httpOnly` authentication cookie and record logout audit log |
| `GET` | `/api/auth/me` | Authenticated | Return current user profile (`UserId`, `FullName`, `Email`, `PhoneNumber`, `Role`, `IsActive`) |

---

## 2. Staff Management (`/api/staff`)

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/staff?role=` | `Admin` | List non-patient staff accounts (`Receptionist`, `Admin`, `Doctor`) |
| `POST` | `/api/staff` | `Admin` | Create a `Receptionist` or `Admin` account |
| `PATCH` | `/api/staff/{userId}/status` | `Admin` | Enable or disable a user account (`IsActive`); Admins cannot disable themselves |

---

## 3. Patient Management (`/api/patients`)

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/patients/me` | `Patient` | View logged-in patient's profile |
| `PUT` | `/api/patients/me` | `Patient` | Update logged-in patient's profile (syncs `Patient` and `User`) |
| `POST` | `/api/patients/walk-in` | `Receptionist` | Register a walk-in patient without a login account (`UserId = null`) |
| `GET` | `/api/patients/{patientId}` | `Patient` (self/dependent), `Doctor` (assigned), `Receptionist`, `Admin` | View patient details |
| `GET` | `/api/patients/me/dependents` | `Patient` | List logged-in guardian's dependents |
| `POST` | `/api/patients/me/dependents` | `Patient` | Add a dependent under the logged-in guardian |
| `PUT` | `/api/patients/me/dependents/{dependentId}` | `Patient` | Update a managed dependent |
| `DELETE` | `/api/patients/me/dependents/{dependentId}` | `Patient` | Remove dependent link (blocked if active appointments exist; preserves `Patient` history) |
| `GET` | `/api/patients/me/visit-history` | `Patient` | View own visit history including `VisitSummary` |
| `GET` | `/api/patients/{patientId}/visit-history` | `Patient` (self/dependent), `Doctor` (assigned), `Receptionist`, `Admin` | View visit history (`VisitSummary` omitted for `Receptionist`/`Admin` and other doctors) |

---

## 4. Specialties (`/api/specialties`)

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/specialties?includeInactive=false` | Public (`includeInactive` Admin-only) | List medical specialties |
| `GET` | `/api/specialties/{specialtyId}` | Public | View specialty details and `DoctorCount` |
| `POST` | `/api/specialties` | `Admin` | Create a specialty (unique name) |
| `PUT` | `/api/specialties/{specialtyId}` | `Admin` | Update a specialty |
| `PATCH` | `/api/specialties/{specialtyId}/deactivate` | `Admin` | Soft-deactivate a specialty |
| `DELETE` | `/api/specialties/{specialtyId}` | `Admin` | Delete unused specialty, or deactivate automatically if assigned to doctors |

---

## 5. Doctors, Schedules & Availability (`/api/doctors`)

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/doctors?name=&specialtyId=&includeInactive=false` | Public (`includeInactive` Admin-only) | Search doctors by name and/or filter by specialty |
| `GET` | `/api/doctors/{doctorId}` | Public (contact fields Admin/self-only) | View doctor details |
| `POST` | `/api/doctors` | `Admin` | Create doctor `User` account and `Doctor` profile |
| `PUT` | `/api/doctors/{doctorId}` | `Admin` (all fields), `Doctor` (own bio/contact only) | Update doctor profile |
| `GET` | `/api/doctors/{doctorId}/schedules?includeInactive=false` | `Doctor` (own), `Admin` (all) | List weekly working schedules |
| `POST` | `/api/doctors/{doctorId}/schedules` | `Doctor` (own), `Admin` (all) | Add weekly schedule block (validates times, duration, and overlap) |
| `PUT` | `/api/doctors/{doctorId}/schedules/{scheduleId}` | `Doctor` (own), `Admin` (all) | Update weekly schedule block |
| `DELETE` | `/api/doctors/{doctorId}/schedules/{scheduleId}` | `Doctor` (own), `Admin` (all) | Remove weekly schedule block |
| `GET` | `/api/doctors/{doctorId}/days-off` | `Doctor` (own), `Admin` (all) | List doctor days off |
| `POST` | `/api/doctors/{doctorId}/days-off` | `Doctor` (own), `Admin` (all) | Add leave range and list affected active appointments |
| `DELETE` | `/api/doctors/{doctorId}/days-off/{dayOffId}` | `Doctor` (own), `Admin` (all) | Remove a day off |
| `GET` | `/api/doctors/{doctorId}/agenda/daily?date=` | `Doctor` (own), `Admin` (all) | Daily agenda with schedules, leave, and appointments |
| `GET` | `/api/doctors/{doctorId}/agenda/weekly?weekStartDate=` | `Doctor` (own), `Admin` (all) | 7-day weekly agenda |
| `GET` | `/api/doctors/me/agenda/daily` & `/weekly` | `Doctor` | Convenience endpoints for logged-in doctor's agendas |
| `GET` | `/api/doctors/{doctorId}/available-slots?date=YYYY-MM-DD&patientId=` | Public (`patientId` requires owner/dependent/staff auth) | Calculate free UTC slots (respects working hours, duration, days off, past dates, 60-day limit, doctor & patient overlaps) |

---

## 6. Appointments (`/api/appointments`)

| Method | Route | Access | Description |
|---|---|---|---|
| `POST` | `/api/appointments` | `Patient` (self/dependent), `Receptionist`, `Admin`, `Doctor` (follow-up for own patient) | Book a slot inside a transaction with double-booking prevention |
| `GET` | `/api/appointments?status=&doctorId=&patientId=&fromUtc=&toUtc=` | Authenticated (role-scoped) | List appointments (`Patient` own/dependents, `Doctor` assigned, Staff clinic-wide) |
| `GET` | `/api/appointments/{appointmentId}` | Authorized owner/doctor/staff | View single appointment details |
| `POST` | `/api/appointments/{appointmentId}/cancel` | `Patient` (>2h cutoff), `Doctor` (reason required), `Receptionist`, `Admin` | Cancel a `Confirmed` appointment and notify patient |
| `POST` | `/api/appointments/{appointmentId}/reschedule` | `Patient` (>2h cutoff), `Receptionist`, `Admin` | Cancel old appointment and create linked replacement (`RescheduledFromId`) |
| `POST` | `/api/appointments/{appointmentId}/check-in` | `Receptionist` | Transition `Confirmed → CheckedIn` |
| `POST` | `/api/appointments/{appointmentId}/complete` | `Doctor` (assigned) | Transition `CheckedIn → Completed` |
| `POST` | `/api/appointments/{appointmentId}/no-show` | `Doctor` (assigned) | Transition `Confirmed → NoShow` |

---

## 7. Visit Notes (`/api/visit-notes`)

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/visit-notes/me` | `Doctor`, `Patient` (**excludes** `Receptionist`/`Admin`) | List own visit notes |
| `GET` | `/api/visit-notes/{visitNoteId}` | Treating `Doctor` or owning `Patient` | Read visit note by ID |
| `GET` | `/api/visit-notes/by-appointment/{appointmentId}` | Treating `Doctor` or owning `Patient` | Read visit note by appointment ID |
| `POST` | `/api/visit-notes` | Treating `Doctor` | Create note for a `Completed` appointment |
| `PUT` | `/api/visit-notes/{visitNoteId}` | Treating `Doctor` | Update own visit note |

---

## 8. Notifications (`/api/notifications`)

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/notifications/me` | `Patient` | View Email/SMS notification history for self and dependents |
| `GET` | `/api/notifications/appointment/{appointmentId}` | Authorized owner/doctor/staff | View notifications for an appointment |
| `POST` | `/api/notifications/process-due` | `Admin` | Manually process due scheduled notifications (e.g., 24-hour reminders) |

---

## 9. Audit Logs & Reports (`/api/audit-logs`, `/api/reports`)

| Method | Route | Access | Description |
|---|---|---|---|
| `GET` | `/api/audit-logs?userId=&action=&entityName=&entityId=&fromUtc=&toUtc=&page=1&pageSize=50` | `Admin` | Query paginated audit logs |
| `GET` | `/api/reports/summary?fromDate=&toDate=&doctorId=` | `Admin` | Full summary (appointments/day, busiest doctors, cancellation rate, no-show rate, new patients) |
| `GET` | `/api/reports/appointments-per-day` | `Admin` | Daily appointment counts broken down by status |
| `GET` | `/api/reports/busiest-doctors` | `Admin` | Doctors ranked by appointment volume |
| `GET` | `/api/reports/new-patients` | `Admin` | Daily count of newly registered/walk-in patients |
