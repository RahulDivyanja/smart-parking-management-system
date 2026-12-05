import { NextFunction, Request, Response } from 'express';

export function notFoundHandler(req: Request, res: Response): void {
  res.status(404).json({
    success: false,
    message: `Route ${req.method} ${req.originalUrl} not found on API Gateway.`,
    requestId: req.header('x-request-id'),
  });
}

export function errorHandler(
  err: Error,
  req: Request,
  res: Response,
  _next: NextFunction,
): void {
  if (process.env.NODE_ENV !== 'test') {
    console.error(`[GatewayError] ${req.header('x-request-id')}:`, err);
  }

  if (res.headersSent) {
    return;
  }

  res.status(500).json({
    success: false,
    message: 'Internal API Gateway error.',
    requestId: req.header('x-request-id'),
  });
}
