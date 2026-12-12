# ShareCircle - Non-Functional Requirements

## Security

- Use ASP.NET Core Identity for password management.
- Use JWT authentication and refresh token rotation.
- Enforce role-based and resource-based authorization.
- Validate all incoming API requests.
- Protect sensitive credentials using environment variables
  and secure secret storage.
- Use HTTPS in production.
- Apply rate limiting to sensitive endpoints.

## Performance

- Use database indexes for frequently queried fields.
- Implement pagination for large collections.
- Avoid unnecessary database queries.
- Optimize frontend assets and item images.

## Reliability

- Prevent overlapping item reservations.
- Maintain database consistency using transactions.
- Enforce valid transaction status transitions.
- Provide consistent error responses.

## Maintainability

- Follow Clean Architecture principles.
- Organize the backend as a Modular Monolith.
- Maintain clear separation of concerns.
- Use reusable and maintainable components.
- Follow consistent naming conventions.

## Usability

- Provide intuitive navigation.
- Use clear validation and error messages.
- Support desktop, tablet and mobile devices.
- Maintain consistent visual styling.

## Accessibility

- Support keyboard navigation.
- Use semantic HTML.
- Provide accessible labels and sufficient colour contrast.

## Privacy

- Protect personal user information.
- Do not publicly expose exact residential addresses.
- Restrict access to private conversations.
- Avoid logging sensitive credentials.

## Testability

- Implement backend unit tests using xUnit.
- Implement backend integration tests.
- Use Vitest and React Testing Library for frontend tests.
- Execute automated tests through GitHub Actions.

## Deployment

- Use Docker for consistent environments.
- Implement continuous integration and deployment.
- Use secure production environment variables.
- Verify application health after deployment.

## Data Integrity

- Use primary keys and foreign keys.
- Apply database constraints.
- Use atomic transactions for critical workflows.
- Preserve important transaction history.

## Status

These are target quality requirements.
Compliance must be verified during implementation and testing.