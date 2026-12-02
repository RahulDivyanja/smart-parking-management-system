import cors from 'cors';
import express, { Express } from 'express';
import helmet from 'helmet';
import { GatewayConfig, loadConfig } from './config/env';
import { errorHandler, notFoundHandler } from './middlewares/error-handler.middleware';
import { createApiRateLimiter } from './middlewares/rate-limiter.middleware';
import { requestIdMiddleware } from './middlewares/request-id.middleware';
import { createDocsRouter } from './routes/docs.routes';
import { createHealthRouter } from './routes/health.routes';
import { createProxyRouter } from './routes/proxy.routes';

export function createApp(customConfig?: GatewayConfig): Express {
  const config = customConfig ?? loadConfig();
  const app = express();

  app.set('trust proxy', 1);

  app.use(helmet());
  app.use(
    cors({
      origin: config.corsOrigins,
      credentials: true,
    }),
  );
  app.use(requestIdMiddleware);

  // Gateway meta routes (before rate limiter / proxy)
  app.use(createHealthRouter(config));
  app.use(createDocsRouter(config));

  // General rate limiter on API routes
  app.use('/api', createApiRateLimiter(config));

  // Note: Do NOT register express.json() globally before http-proxy-middleware,
  // so request streams are forwarded intact to downstream services.
  app.use(createProxyRouter(config));

  app.use(notFoundHandler);
  app.use(errorHandler);

  return app;
}
