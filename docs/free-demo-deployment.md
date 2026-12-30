# Free private portfolio demo: Render and Neon

This route uses a Render **Free Docker web service** for the API and built React
app, and a Neon **Free PostgreSQL** project. The Render service sleeps after
15 idle minutes and can take about a minute to wake. Its filesystem is ephemeral. Neon Free has
usage and storage limits; check the current limits before creating the project.

The Neon Free project named `ShareCircle` exists in `aws-ap-southeast-1` with
an empty PostgreSQL 18 `production` branch and `neondb` database. The Render
workspace `My Workspace` exists but has no service. Render Blueprint planning
currently returns `need_payment_info` for this workspace, even with the `free`
service plan. No Render service has been created. Resolve this account
requirement in Render or choose another free host before deployment. The hosted
schema, production secrets, and deployment are not configured. Do not put real
credentials in Git, the Docker image, screenshots, or chat.

## 1. Check the release before creating cloud resources

- Use the current feature branch and verify GitHub CI passes on the exact commit.
- Build and test the backend and frontend locally. Build the root `Dockerfile`
  locally and verify the image starts with a test database and test secrets.
- Review the [general deployment checks](deployment.md), including desktop and
  real-phone QA. The free service is suitable for a small demo, not a reliable
  production service.

## 2. Create the free PostgreSQL project

Use the existing Neon Free project and its empty `neondb` database. Keep its
connection details in a protected local credential store. Do not use the local
`sharecircle` or `sharecircle_test` database. Require TLS in the
Npgsql connection string and verify the server identity according to Neon's
current connection instructions. Restrict access where the provider allows.

Back up the empty database, apply the EF Core migrations **once** using a
controlled local command, and verify the `DataProtectionKeys` table exists.
Do not run migrations automatically at API startup. Take a new backup before
later schema changes. Test restoring a backup to a separate database before
relying on it.

## 3. Prepare production-only secrets

Generate independent production values for the JWT key, OTP key, demo entry
passphrase, and a password-protected PFX Data Protection certificate. Keep the
PFX and its password available across redeploys. Changing or losing the PFX
will invalidate existing protected cookies and key-ring data. The PFX can be
supplied as Base64 through a protected Render environment variable; never add
the PFX or its Base64 text to the repository.

The API requires these Render environment settings:

| Setting | Value or purpose |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` (also set in the Docker image) |
| `ConnectionStrings__DefaultConnection` | Neon PostgreSQL connection string with TLS |
| `Jwt__SecretKey`, `Otp__SecretKey` | Independent production keys |
| `Identity__SeedRoles` | `true` for the first launch |
| `DataProtection__Storage` | `Database` |
| `DataProtection__CertificateBase64` | Base64 of the protected PFX bytes |
| `DataProtection__CertificatePassword` | PFX password |
| `DemoAccess__Passphrase` | Random passphrase of at least 24 characters |

The private demo entry gate is on by default in Production and fails startup
without its passphrase. The gate protects static files and API routes, while
`/health/live` and `/health/ready` remain reachable for health checks. It is a
shared entry passphrase for invited visitors; ShareCircle accounts still
require their own login. Share the passphrase only with intended reviewers.
On Render, the API accepts only the exact hostname supplied by Render's
`RENDER_EXTERNAL_HOSTNAME` setting; no manual `AllowedHosts` value is needed.

## 4. Create the free Render web service

Connect the existing GitHub repository to Render and create a Blueprint from
the root `render.yaml` on the reviewed branch. Review the proposed resources
before applying it: it should create **one Free Docker Web Service** in
Singapore, with no Render database or paid service. The Blueprint uses the
root `Dockerfile`, port `10000`, and `/health/ready`. Automatic deployment is
off. During the initial Blueprint setup, enter the protected values for
`ConnectionStrings__DefaultConnection`, `DataProtection__CertificateBase64`,
`DataProtection__CertificatePassword`, and `DemoAccess__Passphrase` in Render's
secret prompts. Render generates independent JWT and OTP keys. Blueprint
`sync: false` prompts apply only on initial creation; update those secrets in
the Render dashboard after the service exists. Check that the database schema
is ready before starting the service.

Render terminates public TLS and redirects external HTTP to HTTPS. It forwards
plain HTTP to the container. The API detects Render's `RENDER=true` setting and
does not redirect that internal request back to HTTPS. Do not expose the API
container directly outside Render. Keep the app and API on the same origin so
the browser's secure cookies and `/api` calls work.

## 5. Provision and exercise the demo

After migrations and a successful health check, run the separate
`ShareCircle.DemoProvisioner` locally against **only the new Neon database**.
Use a protected input method for the temporary `DemoAccount__*` settings; do
not paste credentials into a shell history. See [deployment.md](deployment.md)
for the required confirmation value. Remove the temporary values afterwards.
Create distinct verified test accounts and dummy international phone numbers.

Verify, in order:

1. A visitor without the demo passphrase cannot load the site or `/api`.
2. A wrong passphrase is rejected; the right one opens the site over HTTPS.
3. Demo account login, browsing, listings, borrowing and return, donation,
   exchange, messaging, and logout work after a Render restart.
4. Existing cookies remain valid after a restart, proving that the database
   key ring is persistent and the same PFX is still available.
5. The database can be backed up and restored to an isolated test database.

The free Render service blocks outbound SMTP ports `25`, `465`, and `587`.
Password recovery needs a compatible email delivery route before it can be
demonstrated on this host. Do not claim this workflow works on the deployed
demo until a provider is configured and a real delivery test passes.

## Limits and shutdown

Render Free sleeps when idle and stores no persistent files. Neon Free has
monthly compute, storage, and egress allowances. Keep demo data small; listing
photos are stored in PostgreSQL and count toward the database limit. Monitor
usage in both dashboards. If either free plan changes or the allowances are
reached, the demo may stop working. Keep a tested database export and the
Data Protection PFX so the demo can be moved later.

Sources: [Render Free limits](https://render.com/docs/free),
[Render Docker hosting](https://render.com/hosting/docker),
[Render HTTPS behavior](https://render.com/docs/web-services), and
[Neon Free plan](https://neon.com/pricing).
