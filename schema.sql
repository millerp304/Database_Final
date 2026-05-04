-- ============================================================
-- Workforce Scheduler — Database Schema (DDL)
-- Engine: MySQL 8+
-- Database: scheduledb
-- ============================================================

CREATE DATABASE IF NOT EXISTS scheduledb
    DEFAULT CHARACTER SET utf8mb4
    DEFAULT COLLATE utf8mb4_unicode_ci;

USE scheduledb;

-- ============================================================
-- Business
-- Top-level tenant. Every other record is scoped to a business.
-- ============================================================
CREATE TABLE Business (
    id                   INT           NOT NULL AUTO_INCREMENT,
    name                 VARCHAR(255)  NOT NULL,
    timezone             VARCHAR(64)   NOT NULL DEFAULT 'America/Chicago',
    work_week_start_day  TINYINT       NOT NULL DEFAULT 0,
    PRIMARY KEY (id),
    CONSTRAINT chk_business_week_start CHECK (work_week_start_day BETWEEN 0 AND 6)
);

-- ============================================================
-- User
-- An employee, manager, or admin who belongs to one Business.
-- ============================================================
CREATE TABLE `User` (
    id            INT           NOT NULL AUTO_INCREMENT,
    business_id   INT           NOT NULL,
    email         VARCHAR(255)  NOT NULL,
    password_hash VARCHAR(512)  NOT NULL,
    first_name    VARCHAR(100)  NOT NULL,
    last_name     VARCHAR(100)  NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT uq_user_email    UNIQUE      (email),
    CONSTRAINT fk_user_business FOREIGN KEY (business_id)
        REFERENCES Business (id) ON DELETE RESTRICT ON UPDATE CASCADE
);

-- Index speeds up the frequent "WHERE u.business_id = ?" filter
CREATE INDEX idx_user_business_id ON `User` (business_id);

