import { Router, Request, Response } from 'express';
import { GatewayConfig } from '../config/env';

interface ServiceTarget {
  name: string;
  url: string;
  healthPath: string;
}

interface ServiceHealthResult {
  service: string;
  url: string;
  status: 'UP' | 'DOWN' | 'DEGRADED';
  statusCode?: number;
  latencyMs: number;
  details?: unknown;
  error?: string;
}

async function probeService(
  target: ServiceTarget,
  timeoutMs: number,
): Promise<ServiceHealthResult> {
  const start = Date.now();
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const response = await fetch(`${target.url}${target.healthPath}`, {
      method: 'GET',
      signal: controller.signal,
    });
    const latencyMs = Date.now() - start;

    let details: unknown;
    const contentType = response.headers.get('content-type') ?? '';
    if (contentType.includes('application/json')) {
      details = await response.json();
    }

    return {
      service: target.name,
      url: target.url,
      status: response.ok ? 'UP' : 'DEGRADED',
      statusCode: response.status,
      latencyMs,
      details,
    };
  } catch (err) {
    return {
      service: target.name,
      url: target.url,
      status: 'DOWN',
      latencyMs: Date.now() - start,
      error: err instanceof Error ? err.message : 'Unknown error',
    };
  } finally {
    clearTimeout(timer);
  }
}

export function createHealthRouter(config: GatewayConfig): Router {
  const router = Router();

  router.get('/health', (_req: Request, res: Response) => {
    res.status(200).json({
      status: 'UP',
      service: 'parkease-api-gateway',
      timestamp: new Date().toISOString(),
    });
  });

  router.get('/api/v1/health/services', async (_req: Request, res: Response) => {
    const targets: ServiceTarget[] = [
      { name: 'auth-service', url: config.services.auth, healthPath: '/swagger/v1/swagger.json' },
      { name: 'booking-service', url: config.services.booking, healthPath: '/health' },
      { name: 'payment-billing-service', url: config.services.payment, healthPath: '/health' },
      { name: 'notification-service', url: config.services.notification, healthPath: '/health' },
      { name: 'review-feedback-service', url: config.services.review, healthPath: '/health' },
    ];

    const results = await Promise.all(
      targets.map((target) => probeService(target, config.timeouts.healthMs)),
    );

    const allUp = results.every((r) => r.status === 'UP');
    res.status(allUp ? 200 : 207).json({
      gateway: 'UP',
      overall: allUp ? 'UP' : 'DEGRADED',
      timestamp: new Date().toISOString(),
      services: results,
    });
  });

  return router;
}
