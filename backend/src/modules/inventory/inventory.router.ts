import { NextFunction, Request, RequestHandler, Response, Router } from 'express';
import { z } from 'zod';
import { AppError } from '../../infra/errors.js';
import { IBackendStore, StoredCosmeticSlot } from '../../infra/store.js';
import { AuthenticatedRequest } from '../auth/auth.middleware.js';

const purchaseCosmeticSchema = z.object({
  cosmeticId: z.string().trim().min(1).max(64)
});

const COSMETIC_SLOTS: readonly StoredCosmeticSlot[] = [
  'HAIRSTYLE',
  'SUIT',
  'CASUAL',
  'LUXURY_CLOTHING',
  'SHOES',
  'WATCH',
  'GLASSES',
  'CHAIN',
  'BACKPACK',
  'HAT',
  'EMOTE',
  'CHARACTER_SKIN',
  'HELICOPTER_SKIN',
  'VEHICLE_SKIN'
] as const;

const equipSchema = z.object({
  slot: z.enum(COSMETIC_SLOTS as [StoredCosmeticSlot, ...StoredCosmeticSlot[]]),
  cosmeticId: z.string().trim().min(1).max(64)
});

export function createInventoryRouter(store: IBackendStore, authMiddleware: RequestHandler): Router {
  const router = Router();

  router.get('/catalog', async (_req: Request, res: Response, next: NextFunction) => {
    try {
      const [characters, cosmetics] = await Promise.all([store.listCharacters(), store.listCosmetics()]);
      res.status(200).json({ characters, cosmetics });
    } catch (err) {
      next(err);
    }
  });

  router.post('/purchase', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const { cosmeticId } = purchaseCosmeticSchema.parse(req.body);
      const updated = await store.purchaseCosmeticWithCoins(caller.userId, cosmeticId);
      res.status(200).json(updated);
    } catch (err) {
      next(err);
    }
  });

  router.put('/equip', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const { slot, cosmeticId } = equipSchema.parse(req.body);
      const profile = await store.equipCosmetic(caller.userId, slot, cosmeticId);
      res.status(200).json({ profile });
    } catch (err) {
      next(err);
    }
  });

  return router;
}