-- ============================================================
-- Department
-- An operational group within a business (e.g., "Front of House").
-- ============================================================
CREATE TABLE Department (
    id           INT           NOT NULL AUTO_INCREMENT,
    business_id  INT           NOT NULL,
    name         VARCHAR(255)  NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT fk_department_business FOREIGN KEY (business_id)
        REFERENCES Business (id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE INDEX idx_department_business_id ON Department (business_id);

-- ============================================================
-- JobRole
-- A specific role inside a Department (e.g., "Line Cook").
-- ============================================================
CREATE TABLE JobRole (
    id             INT           NOT NULL AUTO_INCREMENT,
    department_id  INT           NOT NULL,
    name           VARCHAR(255)  NOT NULL,
    PRIMARY KEY (id),
    CONSTRAINT fk_jobrole_department FOREIGN KEY (department_id)
        REFERENCES Department (id) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE INDEX idx_jobrole_department_id ON JobRole (department_id);

-- ============================================================
-- Employment   *** MANY-TO-MANY bridge ***
-- Connects a User to a Department + JobRole combination.
-- One user may have multiple employment records (e.g., a cook
-- who also works as a dishwasher in the same business).
-- ============================================================
CREATE TABLE Employment (
    id                     INT              NOT NULL AUTO_INCREMENT,
    user_id                INT              NOT NULL,
    department_id          INT              NOT NULL,
    job_role_id            INT              NOT NULL,
    default_hours_per_week DECIMAL(5, 2)    NOT NULL DEFAULT 40.00,
    pay_rate               DECIMAL(10, 2)   NOT NULL DEFAULT 0.00,
    pay_type               ENUM('HOURLY', 'SALARY')   NOT NULL DEFAULT 'HOURLY',
    status                 ENUM('ACTIVE', 'INACTIVE') NOT NULL DEFAULT 'ACTIVE',
    PRIMARY KEY (id),
    CONSTRAINT fk_employment_user       FOREIGN KEY (user_id)       REFERENCES `User`    (id) ON DELETE CASCADE  ON UPDATE CASCADE,
    CONSTRAINT fk_employment_department FOREIGN KEY (department_id) REFERENCES Department(id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_employment_jobrole    FOREIGN KEY (job_role_id)   REFERENCES JobRole   (id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT chk_employment_hours     CHECK (default_hours_per_week BETWEEN 0 AND 168),
    CONSTRAINT chk_employment_pay_rate  CHECK (pay_rate >= 0)
);

CREATE INDEX idx_employment_user_id       ON Employment (user_id);
CREATE INDEX idx_employment_department_id ON Employment (department_id);
-- Composite index for the common "active employees in a business" query
CREATE INDEX idx_employment_status_dept   ON Employment (status, department_id);

-- ============================================================
-- EmploymentPermission   *** MANY-TO-MANY ***
-- An employment record may carry multiple permission roles
-- (e.g., ADMIN + MANAGER). Composite PK prevents duplicates.
-- ============================================================
CREATE TABLE EmploymentPermission (
    employment_id  INT                                      NOT NULL,
    role           ENUM('ADMIN', 'MANAGER', 'EMPLOYEE')     NOT NULL DEFAULT 'EMPLOYEE',
    PRIMARY KEY (employment_id, role),
    CONSTRAINT fk_permission_employment FOREIGN KEY (employment_id)
        REFERENCES Employment (id) ON DELETE CASCADE ON UPDATE CASCADE
);

-- ============================================================
-- ScheduleEvent
-- A single shift or leave block (PTO, sick day, holiday) for
-- one employment record.
-- ============================================================
CREATE TABLE ScheduleEvent (
    id             INT      NOT NULL AUTO_INCREMENT,
    employment_id  INT      NOT NULL,
    start_datetime DATETIME NOT NULL,
    end_datetime   DATETIME NOT NULL,
    type           ENUM('SHIFT', 'PTO', 'SICK', 'HOLIDAY')          NOT NULL DEFAULT 'SHIFT',
    status         ENUM('SCHEDULED', 'COMPLETED', 'CANCELLED')      NOT NULL DEFAULT 'SCHEDULED',
    source         ENUM('MANUAL', 'TEMPLATE')                       NOT NULL DEFAULT 'MANUAL',
    notes          TEXT,
    PRIMARY KEY (id),
    CONSTRAINT fk_event_employment FOREIGN KEY (employment_id)
        REFERENCES Employment (id) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT chk_event_dates CHECK (end_datetime > start_datetime)
);

-- Composite index supports the common "events in a date range per employment" query
CREATE INDEX idx_event_employment_dates ON ScheduleEvent (employment_id, start_datetime, end_datetime);
-- Partial-style filter on status (MySQL doesn't support filtered indexes, so index status alone)
CREATE INDEX idx_event_status ON ScheduleEvent (status);

-- ============================================================
-- TimeOffRequest
-- An employee's request for time away. A manager approves or
-- rejects; only approved requests block new shift scheduling.
-- ============================================================
CREATE TABLE TimeOffRequest (
    id             INT      NOT NULL AUTO_INCREMENT,
    employment_id  INT      NOT NULL,
    start_date     DATE     NOT NULL,
    end_date       DATE     NOT NULL,
    type           ENUM('VACATION', 'SICK', 'PERSONAL', 'UNPAID')          NOT NULL,
    status         ENUM('PENDING', 'APPROVED', 'REJECTED', 'CANCELLED')    NOT NULL DEFAULT 'PENDING',
    reason         TEXT,
    created_at     DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (id),
    CONSTRAINT fk_timeoff_employment FOREIGN KEY (employment_id)
        REFERENCES Employment (id) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT chk_timeoff_dates CHECK (end_date >= start_date)
);

CREATE INDEX idx_timeoff_employment_id ON TimeOffRequest (employment_id);
-- Supports filtering APPROVED time off for conflict detection
CREATE INDEX idx_timeoff_status        ON TimeOffRequest (status);
