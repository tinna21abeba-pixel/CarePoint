# Clinic and Patient Appointment System

## Project Documentation

Welcome to the technical documentation of the Clinic and Patient Appointment System.

This folder contains the project requirements, system design, database structure, API documentation, development plan, and testing information.

## Documentation Contents

| No. | Document | Description |

 | [Requirements](requirements.md) | Functional and non-functional requirements |
|| [User Stories](03-User-Stories.md) | User stories and acceptance criteria |

| 05 | [Database Design](05-Database-Design.md) | ERD, database entities, fields, and relationships |
| 06 | [API Documentation](06-API-Documentation.md) | API endpoints and request/response information |

| 08 | [Testing Plan](08-Testing-Plan.md) | Testing strategy and test cases |

## Technology Stack

| Component | Technology |
|---|---|
| Frontend | Next.js |
| Backend | ASP.NET Core Web API (.NET 8) |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| PostgreSQL Provider | Npgsql |
| API Documentation | Swagger |
| Version Control | Git and GitHub |

## System User Roles

The system supports four user roles:

1. **Patient** – Searches doctors, books appointments, and manages personal appointments.
2. **Doctor** – Manages schedules, views appointments, and writes private visit notes.
3. **Receptionist** – Registers walk-in patients and manages appointments.
4. **Admin** – Manages doctors, specialties, staff accounts, schedules, and reports.

## Project Status

Development is organized into phases.

| Phase | Description | Status |
|---|---|---|
| 1 | Requirements and planning | Completed |
| 2 | Database design | Initial design |
| 3 | Backend setup | Pending |
| 4 | Authentication and authorization | Pending |
| 5 | Patient management | Pending |
| 6 | Doctor and schedule management | Pending |
| 7 | Appointment management | Pending |
| 8 | Notifications and reports | Pending |
| 9 | Frontend development | Pending |
| 10 | Testing and deployment | Pending |

Update this table as development progresses.

## Important Business Rules

- Prevent overlapping appointments.
- Patients cannot book appointments in the past.
- Patients can book up to 60 days ahead.
- Patients can cancel or reschedule up to two hours before an appointment.
- Appointment times are stored in UTC.
- Patient records and appointment history must be preserved.
- Only the treating doctor and the patient can read visit notes.

## Main Objective

Build a secure, reliable, and user-friendly clinic management system that simplifies patient registration, doctor scheduling, appointment booking, and clinic operations.