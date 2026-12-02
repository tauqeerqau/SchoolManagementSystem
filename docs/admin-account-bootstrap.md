# Admin account bootstrap and registration

The public registration flow has been removed. `POST /api/v1/auth/register` now requires a valid JWT with the `Admin` role and always assigns the new account to `Admin`. The request has no role field. Login remains public at `POST /api/v1/auth/login`.

## Create the first Admin

The first Admin is created by an explicit one-time command. The command provisions the standard Identity roles, then creates the configured Admin only if no Admin account exists. It uses ASP.NET Core Identity's `UserManager`, so passwords are hashed with the configured Identity password hasher. A matching email that already belongs to a non-Admin account causes the command to fail instead of promoting that account.

Set these values in a trusted secret store or the process environment. Do not commit credentials to `appsettings.json` or source control:

| Configuration key | Environment variable | Required |
| --- | --- | --- |
| `Identity:AdminBootstrap:FirstName` | `Identity__AdminBootstrap__FirstName` | Yes |
| `Identity:AdminBootstrap:LastName` | `Identity__AdminBootstrap__LastName` | Yes |
| `Identity:AdminBootstrap:Email` | `Identity__AdminBootstrap__Email` | Yes |
| `Identity:AdminBootstrap:Password` | `Identity__AdminBootstrap__Password` | Yes |

Example in PowerShell (replace the values with private credentials):

```powershell
$env:Identity__AdminBootstrap__FirstName = 'Ava'
$env:Identity__AdminBootstrap__LastName = 'Patel'
$env:Identity__AdminBootstrap__Email = 'admin@example.com'
$env:Identity__AdminBootstrap__Password = '<strong-private-password>'
dotnet run --project backend/src/SchoolManagement.Api -- --bootstrap-admin
Remove-Item Env:Identity__AdminBootstrap__FirstName
Remove-Item Env:Identity__AdminBootstrap__LastName
Remove-Item Env:Identity__AdminBootstrap__Email
Remove-Item Env:Identity__AdminBootstrap__Password
```

This command requires the normal database connection string and a database with the existing Identity schema/migrations applied. It does not run during ordinary API startup. Running it again after an Admin exists reports that setup is complete and creates no account.

## Register more Admins

An Admin signs in through Angular and uses **Register Admin**, or an authenticated API client sends the same profile fields (`firstName`, `lastName`, `email`, `password`, `confirmPassword`) to `POST /api/v1/auth/register`. The JWT interceptor attaches the Admin bearer token. The API independently enforces the Admin role; frontend route guards are only a navigation and presentation aid.

Registration returns `201 Created` with safe profile data, `400 Bad Request` for validation failures, `401 Unauthorized` for no or invalid token, `403 Forbidden` for authenticated non-Admins, and `409 Conflict` for a duplicate email. The response never includes the password or its hash.

## Operational security

- Use a unique bootstrap password and remove it from the shell/process environment after the command completes.
- Restrict command execution to trusted operators with database access.
- Do not enable a default Admin account or run the bootstrap command automatically at API startup.
- After bootstrap, remove bootstrap secrets from deployment configuration; routine API operation does not need them.
- First-Admin creation is intended as a controlled single operator action. Do not run simultaneous bootstrap commands against the same database.
