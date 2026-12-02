import express, { Request, Response } from 'express';
import jwt from 'jsonwebtoken';
import request from 'supertest';
import { GatewayConfig, loadConfig } from '../src/config/env';
import { createAuthMiddleware, requireRole } from '../src/middlewares/auth.middleware';

const TEST_SECRET = 'super-secret-test-key-at-least-32-chars!!';

function createTestConfig(): GatewayConfig {
  const base = loadConfig();
  return {
    ...base,
    jwt: {
      secret: TEST_SECRET,
      issuer: 'ParkEase.AuthService',
      audience: 'ParkEase.Clients',
    },
  };
}

describe('Auth & RBAC Middleware', () => {
  const config = createTestConfig();
  const authenticateJwt = createAuthMiddleware(config);

  const app = express();
  app.get('/protected', authenticateJwt, (req: Request, res: Response) => {
    res.json({
      user: req.user,
      headers: {
        userId: req.header('x-user-id'),
        email: req.header('x-user-email'),
        role: req.header('x-user-role'),
      },
    });
  });

  app.get(
    '/admin-only',
    authenticateJwt,
    requireRole('Admin'),
    (_req: Request, res: Response) => {
      res.json({ ok: true });
    },
  );

  it('rejects requests without Authorization header', async () => {
    const res = await request(app).get('/protected');
    expect(res.status).toBe(401);
    expect(res.body.success).toBe(false);
  });

  it('rejects invalid or expired tokens', async () => {
    const res = await request(app)
      .get('/protected')
      .set('Authorization', 'Bearer invalid.jwt.token');
    expect(res.status).toBe(401);
  });

  it('accepts valid JWT with standard claims and injects identity headers', async () => {
    const token = jwt.sign(
      { sub: 'usr-123', email: 'driver@parkease.com', role: 'Driver' },
      TEST_SECRET,
      {
        issuer: 'ParkEase.AuthService',
        audience: 'ParkEase.Clients',
        expiresIn: '1h',
      },
    );

    const res = await request(app)
      .get('/protected')
      .set('Authorization', `Bearer ${token}`);

    expect(res.status).toBe(200);
    expect(res.body.user).toEqual({
      userId: 'usr-123',
      email: 'driver@parkease.com',
      role: 'Driver',
    });
    expect(res.body.headers).toEqual({
      userId: 'usr-123',
      email: 'driver@parkease.com',
      role: 'Driver',
    });
  });

  it('extracts .NET ClaimTypes URI claims correctly', async () => {
    const token = jwt.sign(
      {
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier': 'usr-dotnet-1',
        'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress': 'admin@parkease.com',
        'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': 'Admin',
      },
      TEST_SECRET,
      {
        issuer: 'ParkEase.AuthService',
        audience: 'ParkEase.Clients',
        expiresIn: '1h',
      },
    );

    const res = await request(app)
      .get('/admin-only')
      .set('Authorization', `Bearer ${token}`);

    expect(res.status).toBe(200);
    expect(res.body.ok).toBe(true);
  });

  it('returns 403 when non-Admin accesses Admin-only route', async () => {
    const token = jwt.sign(
      { sub: 'usr-123', email: 'driver@parkease.com', role: 'Driver' },
      TEST_SECRET,
      {
        issuer: 'ParkEase.AuthService',
        audience: 'ParkEase.Clients',
        expiresIn: '1h',
      },
    );

    const res = await request(app)
      .get('/admin-only')
      .set('Authorization', `Bearer ${token}`);

    expect(res.status).toBe(403);
  });
});
