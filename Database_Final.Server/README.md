# Workforce Scheduler API Setup

This API uses MySQL via `ConnectionStrings:DefaultConnection`.

## Required secret

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=scheduledb;User ID=YOUR_USER;Password=YOUR_PASSWORD;" --project Database_Final.Server
```

## Temporary no-auth mode

JWT is disabled for now.

Request user context is read from headers:
- `X-User-Id`
- `X-Business-Id`
- `X-User-Email`

If these headers are missing, the app falls back to `DevAuth` values in `appsettings.json`.
