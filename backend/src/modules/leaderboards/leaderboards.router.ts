import { NextFunction, Request, Response, Router } from 'express';
import { z } from 'zod';
import { ILeaderboardCache } from '../../infra/redis.js';
import { IBackendStore } from '../../infra/store.js';

const querySchema = z.object({
  limit: z.coerce.number().int().min(1).max(100).default(25)
});

export function createLeaderboardsRouter(store: IBackendStore, cache: ILeaderboardCache): Router {
  const router = Router();

  router.get('/global', async (req: Request, res: Response, next: NextFunction) => {
    try {
      const { limit } = querySchema.parse(req.query);
      let entries = await cache.getTopEntries(limit);

      if (entries.length === 0) {
        const dbTop = await store.getTopProfileScores(limit);
        for (const row of dbTop) {
          await cache.upsertPlayerScore(row);
        }
        entries = dbTop.map((row, index) => ({
          rank: index + 1,
          ...row
        }));
      }

      res.status(200).json({ entries });
    } catch (err) {
      next(err);
    }
  });

  return router;
}
