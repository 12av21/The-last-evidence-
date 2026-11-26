import { NextFunction, Request, RequestHandler, Response, Router } from 'express';
import { z } from 'zod';
import { AppError } from '../../infra/errors.js';
import { IBackendStore } from '../../infra/store.js';
import { AuthenticatedRequest } from '../auth/auth.middleware.js';
import { MatchesService } from './matches.service.js';

const recordMatchSchema = z.object({
  matchId: z.string().uuid(),
  roomCode: z.string().max(12).nullable().optional(),
  mode: z.enum(['CLASSIC_MULTIPLAYER', 'SOLO_PRACTICE', 'PRIVATE_ROOM']),
  mapId: z.string().min(1).max(64).default('billionaire_mansion'),
  durationSec: z.number().int().min(0).max(7200),
  serverRegion: z.string().min(1).max(32),
  outcome: z.enum(['DETECTIVES_WIN_ACCUSATION', 'THIEF_WIN_ESCAPE', 'THIEF_WIN_TIMEOUT', 'ABORTED']),
  thiefUserId: z.string().min(1).max(128),
  accusedUserId: z.string().max(128).nullable().optional(),
  accusationValid: z.boolean().nullable().optional(),
  extracted: z.boolean(),
  players: z
    .array(
      z.object({
        userId: z.string().min(1).max(128),
        assignedRole: z.enum(['DETECTIVE', 'THIEF']),
        cluesFound: z.number().int().min(0).max(500),
        tamperFound: z.number().int().min(0).max(200),
        destroyedEv: z.number().int().min(0).max(200),
        disconnected: z.boolean()
      })
    )
    .min(1)
    .max(6),
  auditEvents: z
    .array(
      z.object({
        evidenceId: z.string().min(1).max(128),
        actorUserId: z.string().min(1).max(128),
        actionType: z.string().min(1).max(64),
        zoneId: z.string().min(1).max(64),
        integrityBefore: z.number().min(0).max(1),
        integrityAfter: z.number().min(0).max(1)
      })
    )
    .default([])
});

export function createMatchesRouter(
  store: IBackendStore,
  matchesService: MatchesService,
  authMiddleware: RequestHandler,
  dedicatedServerMiddleware: RequestHandler
): Router {
  const router = Router();

  // Only the authoritative Photon Fusion 2 dedicated server may submit completed match stats.
  router.post('/record', dedicatedServerMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const parsed = recordMatchSchema.parse(req.body);
      const result = await matchesService.recordAuthoritativeMatch(parsed);
      res.status(201).json(result);
    } catch (err) {
      next(err);
    }
  });

  router.get('/history', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const limit = z.coerce.number().int().min(1).max(50).default(20).parse(req.query.limit);
      const history = await matchesService.getUserMatchHistory(caller.userId, limit);
      res.status(200).json({ history });
    } catch (err) {
      next(err);
    }
  });

  router.get('/:matchId/audit', authMiddleware, async (req: Request, res: Response, next: NextFunction) => {
    try {
      const caller = (req as AuthenticatedRequest).auth;
      if (!caller) throw new AppError(401, 'Unauthorized', 'UNAUTHORIZED');

      const matchId = z.string().uuid().parse(req.params.matchId);
      const meta = await store.getMatchParticipantIds(matchId);
      if (!meta) throw new AppError(404, 'Match not found', 'MATCH_NOT_FOUND');
      if (!meta.endedAt) {
        throw new AppError(403, 'Audit log is sealed while match is active', 'AUDIT_SEALED');
      }
      if (!meta.participantIds.includes(caller.userId)) {
        throw new AppError(403, 'Only match participants may inspect match audit logs', 'FORBIDDEN');
      }

      const events = await store.getMatchAuditEvents(matchId);
      res.status(200).json({ matchId, events });
    } catch (err) {
      next(err);
    }
  });

  return router;
}
