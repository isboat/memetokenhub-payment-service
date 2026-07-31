# MemeTokenHub Payment Service

The Payment Service is the authoritative boundary for MemeTokenHub checkouts, Helio webhook-confirmed payments, transaction history, creator monetization, and paid-content entitlements. It never changes organic rank, reputation, sentiment, votes, or verification.

## Capabilities

- Creates idempotent token, creator-subscription, tip, and premium-post checkouts.
- Resolves prices and fees on the server instead of trusting browser-provided amounts.
- Verifies Helio webhook signatures before confirming a payment.
- Stores payment history in the `MemeTokenHubPayments` MongoDB database.
- Atomically confirms payments, creates entitlements, and records a `PaymentConfirmed` outbox event.
- Publishes pending outbox events to Azure Service Bus with stable event identifiers and envelopes.
- Exposes entitlement decisions for protected content.
- Reports application and dependency health in a dashboard-friendly JSON document.
- Publishes an OpenAPI document and interactive Swagger UI.

## Technology

- .NET 10 / ASP.NET Core Web API
- MongoDB
- Helio HTTP API
- Azure Service Bus package for integration-event delivery
- JWT bearer authentication
- Swashbuckle OpenAPI and Swagger UI
- NUnit unit, integration, and contract tests

## Repository layout

```text
src/MemeTokenHub.PaymentService.Api/          API, domain, application, and infrastructure
tests/MemeTokenHub.PaymentService.UnitTests/  Isolated business-logic tests
tests/MemeTokenHub.PaymentService.IntegrationTests/ In-process API tests
tests/MemeTokenHub.PaymentService.ContractTests/ OpenAPI contract tests
.github/workflows/                            CI and manually gated Azure deployment
docs/mth-docs/                                Architecture documentation submodule
```

Interfaces, concrete classes, records, and enums are kept in separate files. Dependencies are injected through narrow interfaces so provider, persistence, validation, and offer-pricing concerns can evolve independently.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- MongoDB replica set (transactions are required for payment confirmation and outbox consistency)
- Helio credentials
- Platform JWT issuer, audience, and signing key
- Reachable User, Token, and Social services

The solution includes the private GitHub Packages feed at `https://nuget.pkg.github.com/isboat/index.json`. CI pins `MemeTokenHub.Shared` at `1.2.3`. Authenticate locally before restoring that package:

```bash
dotnet nuget update source MemeTokenHub \
  --username isboat \
  --password "$GITHUB_PACKAGES_TOKEN" \
  --store-password-in-clear-text
dotnet restore MemeTokenHub.PaymentService.sln -p:MemeTokenHubSharedVersion=1.2.3
```

The package reference is conditional so contributors without private-feed access can still build the independently owned service by omitting `MemeTokenHubSharedVersion`. Package credentials must never be committed. CI reads its token from the `PACKAGES_TOKEN` repository secret.

## Configuration

Configuration is read from `appsettings.json`, environment variables, or the hosting platform's secret store. Production secrets must be provided through environment variables such as:

```text
Jwt__Issuer
Jwt__Audience
Jwt__SigningKey
MongoDb__ConnectionString
MongoDb__DatabaseName
Helio__BaseUrl
Helio__ApiKey
Helio__WebhookSecret
ServiceEndpoints__UserService
ServiceEndpoints__TokenService
ServiceEndpoints__SocialService
ServiceBus__ConnectionString
ServiceBus__TopicName
```

## Run locally

```bash
dotnet restore MemeTokenHub.PaymentService.sln
dotnet run --project src/MemeTokenHub.PaymentService.Api
```

Swagger UI is available at `/swagger`. The OpenAPI JSON document is served at `/swagger/v1/swagger.json`.

## API overview

| Method | Path | Purpose | Authentication |
| --- | --- | --- | --- |
| `POST` | `/api/payments/checkout` | Create a token checkout | Bearer JWT + `Idempotency-Key` |
| `POST` | `/api/payments/creator-checkout` | Create a subscription, tip, or premium-post checkout | Bearer JWT + `Idempotency-Key` |
| `POST` | `/api/payments/confirm` | Process a signed Helio webhook | `Helio-Signature` header |
| `GET` | `/api/payments/me/history` | Read the current user's history | Bearer JWT |
| `GET` | `/api/payments/me/entitlements` | Read the current user's entitlements | Bearer JWT |
| `GET` | `/api/payments/entitlement-decisions` | Make an internal entitlement decision | Service bearer JWT |

## Health checks

| Path | Checks |
| --- | --- |
| `/health/live` | Application process only |
| `/health/ready` | Application, MongoDB, Azure Service Bus, Helio, User, Token, and Social services |
| `/api/health` | Full dashboard-oriented dependency report |

The response includes overall status, total duration, and a named status/description/duration entry for each dependency.

At startup, the service creates the unique and query indexes required for payment IDs, provider checkout IDs, idempotency keys, provider webhook event IDs, entitlements, history, and outbox events. MongoDB must therefore be reachable before a production instance becomes ready.

## Build, format, and test

```bash
dotnet format MemeTokenHub.PaymentService.sln
dotnet build MemeTokenHub.PaymentService.sln --configuration Release
dotnet test MemeTokenHub.PaymentService.sln --configuration Release
```

Formatting rules in `.editorconfig` follow Microsoft's C# formatting options and are enforced by both workflows.

## CI/CD

- `pull-request.yml` runs only for pull requests and is limited to restore, formatting verification, build, and tests.
- `main.yml` runs build, tests, and publish when `main` is pushed.
- A production Azure App Service deployment occurs only when `main.yml` is started manually with `workflow_dispatch`.

Deployment requires the `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, and `AZURE_SUBSCRIPTION_ID` secrets, plus the `AZURE_WEBAPP_NAME` repository variable. Workload identity federation is recommended instead of a long-lived publish profile.
