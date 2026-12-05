# ParkEase API Gateway

Unified entry point for the ParkEase Smart Parking Management System microservices.

## Features
- **Single Entry Point**: Routes `/api/v1/*` requests to Auth (`:5050`), Booking (`:3003`), Payment & Billing (`:3004`), and Review & Feedback (`:3006`).
- **Centralized JWT Auth & RBAC**: Validates Bearer JWTs issued by `ParkEase.AuthService` and injects `X-User-Id`, `X-User-Email`, and `X-User-Role` headers for downstream services.
- **Security & Rate Limiting**: `helmet`, configurable `cors`, `X-Request-Id` correlation, and stricter rate limits on auth endpoints.
- **Health Aggregation**: `GET /api/v1/health/services` probes all downstream services (including `notification-service` on `:3005`).
- **Swagger UI**: Available at `/api-docs` (`/api-docs.json` for raw OpenAPI spec).

## Setup
```bash
cp .env.example .env
npm install
npm run dev
```

## Scripts
- `npm run dev` — Start in watch mode
- `npm run build` — Compile TypeScript to `dist/`
- `npm start` — Run compiled production build
- `npm test` — Run unit and integration tests
