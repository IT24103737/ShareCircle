# ShareCircle frontend

The React app supports registration, email and phone verification, login, password recovery, logout, and protected dashboard and admin routes.

## Run locally

Start the API, PostgreSQL, and Mailpit using the [repository setup instructions](../README.md#local-setup). From this directory run the following commands.

```powershell
npm ci
npm run dev
```

Open [ShareCircle at localhost:5173](http://localhost:5173/). The Vite server forwards `/api` requests to `http://localhost:5273`. Keep the API and Vite processes running while using the app. The browser keeps access and onboarding tokens in memory and uses a server-set HttpOnly cookie to restore its refresh session.

For a hosted deployment, serve the frontend and API under the same HTTPS origin and route frontend URLs back to `index.html`. See the [authentication guide](../docs/authentication.md#security-review).

## Checks

```powershell
npm run lint
npm test
npm run build
```
