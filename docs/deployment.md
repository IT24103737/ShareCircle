# Deployment preparation

ShareCircle is a local demo until the checks below pass for a release artifact and
the chosen hosting environment. No deployed service, domain, or delivery
provider is configured yet. For the no-payment route, see
[Free Render and Neon demo](free-demo-deployment.md).

## Release shape

The API serves the built React application from `wwwroot` in Production. Host
the API behind HTTPS on one origin so browser calls to `/api` and the secure
refresh cookie stay on the same site. Unknown API routes return 404; other
client-side routes serve the React entry point. Vite's development proxy is not
used in the release.

From the project root, restore dependencies, run the quality gates, and create
one release directory:

```powershell
npm --prefix frontend ci
dotnet restore backend/ShareCircle.slnx
dotnet build backend/ShareCircle.slnx --configuration Release --no-restore
dotnet test backend/ShareCircle.slnx --configuration Release --no-build
npm --prefix frontend run lint
npm --prefix frontend test -- --run
powershell -File scripts/build-release.ps1
```

The script publishes the API to `artifacts/release-*/api`, copies
`frontend/dist` into its `wwwroot`, and publishes the one-time test-account
tool to `artifacts/release-*/provisioner`. Only the `api` directory is served
to browsers. The script does not deploy or change a database. The release
directory is ignored by Git.

The private demo frontend directs visitors to sign in and explains that
registration is closed. The Production API also rejects registration, since
the development SMS sender cannot verify a new account there.

## Production configuration

Set `ASPNETCORE_ENVIRONMENT=Production`. Supply values through the host's
secret store or protected environment, not committed files or local .NET User
Secrets. Use a new database and independent keys for the hosted environment.

| Setting | Purpose |
|---|---|
| `AllowedHosts` | Exact public host name; `*` is rejected in Production. On Render, the exact `RENDER_EXTERNAL_HOSTNAME` is used when this remains unset or `*`. |
| `ConnectionStrings__DefaultConnection` | Hosted PostgreSQL connection. |
| `Jwt__SecretKey`, `Otp__SecretKey` | Independent production signing keys. |
| `Identity__SeedRoles` | Seed the `User` and `Admin` roles on first start. This does not create an administrator account. |
| `DataProtection__Storage` | `FileSystem` (default) or `Database`; choose `Database` for ephemeral hosts such as Render Free. Apply its migration before starting the API. |
| `DataProtection__KeysPath` | Existing, persistent, access-controlled absolute directory when using `FileSystem`. |
| `DataProtection__CertificatePath` or `DataProtection__CertificateBase64`, plus `DataProtection__CertificatePassword` | PFX certificate and protected password used to encrypt the key ring at rest. Keep the certificate and old keys available across releases and plan certificate rotation. |
| `DemoAccess__Passphrase` | Random secret of at least 24 characters for the private demo entry gate. The gate is enabled by default in Production. |
| `DemoAccess__Enabled` | Set to `false` only for a separately reviewed public launch. |
| `ReverseProxy__KnownProxies__0` | IP address of a trusted TLS-terminating proxy; add further numbered values only for actual proxies. |
| `Email__Host`, `Email__Port`, `Email__SenderEmail`, `Email__SenderName`, `Email__Username`, `Email__Password`, `Email__UseStartTls` | Real authenticated SMTP delivery. Local Mailpit settings are development-only. |

Terminate HTTPS at a trusted proxy and forward the original client IP and
scheme. Only configured proxy IPs are trusted. Restrict access to Kestrel so
clients cannot bypass the proxy. The API exposes `/health/live` and
`/health/ready`; the latter checks PostgreSQL. Configure the host to check
readiness before routing traffic. Never expose the database publicly.

Phone verification still uses `DevelopmentSmsService`, which refuses to send
outside Development. The Production API refuses registration, and the
production frontend hides its sign-up actions. The Production demo entry gate
requires a passphrase before serving the site or API, except readiness and
liveness checks. A private demo also needs prepared verified test accounts. A future
public release needs a chosen SMS provider, actual email deliverability, and
a reviewed change to enable registration. The current recovery email queue
and auth rate limits live in one API process, so use a single instance for a
private demo. A public, scaled deployment needs durable dispatch and shared
rate limiting.

### Prepare test accounts

After migrations, run `ShareCircle.DemoProvisioner.dll` from the separate
`provisioner` release directory once for each
account against the **new hosted database**. Supply `DemoAccount__Email`,
`DemoAccount__Phone`, `DemoAccount__Password`, `DemoAccount__FirstName`,
`DemoAccount__LastName`, and optionally `DemoAccount__Role` through protected
temporary host configuration. Set `DemoAccount__Confirm` to
`CREATE_VERIFIED_DEMO_ACCOUNT` for this one-time command. The role defaults to `User`; use `Admin` only
for a separate moderation test account. Use unique dummy phone numbers in
international format and strong, distinct passwords. The tool requires
`DOTNET_ENVIRONMENT=Production`, checks pending migrations and duplicates,
and creates a verified account within a transaction. It never prints the
password. Do not commit, paste into chat, or include account secrets in a
shell history. Remove the temporary provisioning values after use.

The provisioner creates accounts only. It does not create listings or sample
transactions; prepare those through the app with the test accounts after the
host is access controlled. Do not copy the local development database to the
hosted environment.

## Database and launch checks

1. Provision persistent PostgreSQL and verify a backup and restore procedure.
2. Review pending EF Core migrations and take a backup before applying them.
   Apply them once as a controlled deployment step, not during API startup.
3. Deploy the release artifact with production configuration, the persistent
   encrypted Data Protection key ring, and a supported patched .NET runtime.
4. Verify `/health/live`, `/health/ready`, HTTPS, browser refresh on a nested
   route, and 404 for an unknown `/api` route.
5. Use test accounts to complete login, listing discovery, messaging, a
   borrowing handover and return, donation, exchange, and password recovery.
   Verify that public responses reveal no private contact details.
6. Check logs for delivery or database errors without exposing verification
   codes or secrets. Monitor availability and test restoration from backup.

Before either launch, complete the desktop and real-phone review in
[quality-review.md](quality-review.md), rerun dependency audits, and verify the
full CI workflow on the exact release commit. The current GitHub Actions
workflow builds and tests; it does not deploy.
