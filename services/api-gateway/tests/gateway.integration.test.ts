import http from 'http';
import express, { Request, Response } from 'express';
import jwt from 'jsonwebtoken';
import request from 'supertest';
import { createApp } from '../src/app';
import { GatewayConfig, loadConfig } from '../src/config/env';

const TEST_SECRET = 'super-secret-test-key-at-least-32-chars!!';

function startMockUpstream(): Promise<{
  server: http.Server;
  url: string;
  lastRequests: Array<{ method: string; url: string; headers: http.IncomingHttpHeaders }>;
}> {
  const lastRequests: Array<{
    method: string;
    url: string;
    headers: http.IncomingHttpHeaders;
  }> = [];

  const mockApp = express();
  mockApp.use(express.json());
  mockApp.get('/health', (_req: Request, res: Response) => {
    res.json({ status: 'UP' });
  });
  mockApp.get('/swagger/v1/swagger.json', (_req: Request, res: Response) => {
    res.json({ openapi: '3.0.1' });
  });
  mockApp.all('*', (req: Request, res: Response) => {
    lastRequests.push({
      method: req.method,
      url: req.originalUrl,
      headers: req.headers,
    });
    res.status(200).json({
      proxied: true,
      method: req.method,
      path: req.originalUrl,
      body: req.body,
      userId: req.header('x-user-id'),
      userRole: req.header('x-user-role'),
    });
  });

  return new Promise((resolve) => {
    const server = mockApp.listen(0, '127.0.0.1', () => {
      const address = server.address();
      const port = typeof address === 'object' && address ? address.port : 0;
      resolve({ server, url: `http://127.0.0.1:${port}`, lastRequests });
    });
  });
}

describe('API Gateway Integration', () => {
  let mock: Awaited<ReturnType<typeof startMockUpstream>>;
  let app: ReturnType<typeof createApp>;

  const signToken = (role = 'Driver') =>
    jwt.sign({ sub: 'usr-42', email: 'test@parkease.com', role }, TEST_SECRET, {
      issuer: 'ParkEase.AuthService',
      audience: 'ParkEase.Clients',
      expiresIn: '1h',
    });

  beforeAll(async () => {
    mock = await startMockUpstream();
    const base = loadConfig();
    const config: GatewayConfig = {
      ...base,
      jwt: {
        secret: TEST_SECRET,
        issuer: 'ParkEase.AuthService',
        audience: 'ParkEase.Clients',
      },
      services: {
        auth: mock.url,
        facility: mock.url,
        booking: mock.url,
        payment: mock.url,
        notification: mock.url,
        review: mock.url,
      },
      rateLimit: {
        windowMs: 60_000,
        max: 1000,
        authWindowMs: 60_000,
        authMax: 1000,
      },
    };
    app = createApp(config);
  });

  afterAll(async () => {
    await new Promise<void>((resolve) => mock.server.close(() => resolve()));
  });

  it('returns 200 on gateway /health', async () => {
    const res = await request(app).get('/health');
    expect(res.status).toBe(200);
    expect(res.body.status).toBe('UP');
    expect(res.body.service).toBe('parkease-api-gateway');
  });

  it('aggregates downstream health checks on /api/v1/health/services', async () => {
    const res = await request(app).get('/api/v1/health/services');
    expect(res.status).toBe(200);
    expect(res.body.overall).toBe('UP');
    expect(res.body.services).toHaveLength(5);
  });

  it('rewrites public auth login route without requiring JWT', async () => {
    const res = await request(app)
      .post('/api/v1/auth/login')
      .send({ email: 'a@b.com', password: 'Password1!' });

    expect(res.status).toBe(200);
    expect(res.body.path).toBe('/api/auth/login');
    expect(res.body.body).toEqual({ email: 'a@b.com', password: 'Password1!' });
  });

  it('enforces JWT on protected booking creation and preserves path', async () => {
    const unauth = await request(app).post('/api/v1/bookings').send({});
    expect(unauth.status).toBe(401);

    const auth = await request(app)
      .post('/api/v1/bookings')
      .set('Authorization', `Bearer ${signToken('Driver')}`)
      .send({ facilityId: 'FAC-1' });

    expect(auth.status).toBe(200);
    expect(auth.body.path).toBe('/api/v1/bookings');
    expect(auth.body.userId).toBe('usr-42');
    expect(auth.body.userRole).toBe('Driver');
  });

  it('allows public booking availability check with query params', async () => {
    const res = await request(app).get(
      '/api/v1/bookings/availability?facilityId=FAC-1&startTime=2026-12-01T10:00:00Z',
    );
    expect(res.status).toBe(200);
    expect(res.body.path).toBe(
      '/api/v1/bookings/availability?facilityId=FAC-1&startTime=2026-12-01T10:00:00Z',
    );
  });

  it('rewrites payment and invoice paths and enforces Admin on payment status update', async () => {
    const driverPatch = await request(app)
      .patch('/api/v1/payments/pay-1/status')
      .set('Authorization', `Bearer ${signToken('Driver')}`)
      .send({ status: 'PAID' });
    expect(driverPatch.status).toBe(403);

    const adminPatch = await request(app)
      .patch('/api/v1/payments/pay-1/status')
      .set('Authorization', `Bearer ${signToken('Admin')}`)
      .send({ status: 'PAID' });
    expect(adminPatch.status).toBe(200);
    expect(adminPatch.body.path).toBe('/payments/pay-1/status');

    const invoiceRes = await request(app)
      .get('/api/v1/invoices/inv-99')
      .set('Authorization', `Bearer ${signToken('Driver')}`);
    expect(invoiceRes.status).toBe(200);
    expect(invoiceRes.body.path).toBe('/invoices/inv-99');
  });

  it('rewrites review routes and enforces auth on user reviews and mutations', async () => {
    const pub = await request(app).get('/api/v1/reviews/facility/FAC-1/summary');
    expect(pub.status).toBe(200);
    expect(pub.body.path).toBe('/reviews/facility/FAC-1/summary');

    const userReviewsUnauth = await request(app).get('/api/v1/reviews/user/usr-42');
    expect(userReviewsUnauth.status).toBe(401);

    const userReviewsAuth = await request(app)
      .get('/api/v1/reviews/user/usr-42')
      .set('Authorization', `Bearer ${signToken('Driver')}`);
    expect(userReviewsAuth.status).toBe(200);
    expect(userReviewsAuth.body.path).toBe('/reviews/user/usr-42');
  });

  it('returns 502 when an upstream service is unreachable', async () => {
    const base = loadConfig();
    const downApp = createApp({
      ...base,
      services: {
        ...base.services,
        booking: 'http://127.0.0.1:59999',
      },
    });

    const res = await request(downApp).get('/api/v1/bookings/availability');
    expect(res.status).toBe(502);
    expect(res.body.success).toBe(false);
  });
});
