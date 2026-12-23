# ShareCircle Authentication

For a portfolio demo, repeat registration with a fresh test account when you are
ready to record it. The local API PowerShell window shows the simulated phone OTP.
Each code expires after five minutes, and a new send replaces the old code. Do not
publish a recording that reveals a live code, password, token, or personal phone
number.

## Local configuration

Use `.env.example` as the template for the ignored root `.env`. Set a unique `POSTGRES_PASSWORD` before starting Docker Compose. The existing local PostgreSQL password belongs in `.env` and the corresponding User Secrets connection strings. Choose different credentials for shared or hosted environments.

Configure these keys in the indicated [.NET User Secrets projects](https://learn.microsoft.com/aspnet/core/security/app-secrets).

| Project | Key | Development value |
|---|---|---|
| `backend/ShareCircle.API` | `ConnectionStrings:DefaultConnection` | Local PostgreSQL connection for `sharecircle` |
| `backend/ShareCircle.API` | `Jwt:SecretKey` | Base64 of 32 cryptographically random bytes |
| `backend/ShareCircle.API` | `Otp:SecretKey` | Independent Base64-encoded random key of at least 32 bytes |
| `backend/ShareCircle.API` | `Identity:SeedRoles` | `true` to seed the `User` and `Admin` roles |
| `backend/tests/ShareCircle.IntegrationTests` | `ConnectionStrings:TestConnection` | Local PostgreSQL connection for `sharecircle_test` |

From the project root, start the services and update the development database after configuring its connection.

```powershell
docker compose up -d
dotnet tool restore
dotnet ef database update --project backend/ShareCircle.Infrastructure/ShareCircle.Infrastructure.csproj --startup-project backend/ShareCircle.API/ShareCircle.API.csproj -- --environment Development
```

The integration fixture applies migrations to `sharecircle_test` independently. Create that database once for a new local setup. This command uses the example PostgreSQL username.

```powershell
docker compose exec -T postgres createdb --username sharecircle_user sharecircle_test
```

Run the API and Vite using the [repository setup commands](../README.md#local-setup). Open [localhost:5173](http://localhost:5173/) while both processes are running. Browser requests use the Vite `/api` proxy to port `5273`. Email verification and recovery messages go to [Mailpit](http://localhost:8025/). The development SMS stub delivers phone verification codes through the local API console. Keep that console private.

## Auth flows

1. Register with email and an international phone number. The API issues an onboarding token valid for 30 minutes. Verify email first, then phone. Resume incomplete onboarding with the same credentials. Completion revokes the onboarding session.
2. Log in with a verified account. The API issues a signed access token and creates a refresh session with an absolute seven-day lifetime. The access token normally lasts 15 minutes and never outlives the session. The browser sends a bearer access token to protected endpoints and keeps that token in memory.
3. Refresh rotates the refresh token in a PostgreSQL transaction. PostgreSQL stores token hashes. Reuse of a consumed refresh token revokes the session and its access tokens. Logout revokes the current session.
4. Request a password reset with an email address. The browser receives a generic acknowledgement. Eligible accounts receive an Identity reset code with a 15-minute lifetime. A successful reset consumes the code, invalidates outstanding reset codes, and revokes all refresh and onboarding sessions in the same transaction.

### API routes

| Method and path | Credential or body |
|---|---|
| `POST /api/auth/register` | `firstName`, `lastName`, `email`, `phoneNumber`, `password`, `confirmPassword` |
| `POST /api/auth/onboarding/resume` | `email`, `password` |
| `POST /api/auth/verification/{email\|phone}/send` | `X-Onboarding-Token` header |
| `POST /api/auth/verification/{email\|phone}/verify` | `X-Onboarding-Token` header and `challengeId`, `code` in the body |
| `POST /api/auth/browser/login` | `email`, `password`, and `X-ShareCircle-Browser: 1` |
| `POST /api/auth/browser/refresh` | Browser session cookie and `X-ShareCircle-Browser: 1` |
| `POST /api/auth/browser/logout` | Browser session cookie and `X-ShareCircle-Browser: 1` |
| `POST /api/auth/login` | `email`, `password` for non-browser clients |
| `POST /api/auth/refresh`, `POST /api/auth/logout` | `refreshToken` in the body for non-browser clients |
| `POST /api/auth/password/forgot` | `email` |
| `POST /api/auth/password/reset` | `email`, `token`, `newPassword`, `confirmPassword` |
| `GET /api/users/me` | Bearer access token |
| `GET /api/users/admin/check` | Bearer access token and the current server-side `Admin` role |

## Security review

- **Browser sessions.** The refresh cookie is `Secure`, `HttpOnly`, host-only, and `SameSite=Strict`. Browser login, refresh, and logout require a custom header and reject non-same-origin Fetch Metadata when present. Keep these endpoints same-origin and preserve the current CORS posture. The frontend accepts only internal return destinations after login. [OWASP CSRF prevention guidance](https://cheatsheetseries.owasp.org/cheatsheets/Cross-Site_Request_Forgery_Prevention_Cheat_Sheet.html)
- **Authorization and revocation.** The API validates JWT signature, algorithm, issuer, audience, expiration, and session ownership. It reads current account status and roles from PostgreSQL before granting protected access. A database lock serializes refresh rotation and concurrent use. Password reset changes the Identity security stamp, and session creation checks that stamp under an account lock.
- **Abuse controls.** Auth requests share an IP rate limit. Identity tracks failed passwords, verification limits resend and guessing attempts, and recovery email delivery is limited per eligible account. The email dispatch queue and recovery send limits operate per API process.
- **Credentials and dependencies.** `.env` stays ignored, and the checked-in template leaves the database password blank. Anyone who used the former example value should rotate it because retained Git history may still contain it. The Batch 9 NuGet and npm dependency audits reported zero advisories in the resolved project graphs. The local .NET 10.0.11 runtime remains separately affected by the runtime advisory. Use a supported patched runtime of at least 10.0.16 before deployment. [Microsoft runtime advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)

Before public deployment, serve the SPA and API from one HTTPS origin with an SPA route fallback. Configure trusted forwarded headers when terminating TLS at a proxy. Provide managed secrets, a persistent encrypted Data Protection key ring shared by API instances, real email and SMS providers, and distributed rate limits. Plan retention and cleanup for expired sessions and a durable recovery email queue where queued messages must survive restarts. [ASP.NET Core proxy guidance](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer) · [Data Protection configuration](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview)

## Verification

Run these commands from the repository root with the local services running.

```powershell
dotnet build backend/ShareCircle.slnx --configuration Release
dotnet test backend/ShareCircle.slnx --configuration Release --no-build
npm --prefix frontend run lint
npm --prefix frontend test
npm --prefix frontend run build
dotnet list backend/ShareCircle.slnx package --vulnerable --include-transitive
npm --prefix frontend audit
```

Backend coverage includes real PostgreSQL and SMTP checks, OTP sequencing and rate limits, password reset and session revocation, cookie flags, same-origin handling, JWT rejection, and role checks. Frontend coverage exercises browser navigation, registration and OTP, login and logout, recovery, session restoration, and protected routes. CI uses isolated PostgreSQL and Mailpit service containers.
