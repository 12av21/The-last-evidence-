import { NextFunction, Request, RequestHandler, Response, Router } from 'express';
import { z } from 'zod';
import { AppError } from '../../infra/errors.js';
import { AuthenticatedRequest } from '../auth/auth.middleware.js';
import { PurchasesService } from './purchases.service.js';

const verifyReceiptSchema = z.object({
  packageName: z.string().trim().min(3).max(128),
  productId: z.string().trim().min(1).max(64),
  receiptToken: z.string().trim().min(16).max(512),
  signatureBase64: z.string().trim().min(16).max(2048).optional()
});

export function createPurchasesRouter(service: PurchasesService, authMiddleware: RequestHandler): Router {
  const router = Router();

  router.post('/verify-google-play', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const parsed = verifyReceiptSchema.parse(req.body);
      const result = await service.verifyAndGrantGooglePlayPurchase(caller.userId, parsed);
      res.status(200).json(result);
    } catch (err) {
      next(err);
    }
  });

  return router;
}
