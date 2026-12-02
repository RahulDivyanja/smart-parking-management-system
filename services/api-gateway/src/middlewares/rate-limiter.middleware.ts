import rateLimit from 'express-rate-limit';
import { GatewayConfig } from '../config/env';

export function createApiRateLimiter(config: GatewayConfig) {
  return rateLimit({
    windowMs: config.rateLimit.windowMs,
    max: config.rateLimit.max,
    standardHeaders: true,
    legacyHeaders: false,
    message: {
      success: false,
      message: 'Too many requests, please try again later.',
    },
  });
}

export function createAuthRateLimiter(config: GatewayConfig) {
  return rateLimit({
    windowMs: config.rateLimit.authWindowMs,
    max: config.rateLimit.authMax,
    standardHeaders: true,
    legacyHeaders: false,
    message: {
      success: false,
      message: 'Too many authentication attempts, please try again later.',
    },
  });
}
