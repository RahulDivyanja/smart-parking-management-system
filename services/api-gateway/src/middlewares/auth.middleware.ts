import { NextFunction, Request, Response } from 'express';
import jwt, { JwtPayload } from 'jsonwebtoken';
import { GatewayConfig } from '../config/env';

export interface AuthenticatedUser {
  userId: string;
  email: string;
  role: string;
}

declare global {
  namespace Express {
    interface Request {
      user?: AuthenticatedUser;
    }
  }
}

const CLAIM_NAME_IDENTIFIER =
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';
const CLAIM_EMAIL =
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress';
const CLAIM_ROLE =
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

function extractUserFromPayload(payload: JwtPayload): AuthenticatedUser {
  const userId = String(payload.sub ?? payload[CLAIM_NAME_IDENTIFIER] ?? '');
  const email = String(payload.email ?? payload[CLAIM_EMAIL] ?? '');
  const rawRole = payload.role ?? payload[CLAIM_ROLE] ?? '';
  const role = Array.isArray(rawRole) ? String(rawRole[0] ?? '') : String(rawRole);

  return { userId, email, role };
}

/**
 * Validates the Bearer JWT issued by ParkEase.AuthService and injects
 * X-User-Id, X-User-Email, and X-User-Role headers for downstream services.
 */
export function createAuthMiddleware(config: GatewayConfig) {
  return (req: Request, res: Response, next: NextFunction): void => {
    const authHeader = req.header('authorization');
    if (!authHeader || !authHeader.startsWith('Bearer ')) {
      res.status(401).json({
        success: false,
        message: 'Missing or invalid Authorization header.',
        requestId: req.header('x-request-id'),
      });
      return;
    }

    const token = authHeader.slice('Bearer '.length).trim();
    if (!token) {
      res.status(401).json({
        success: false,
        message: 'Bearer token is empty.',
        requestId: req.header('x-request-id'),
      });
      return;
    }

    try {
      const decoded = jwt.verify(token, config.jwt.secret, {
        issuer: config.jwt.issuer,
        audience: config.jwt.audience,
      });

      if (typeof decoded === 'string') {
        res.status(401).json({
          success: false,
          message: 'Invalid token payload.',
          requestId: req.header('x-request-id'),
        });
        return;
      }

      const user = extractUserFromPayload(decoded);
      if (!user.userId) {
        res.status(401).json({
          success: false,
          message: 'Token does not contain a valid user identifier.',
          requestId: req.header('x-request-id'),
        });
        return;
      }

      req.user = user;
      req.headers['x-user-id'] = user.userId;
      req.headers['x-user-email'] = user.email;
      req.headers['x-user-role'] = user.role;

      next();
    } catch (err) {
      const message =
        err instanceof jwt.TokenExpiredError
          ? 'Token has expired.'
          : 'Invalid or unverifiable token.';
      res.status(401).json({
        success: false,
        message,
        requestId: req.header('x-request-id'),
      });
    }
  };
}

/**
 * Enforces role-based access control after authenticateJwt has populated req.user.
 */
export function requireRole(...allowedRoles: string[]) {
  const normalized = allowedRoles.map((r) => r.toLowerCase());
  return (req: Request, res: Response, next: NextFunction): void => {
    if (!req.user) {
      res.status(401).json({
        success: false,
        message: 'Authentication required.',
        requestId: req.header('x-request-id'),
      });
      return;
    }

    if (!normalized.includes(req.user.role.toLowerCase())) {
      res.status(403).json({
        success: false,
        message: 'Insufficient permissions for this resource.',
        requestId: req.header('x-request-id'),
      });
      return;
    }

    next();
  };
}
