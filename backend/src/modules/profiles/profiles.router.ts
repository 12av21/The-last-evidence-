import { NextFunction, Request, RequestHandler, Response, Router } from 'express';
import { z } from 'zod';
import { AppError } from '../../infra/errors.js';
import { IBackendStore } from '../../infra/store.js';
import { AuthenticatedRequest } from '../auth/auth.middleware.js';

const updateProfileSchema = z.object({
  displayName: z.string().trim().min(2).max(24).optional(),
  avatarId: z.string().trim().min(1).max(64).nullable().optional(),
  characterId: z.string().trim().min(1).max(64).optional()
});

export function createProfilesRouter(store: IBackendStore, authMiddleware: RequestHandler): Router {
  const router = Router();

  router.get('/me', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const data = await store.getProfileWithInventory(caller.userId);
      if (!data) throw new AppError(404, 'Player profile not found', 'PROFILE_NOT_FOUND');

      res.status(200).json(data);
    } catch (err) {
      next(err);
    }
  });

  router.patch('/me', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const parsed = updateProfileSchema.parse(req.body);
      const updated = await store.updateProfile(caller.userId, parsed);
      res.status(200).json({ profile: updated });
    } catch (err) {
      next(err);
    }
  });

  return router;
}
