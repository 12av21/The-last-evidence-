import { NextFunction, Request, Response } from 'express';
import { z } from 'zod';
import { logger } from './logger.js';

export class AppError extends Error {
  public readonly statusCode: number;
  public readonly code: string;

  constructor(statusCode: number, message: string, code = 'APP_ERROR') {
    super(message);
    this.statusCode = statusCode;
    this.code = code;
  }
}

export function errorHandlerMiddleware(err: unknown, req: Request, res: Response, _next: NextFunction): void {
  if (err instanceof AppError) {
    res.status(err.statusCode).json({ error: err.message, code: err.code });
    return;
  }

  if (err instanceof z.ZodError) {
    res.status(400).json({ error: 'Validation failed', code: 'VALIDATION_ERROR', issues: err.issues });
    return;
  }

  logger.error({ err, path: req.path, method: req.method }, 'Unhandled backend error');
  res.status(500).json({ error: 'Internal server error', code: 'INTERNAL_ERROR' });
}
