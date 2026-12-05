import { Router, Request, Response, NextFunction } from 'express';
import { createProxyMiddleware, Options } from 'http-proxy-middleware';
import { GatewayConfig } from '../config/env';
import { createAuthMiddleware, requireRole } from '../middlewares/auth.middleware';
import { createAuthRateLimiter } from '../middlewares/rate-limiter.middleware';

function buildServiceProxy(
  serviceName: string,
  target: string,
  gatewayPrefix: string,
  upstreamPrefix: string,
  timeoutMs: number,
) {
  const options: Options<Request, Response> = {
    target,
    changeOrigin: true,
    proxyTimeout: timeoutMs,
    timeout: timeoutMs,
    pathRewrite:
      gatewayPrefix === upstreamPrefix
        ? (_path, req) => req.originalUrl
        : (_path, req) =>
            req.originalUrl.replace(new RegExp(`^${gatewayPrefix}`), upstreamPrefix),
    on: {
      proxyReq: (proxyReq, req) => {
        const requestId = req.header('x-request-id');
        if (requestId) {
          proxyReq.setHeader('X-Request-Id', requestId);
        }
        if (req.user) {
          proxyReq.setHeader('X-User-Id', req.user.userId);
          proxyReq.setHeader('X-User-Email', req.user.email);
          proxyReq.setHeader('X-User-Role', req.user.role);
        }
      },
      error: (err, req, res) => {
        if (process.env.NODE_ENV !== 'test') {
          console.error(`[ProxyError] ${serviceName} (${target}):`, err.message);
        }
        if ('headersSent' in res && res.headersSent) {
          return;
        }
        const expressRes = res as Response;
        const isTimeout =
          'code' in err && (err.code === 'ETIMEDOUT' || err.code === 'ECONNABORTED');
        expressRes.status(isTimeout ? 504 : 502).json({
          success: false,
          message: isTimeout
            ? `Upstream service '${serviceName}' timed out.`
            : `Upstream service '${serviceName}' is unavailable.`,
          requestId: req.headers['x-request-id'],
        });
      },
    },
  };

  return createProxyMiddleware(options);
}

export function createProxyRouter(config: GatewayConfig): Router {
  const router = Router();
  const authenticateJwt = createAuthMiddleware(config);
  const authRateLimiter = createAuthRateLimiter(config);

  const authProxy = buildServiceProxy(
    'auth-service',
    config.services.auth,
    '/api/v1/auth',
    '/api/auth',
    config.timeouts.proxyMs,
  );
  const usersProxy = buildServiceProxy(
    'auth-service',
    config.services.auth,
    '/api/v1/users',
    '/api/users',
    config.timeouts.proxyMs,
  );
  const adminProxy = buildServiceProxy(
    'auth-service',
    config.services.auth,
    '/api/v1/admin',
    '/api/admin',
    config.timeouts.proxyMs,
  );
  const bookingProxy = buildServiceProxy(
    'booking-service',
    config.services.booking,
    '/api/v1/bookings',
    '/api/v1/bookings',
    config.timeouts.proxyMs,
  );
  const paymentProxy = buildServiceProxy(
    'payment-billing-service',
    config.services.payment,
    '/api/v1/payments',
    '/payments',
    config.timeouts.proxyMs,
  );
  const invoiceProxy = buildServiceProxy(
    'payment-billing-service',
    config.services.payment,
    '/api/v1/invoices',
    '/invoices',
    config.timeouts.proxyMs,
  );
  const reviewProxy = buildServiceProxy(
    'review-feedback-service',
    config.services.review,
    '/api/v1/reviews',
    '/reviews',
    config.timeouts.proxyMs,
  );
  const facilityProxy = buildServiceProxy(
    'facility-service',
    config.services.facility,
    '/api/v1/facilities',
    '/api/v1/facilities',
    config.timeouts.proxyMs,
  );

  // --- Auth Service ---
  router.post('/api/v1/auth/register/driver', authRateLimiter, authProxy);
  router.post('/api/v1/auth/register/owner', authRateLimiter, authProxy);
  router.post('/api/v1/auth/login', authRateLimiter, authProxy);
  router.post('/api/v1/auth/refresh', authProxy);
  router.post('/api/v1/auth/forgot-password', authRateLimiter, authProxy);
  router.post('/api/v1/auth/reset-password', authProxy);
  router.post('/api/v1/auth/logout', authenticateJwt, authProxy);
  router.get('/api/v1/auth/validate', authenticateJwt, authProxy);

  router.use('/api/v1/users', authenticateJwt, usersProxy);
  router.use('/api/v1/admin', authenticateJwt, requireRole('Admin'), adminProxy);

  // --- Booking Service ---
  router.get('/api/v1/bookings/availability', bookingProxy);
  router.use('/api/v1/bookings', authenticateJwt, bookingProxy);

  // --- Payment & Billing Service ---
  router.patch(
    '/api/v1/payments/:id/status',
    authenticateJwt,
    requireRole('Admin'),
    paymentProxy,
  );
  router.use('/api/v1/payments', authenticateJwt, paymentProxy);
  router.use('/api/v1/invoices', authenticateJwt, invoiceProxy);

  // --- Review & Feedback Service ---
  router.get('/api/v1/reviews/facility/:facilityId/rating', reviewProxy);
  router.get('/api/v1/reviews/facility/:facilityId/summary', reviewProxy);
  router.get('/api/v1/reviews/facility/:facilityId', reviewProxy);
  router.get('/api/v1/reviews/user/:userId', authenticateJwt, reviewProxy);
  router.get('/api/v1/reviews/:id', reviewProxy);
  router.use('/api/v1/reviews', authenticateJwt, reviewProxy);

  // --- Facility Service (placeholder for upcoming service on :3002) ---
  router.use(
    '/api/v1/facilities',
    (req: Request, res: Response, next: NextFunction) => {
      if (req.method === 'GET') {
        return next();
      }
      return authenticateJwt(req, res, next);
    },
    facilityProxy,
  );

  return router;
}
