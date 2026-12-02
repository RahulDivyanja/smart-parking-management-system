import crypto from 'crypto';
import { NextFunction, Request, Response } from 'express';

/**
 * Ensures every incoming request has an X-Request-Id header for tracing
 * and logs request completion with status code and duration.
 */
export function requestIdMiddleware(
  req: Request,
  res: Response,
  next: NextFunction,
): void {
  const existing = req.header('x-request-id');
  const requestId = existing && existing.trim() ? existing.trim() : crypto.randomUUID();

  req.headers['x-request-id'] = requestId;
  res.setHeader('X-Request-Id', requestId);

  const start = Date.now();
  res.on('finish', () => {
    const durationMs = Date.now() - start;
    if (process.env.NODE_ENV !== 'test') {
      console.info(
        `[${new Date().toISOString()}] ${requestId} ${req.method} ${req.originalUrl} -> ${res.statusCode} (${durationMs}ms)`,
      );
    }
  });

  next();
}
