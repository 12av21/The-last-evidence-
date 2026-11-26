import { NextFunction, Request, RequestHandler, Response, Router } from 'express';
import { AppError } from '../../infra/errors.js';
import { IBackendStore } from '../../infra/store.js';
import { AuthenticatedRequest } from '../auth/auth.middleware.js';

export function createAchievementsRouter(store: IBackendStore, authMiddleware: RequestHandler): Router {
  const router = Router();

  router.get('/me', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const achievements = await store.listAchievementsForUser(caller.userId);
      res.status(200).json({ achievements });
    } catch (err) {
      next(err);
    }
  });

  return router;
}
