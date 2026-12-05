import dotenv from 'dotenv';

dotenv.config();

export interface GatewayConfig {
  port: number;
  nodeEnv: string;
  corsOrigins: string[] | '*';
  jwt: {
    secret: string;
    issuer: string;
    audience: string;
  };
  services: {
    auth: string;
    facility: string;
    booking: string;
    payment: string;
    notification: string;
    review: string;
  };
  rateLimit: {
    windowMs: number;
    max: number;
    authWindowMs: number;
    authMax: number;
  };
  timeouts: {
    proxyMs: number;
    healthMs: number;
  };
}

function parseCorsOrigins(raw: string | undefined): string[] | '*' {
  if (!raw || raw.trim() === '*') {
    return '*';
  }
  return raw
    .split(',')
    .map((origin) => origin.trim())
    .filter(Boolean);
}

export function loadConfig(): GatewayConfig {
  return {
    port: Number(process.env.PORT ?? 3000),
    nodeEnv: process.env.NODE_ENV ?? 'development',
    corsOrigins: parseCorsOrigins(process.env.CORS_ORIGINS),
    jwt: {
      secret:
        process.env.JWT_SECRET ??
        'PLACEHOLDER_SET_VIA_ENV_VAR_AT_LEAST_32_CHARS',
      issuer: process.env.JWT_ISSUER ?? 'ParkEase.AuthService',
      audience: process.env.JWT_AUDIENCE ?? 'ParkEase.Clients',
    },
    services: {
      auth: process.env.AUTH_SERVICE_URL ?? 'http://localhost:5050',
      facility: process.env.FACILITY_SERVICE_URL ?? 'http://localhost:3002',
      booking: process.env.BOOKING_SERVICE_URL ?? 'http://localhost:3003',
      payment: process.env.PAYMENT_SERVICE_URL ?? 'http://localhost:3004',
      notification:
        process.env.NOTIFICATION_SERVICE_URL ?? 'http://localhost:3005',
      review: process.env.REVIEW_SERVICE_URL ?? 'http://localhost:3006',
    },
    rateLimit: {
      windowMs: Number(process.env.RATE_LIMIT_WINDOW_MS ?? 60_000),
      max: Number(process.env.RATE_LIMIT_MAX ?? 100),
      authWindowMs: Number(process.env.AUTH_RATE_LIMIT_WINDOW_MS ?? 900_000),
      authMax: Number(process.env.AUTH_RATE_LIMIT_MAX ?? 20),
    },
    timeouts: {
      proxyMs: Number(process.env.PROXY_TIMEOUT_MS ?? 10_000),
      healthMs: Number(process.env.HEALTH_CHECK_TIMEOUT_MS ?? 2_000),
    },
  };
}
