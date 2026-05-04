# Workforce Scheduler

A full-stack workforce scheduling application that lets managers build weekly shift calendars, and employees request time off. Built with React, ASP.NET Core 10, and MySQL.

---

## Project Description

Corner Bistro (the demo tenant) is a restaurant. Managers log in to:

- Build a weekly shift calendar (drag-to-create, click-to-edit)
- Assign employees to shifts by department
- Review and approve/reject time-off requests

Employees log in to:

- See their own upcoming shifts
- Submit time-off requests (vacation, sick, personal, unpaid)
- Track the status of their requests

The system enforces scheduling rules automatically: it blocks overlapping shifts for the same employee and prevents scheduling shifts during approved time-off windows.

---

## Tech Stack

| Layer    | Technology                               |
|----------|------------------------------------------|
| Frontend | React 19 + Vite 7                        |
| API      | ASP.NET Core 10 (C#) — RESTful JSON API  |
| Database | MySQL 8+ (`scheduledb`)                  |
| Security | PBKDF2-SHA256 password hashing (100 000 iterations) |

---

## How to Run

### Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org) and npm
- MySQL 8+ running locally on port 3306

### 1 — Set up the database

```sql
-- In your MySQL client run schema.sql, then seed.sql
source /path/to/schema.sql
source /path/to/seed.sql
```

Or from a shell:

```bash
mysql -u root -p < schema.sql
mysql -u root -p < seed.sql
```

### 2 — Configure the connection string (user secrets)

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Server=localhost;Port=3306;Database=scheduledb;User ID=root;Password=YOUR_PASSWORD;SslMode=Preferred;Allow User Variables=true;" \
  --project Database_Final.Server
```

> Do **not** put the real password in `appsettings.json` before committing.

### 3 — Install frontend dependencies

```bash
cd database_final.client
npm install
```

### 4 — Run the application

Open the solution in Visual Studio and press **F5**, or from the command line:

```powershell
dotnet run --project Database_Final.Server
```

The API starts on `https://localhost:7032`. The React dev server (via SPA proxy) opens on `https://localhost:61628`.

---

## Default Test Accounts

All accounts use password **`Password123!`**

| Email                       | Role             | Notes                              |
|-----------------------------|------------------|------------------------------------|
| admin@cornerbistro.com      | Admin + Manager  | Full access; can create shifts     |
| bob@cornerbistro.com        | Manager          | Can create shifts, approve time-off|
| carol@cornerbistro.com      | Employee         | Cross-trained in 2 departments     |
| dave@cornerbistro.com       | Employee         | Has a pending sick-day request     |
| eve@cornerbistro.com        | Employee         | Has a rejected personal-day request|
| frank@cornerbistro.com      | Employee         | Has a cancelled vacation request   |

---

## Database Design

### Entity-Relationship Overview

```
Business ──< Department ──< JobRole
    │               │
    └──< User ──────┴──< Employment >── EmploymentPermission
                                │
                       ScheduleEvent
                       TimeOffRequest
```

### Tables (8 total)

| Table                | Description                                        |
|----------------------|----------------------------------------------------|
| `Business`           | Top-level tenant; all data is scoped to a business |
| `User`               | Employee / manager belonging to one Business       |
| `Department`         | Operational group within a business                |
| `JobRole`            | A role within a Department (e.g., "Line Cook")     |
| `Employment`         | **Many-to-many bridge** — links User ↔ Department/JobRole |
| `EmploymentPermission` | **Many-to-many** — one Employment can hold multiple roles (ADMIN, MANAGER, EMPLOYEE) |
| `ScheduleEvent`      | A shift or leave block tied to one Employment      |
| `TimeOffRequest`     | An employee's time-away request with approval workflow |

### Key Constraints

- **PRIMARY KEY** on every table
- **FOREIGN KEY** with `ON DELETE CASCADE` where appropriate (e.g., deleting a user cascades to their Employment records)
- **UNIQUE** index on `User.email`
- **CHECK** constraints: `end_datetime > start_datetime`, `end_date >= start_date`, `work_week_start_day BETWEEN 0 AND 6`, `pay_rate >= 0`, `default_hours_per_week BETWEEN 0 AND 168`
- **ENUM** columns for all finite-value fields (type, status, pay_type, role) rather than unconstrained VARCHAR

### Indexes

| Index                        | Rationale                                    |
|------------------------------|----------------------------------------------|
| `User(business_id)`          | Every query filters by business              |
| `Employment(user_id)`        | Look up employments for a user               |
| `Employment(status, dept_id)`| Active-employee-per-department filter        |
| `ScheduleEvent(employment_id, start, end)` | Date-range shift queries     |
| `ScheduleEvent(status)`      | Filter out CANCELLED events                  |
| `TimeOffRequest(employment_id)` | Look up requests per employee             |
| `TimeOffRequest(status)`     | Fetch only APPROVED requests for conflict check |

---

## API Endpoints

### Auth — `/api/auth`
| Method | Path       | Description                        |
|--------|------------|------------------------------------|
| POST   | /login     | Authenticate; returns user profile |
| POST   | /register  | Create a new account               |
| GET    | /me        | Return the current user's profile  |

### Schedule — `/api/schedule`
| Method | Path             | Description                             |
|--------|------------------|-----------------------------------------|
| GET    | /events          | Fetch shifts for a date range           |
| GET    | /employments     | List team members (manager only)        |
| POST   | /events          | Create a shift (manager only)           |
| PUT    | /events/{id}     | Edit a shift (manager only)             |
| DELETE | /events/{id}     | Cancel a shift (manager only)           |

### Time Off — `/api/timeoff`
| Method | Path                    | Description                              |
|--------|-------------------------|------------------------------------------|
| GET    | /requests               | List requests (all statuses, filterable) |
| POST   | /requests               | Submit a new request                     |
| PATCH  | /requests/{id}/approve  | Approve (manager only)                   |
| PATCH  | /requests/{id}/reject   | Reject (manager only)                    |
| PATCH  | /requests/{id}/cancel   | Cancel (request owner only)              |

### Reports — `/api/reports` (manager only)
| Method | Path                | Description                             |
|--------|---------------------|-----------------------------------------|
| GET    | /weekly-hours       | Scheduled hours per employee this week  |
| GET    | /unscheduled        | Employees with no shifts in date range  |
| GET    | /timeoff-conflicts  | Pending requests that conflict with shifts |
| GET    | /coverage           | Department headcount + hours summary    |
| GET    | /timeoff-summary    | Request counts by type and status (CTE) |

---

## Security Notes

- Passwords hashed with **PBKDF2-SHA256** (100 000 iterations, 16-byte random salt, 32-byte key).
- All SQL uses **parameterized queries** via `MySqlConnector` — no string concatenation, no SQL injection risk.
- Connection string stored in **.NET user-secrets** (not committed to the repository).
- Input validated in the service layer before reaching the database (type allow-lists, date-range checks, active-employment checks).
- Business-scoping on every query prevents one tenant from reading another's data.
- Role-based authorization: schedule mutation and report endpoints require MANAGER or ADMIN role checked via database lookup.

---

## Testing

Sample data from `seed.sql` covers the main workflows:

| Scenario                                  | How to verify                                   |
|-------------------------------------------|-------------------------------------------------|
| Manager creates a shift                   | Log in as `admin@cornerbistro.com`, open the calendar, drag a new shift |
| Shift overlap is rejected                 | Try to create a second shift that overlaps an existing one |
| Time-off blocks scheduling                | Carol has an approved vacation May 5-9; try to schedule her a shift then |
| Time-off approval flow                    | Log in as Bob, open Pending Approvals, approve Dave's sick day |
| Employee sees only own shifts             | Log in as `frank@cornerbistro.com` — only Frank's shifts are visible |
| Cross-trained employee                    | Carol appears in both Front of House and Kitchen shift lists |

---

## Project Structure

```
Database_Final/
├── schema.sql                     ← DDL: CREATE TABLE + constraints + indexes
├── seed.sql                       ← Sample data for development and demos
├── Database_Final.Server/         ← ASP.NET Core API
│   ├── Features/
│   │   ├── Auth/                  ← Login, register, session
│   │   ├── Schedule/              ← Shift CRUD + overlap detection
│   │   ├── TimeOff/               ← Request submission + approval workflow
│   │   ├── Reports/               ← Manager reports (hours, coverage, time-off summary)
│   │   └── Common/                ← Permission checks (role + ownership)
│   ├── Security/                  ← PBKDF2 hasher + verifier
│   └── Infrastructure/            ← Global exception middleware
└── database_final.client/         ← React + Vite frontend
    └── src/
        ├── components/            ← UI components (calendar, panels, forms)
        ├── hooks/                 ← useSchedulerData, useSessionState
        └── utils/                 ← date helpers, calendar layout engine
```
