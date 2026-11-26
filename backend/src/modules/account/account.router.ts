import { NextFunction, Request, RequestHandler, Response, Router } from 'express';
import { AppError } from '../../infra/errors.js';
import { ILeaderboardCache } from '../../infra/redis.js';
import { IBackendStore } from '../../infra/store.js';
import { AuthenticatedRequest } from '../auth/auth.middleware.js';

export function createAccountRouter(
  store: IBackendStore,
  cache: ILeaderboardCache,
  authMiddleware: RequestHandler
): Router {
  const router = Router();

  router.get('/me', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const user = await store.findUserById(caller.userId);
      if (!user) throw new AppError(404, 'User not found', 'USER_NOT_FOUND');

      res.status(200).json({
        userId: user.id,
        firebaseUid: user.firebaseUid,
        email: user.email,
        createdAt: user.createdAt
      });
    } catch (err) {
      next(err);
    }
  });

  router.delete('/me', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      await store.deleteUserAccount(caller.userId);
      await cache.removePlayer(caller.userId);
      res.status(200).json({ deleted: true });
    } catch (err) {
      next(err);
    }
  });

  return router;
}
