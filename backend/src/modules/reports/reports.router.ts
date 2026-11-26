import { NextFunction, Request, RequestHandler, Response, Router } from 'express';
import { z } from 'zod';
import { AppError } from '../../infra/errors.js';
import { IBackendStore } from '../../infra/store.js';
import { AuthenticatedRequest } from '../auth/auth.middleware.js';

const createReportSchema = z.object({
  reportedId: z.string().uuid(),
  matchId: z.string().uuid().nullable().optional(),
  reason: z.enum(['CHEATING', 'HARASSMENT', 'GRIEFING', 'VOICE_ABUSE', 'OTHER']),
  details: z.string().trim().max(500).nullable().optional()
});

export function createReportsRouter(store: IBackendStore, authMiddleware: RequestHandler): Router {
  const router = Router();

  router.post('/', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const parsed = createReportSchema.parse(req.body);
      const report = await store.createPlayerReport({
        reporterId: caller.userId,
        reportedId: parsed.reportedId,
        matchId: parsed.matchId ?? null,
        reason: parsed.reason,
        details: parsed.details ?? null
      });

      res.status(201).json({
        reportId: report.id,
        status: report.status,
        createdAt: report.createdAt
      });
    } catch (err) {
      next(err);
    }
  });

  return router;
}
