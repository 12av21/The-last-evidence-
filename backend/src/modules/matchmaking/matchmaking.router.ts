import { Router, Request, Response, NextFunction } from 'express';
import { z } from 'zod';
import { MatchmakingError, MatchmakingService } from './matchmaking.service.js';

const quickMatchSchema = z.object({
  userId: z.string().min(1).max(128),
  displayName: z.string().min(1).max(32),
  characterId: z.string().min(1).max(64)
});

const createPrivateRoomSchema = z.object({
  userId: z.string().min(1).max(128),
  displayName: z.string().min(1).max(32),
  characterId: z.string().min(1).max(64),
  durationMinutes: z.number().min(10).max(35).optional()
});

const joinPrivateRoomSchema = z.object({
  roomCode: z.string().length(6),
  userId: z.string().min(1).max(128),
  displayName: z.string().min(1).max(32),
  characterId: z.string().min(1).max(64)
});

const readySchema = z.object({
  userId: z.string().min(1).max(128),
  isReady: z.boolean()
});

const inviteSchema = z.object({
  fromUserId: z.string().min(1).max(128),
  toUserId: z.string().min(1).max(128),
  roomId: z.string().uuid()
});

const reconnectSchema = z.object({
  matchId: z.string().uuid(),
  userId: z.string().min(1).max(128),
  token: z.string().min(16)
});

export function createMatchmakingRouter(service: MatchmakingService = new MatchmakingService()): Router {
  const router = Router();

  router.post('/quick-match', (req: Request, res: Response, next: NextFunction) => {
    try {
      const parsed = quickMatchSchema.parse(req.body);
      const result = service.enqueueQuickMatch(parsed.userId, parsed.displayName, parsed.characterId);
      res.status(200).json(result);
    } catch (err) {
      next(err);
    }
  });

  router.post('/private-rooms', (req: Request, res: Response, next: NextFunction) => {
    try {
      const parsed = createPrivateRoomSchema.parse(req.body);
      const room = service.createPrivateRoom(
        parsed.userId,
        parsed.displayName,
        parsed.characterId,
        parsed.durationMinutes ?? 25
      );
      res.status(201).json(room);
    } catch (err) {
      next(err);
    }
  });

  router.post('/private-rooms/join', (req: Request, res: Response, next: NextFunction) => {
    try {
      const parsed = joinPrivateRoomSchema.parse(req.body);
      const room = service.joinPrivateRoomByCode(
        parsed.roomCode,
        parsed.userId,
        parsed.displayName,
        parsed.characterId
      );
      res.status(200).json(room);
    } catch (err) {
      next(err);
    }
  });

  router.post('/rooms/:roomId/ready', (req: Request, res: Response, next: NextFunction) => {
    try {
      const roomId = z.string().uuid().parse(req.params.roomId);
      const parsed = readySchema.parse(req.body);
      const room = service.setPlayerReady(roomId, parsed.userId, parsed.isReady);
      res.status(200).json(room);
    } catch (err) {
      next(err);
    }
  });

  router.post('/invites', (req: Request, res: Response, next: NextFunction) => {
    try {
      const parsed = inviteSchema.parse(req.body);
      const invite = service.sendFriendInvite(parsed.fromUserId, parsed.toUserId, parsed.roomId);
      res.status(201).json(invite);
    } catch (err) {
      next(err);
    }
  });

  router.post('/reconnect', (req: Request, res: Response, next: NextFunction) => {
    try {
      const parsed = reconnectSchema.parse(req.body);
      const room = service.redeemReconnectTicket(parsed.matchId, parsed.userId, parsed.token);
      res.status(200).json(room);
    } catch (err) {
      next(err);
    }
  });

  router.use((err: unknown, _req: Request, res: Response, _next: NextFunction) => {
    if (err instanceof MatchmakingError) {
      res.status(err.statusCode).json({ error: err.message });
      return;
    }
    if (err instanceof z.ZodError) {
      res.status(400).json({ error: 'Validation failed', issues: err.issues });
      return;
    }
    res.status(500).json({ error: 'Internal server error' });
  });

  return router;
}
