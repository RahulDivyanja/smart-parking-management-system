import { Router } from 'express';
import swaggerUi from 'swagger-ui-express';
import { GatewayConfig } from '../config/env';

export function createDocsRouter(config: GatewayConfig): Router {
  const router = Router();

  const openApiSpec = {
    openapi: '3.0.3',
    info: {
      title: 'ParkEase Smart Parking - API Gateway',
      version: '1.0.0',
      description:
        'Unified API Gateway routing requests to Auth, Booking, Payment & Billing, Review & Feedback, and Notification microservices.',
    },
    servers: [{ url: `http://localhost:${config.port}`, description: 'API Gateway' }],
    components: {
      securitySchemes: {
        bearerAuth: {
          type: 'http',
          scheme: 'bearer',
          bearerFormat: 'JWT',
        },
      },
    },
    paths: {
      '/health': {
        get: { tags: ['Gateway'], summary: 'Gateway liveness check', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/health/services': {
        get: { tags: ['Gateway'], summary: 'Aggregated downstream health check', responses: { '200': { description: 'All UP' }, '207': { description: 'Partial/Degraded' } } },
      },
      '/api/v1/auth/register/driver': {
        post: { tags: ['Auth'], summary: 'Register a Driver', responses: { '201': { description: 'Created' } } },
      },
      '/api/v1/auth/register/owner': {
        post: { tags: ['Auth'], summary: 'Register a Parking Owner', responses: { '201': { description: 'Created' } } },
      },
      '/api/v1/auth/login': {
        post: { tags: ['Auth'], summary: 'Login and obtain JWT', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/auth/refresh': {
        post: { tags: ['Auth'], summary: 'Refresh JWT token', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/auth/logout': {
        post: { tags: ['Auth'], security: [{ bearerAuth: [] }], summary: 'Logout and revoke refresh token', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/auth/forgot-password': {
        post: { tags: ['Auth'], summary: 'Request password reset', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/auth/reset-password': {
        post: { tags: ['Auth'], summary: 'Reset password with token', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/auth/validate': {
        get: { tags: ['Auth'], security: [{ bearerAuth: [] }], summary: 'Validate current JWT', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/users/me': {
        get: { tags: ['Users'], security: [{ bearerAuth: [] }], summary: 'Get current user profile', responses: { '200': { description: 'OK' } } },
        put: { tags: ['Users'], security: [{ bearerAuth: [] }], summary: 'Update current user profile', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/users/change-password': {
        post: { tags: ['Users'], security: [{ bearerAuth: [] }], summary: 'Change password', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/admin/users': {
        get: { tags: ['Admin'], security: [{ bearerAuth: [] }], summary: 'List all users (Admin)', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/admin/users/{id}': {
        get: { tags: ['Admin'], security: [{ bearerAuth: [] }], summary: 'Get user by ID (Admin)', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/admin/users/{id}/status': {
        patch: { tags: ['Admin'], security: [{ bearerAuth: [] }], summary: 'Activate/deactivate user (Admin)', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/bookings': {
        post: { tags: ['Bookings'], security: [{ bearerAuth: [] }], summary: 'Create parking reservation', responses: { '201': { description: 'Created' } } },
      },
      '/api/v1/bookings/availability': {
        get: { tags: ['Bookings'], summary: 'Check facility availability', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/bookings/reference/{reference}': {
        get: { tags: ['Bookings'], security: [{ bearerAuth: [] }], summary: 'Get booking by reference', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/bookings/user/{userId}': {
        get: { tags: ['Bookings'], security: [{ bearerAuth: [] }], summary: 'Get user bookings', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/bookings/{id}': {
        get: { tags: ['Bookings'], security: [{ bearerAuth: [] }], summary: 'Get booking by ID', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/bookings/{id}/cancel': {
        patch: { tags: ['Bookings'], security: [{ bearerAuth: [] }], summary: 'Cancel booking', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/bookings/{id}/status': {
        patch: { tags: ['Bookings'], security: [{ bearerAuth: [] }], summary: 'Update booking status', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/payments': {
        post: { tags: ['Payments'], security: [{ bearerAuth: [] }], summary: 'Process payment', responses: { '201': { description: 'Created' } } },
      },
      '/api/v1/payments/reservation/{reservationId}': {
        get: { tags: ['Payments'], security: [{ bearerAuth: [] }], summary: 'Get payments by reservation', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/payments/user/{userId}': {
        get: { tags: ['Payments'], security: [{ bearerAuth: [] }], summary: 'Get user payment history', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/payments/{id}/receipt': {
        get: { tags: ['Payments'], security: [{ bearerAuth: [] }], summary: 'Get payment receipt', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/payments/{id}': {
        get: { tags: ['Payments'], security: [{ bearerAuth: [] }], summary: 'Get payment by ID', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/payments/{id}/status': {
        patch: { tags: ['Payments'], security: [{ bearerAuth: [] }], summary: 'Update payment status (Admin)', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/payments/{id}/refund': {
        post: { tags: ['Payments'], security: [{ bearerAuth: [] }], summary: 'Refund payment', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/invoices/{paymentId}': {
        post: { tags: ['Invoices'], security: [{ bearerAuth: [] }], summary: 'Generate invoice for payment', responses: { '201': { description: 'Created' } } },
      },
      '/api/v1/invoices/payment/{paymentId}': {
        get: { tags: ['Invoices'], security: [{ bearerAuth: [] }], summary: 'Get invoice by payment ID', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/invoices/{id}': {
        get: { tags: ['Invoices'], security: [{ bearerAuth: [] }], summary: 'Get invoice by ID', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/reviews': {
        post: { tags: ['Reviews'], security: [{ bearerAuth: [] }], summary: 'Submit a review', responses: { '201': { description: 'Created' } } },
      },
      '/api/v1/reviews/facility/{facilityId}/rating': {
        get: { tags: ['Reviews'], summary: 'Get facility average rating', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/reviews/facility/{facilityId}/summary': {
        get: { tags: ['Reviews'], summary: 'Get facility rating summary', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/reviews/facility/{facilityId}': {
        get: { tags: ['Reviews'], summary: 'Get facility reviews', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/reviews/user/{userId}': {
        get: { tags: ['Reviews'], security: [{ bearerAuth: [] }], summary: 'Get reviews by user', responses: { '200': { description: 'OK' } } },
      },
      '/api/v1/reviews/{id}': {
        get: { tags: ['Reviews'], summary: 'Get review by ID', responses: { '200': { description: 'OK' } } },
        patch: { tags: ['Reviews'], security: [{ bearerAuth: [] }], summary: 'Update review', responses: { '200': { description: 'OK' } } },
        delete: { tags: ['Reviews'], security: [{ bearerAuth: [] }], summary: 'Delete review', responses: { '200': { description: 'OK' } } },
      },
    },
  };

  router.get('/api-docs.json', (_req, res) => {
    res.json(openApiSpec);
  });

  router.use('/api-docs', swaggerUi.serve, swaggerUi.setup(openApiSpec));

  return router;
}
