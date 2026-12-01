const express = require('express');
const swaggerUi = require('swagger-ui-express');
const swaggerSpec = require('./config/swagger');

const app = express();

app.use(express.json());

// Swagger API Documentation
app.use('/api-docs', swaggerUi.serve, swaggerUi.setup(swaggerSpec));

/**
 * @swagger
 * /health:
 *   get:
 *     summary: Check Notification Service health
 *     description: Returns the current health status of the Notification Service.
 *     tags:
 *       - Health
 *     responses:
 *       200:
 *         description: Notification Service is running successfully.
 *         content:
 *           application/json:
 *             schema:
 *               type: object
 *               properties:
 *                 service:
 *                   type: string
 *                   example: parkease-notification-service
 *                 status:
 *                   type: string
 *                   example: UP
 *                 timestamp:
 *                   type: string
 *                   format: date-time
 *                   example: '2026-12-01T10:30:00.000Z'
 */
app.get('/health', (req, res) => {
  res.status(200).json({
    service: 'parkease-notification-service',
    status: 'UP',
    timestamp: new Date().toISOString()
  });
});

module.exports = app;