import express, { Express } from 'express';
import helmet from 'helmet';
import cors from 'cors';
import rateLimit from 'express-rate-limit';
import { pinoHttp } from 'pino-http';
import { loadEnv, EnvConfig } from './config/env.js';
import { AppError, errorHandlerMiddleware } from './infra/errors.js';
import { logger } from './infra/logger.js';
import { getPrismaClient } from './infra/prisma.js';
import { ILeaderboardCache, InMemoryLeaderboardCache, RedisLeaderboardCache } from './infra/redis.js';
import { IBackendStore, InMemoryBackendStore, PrismaBackendStore } from './infra/store.js';
import {
  FirebaseAdminTokenVerifier,
  ITokenVerifier,
  requireDedicatedServerKey,
  requireFirebaseAuth
} from './modules/auth/auth.middleware.js';
import { createAccountRouter } from './modules/account/account.router.js';
import { createAchievementsRouter } from './modules/achievements/achievements.router.js';
import { createInventoryRouter } from './modules/inventory/inventory.router.js';
import { createLeaderboardsRouter } from './modules/leaderboards/leaderboards.router.js';
import { createMatchesRouter } from './modules/matches/matches.router.js';
import { MatchesService } from './modules/matches/matches.service.js';
import { createMatchmakingRouter } from './modules/matchmaking/matchmaking.router.js';
import { createProfilesRouter } from './modules/profiles/profiles.router.js';
import {
  IGooglePlayReceiptVerifier,
  PurchasesService,
  RsaGooglePlayReceiptVerifier
} from './modules/purchases/purchases.service.js';
import { createPurchasesRouter } from './modules/purchases/purchases.router.js';
import { createReportsRouter } from './modules/reports/reports.router.js';

export interface AppDependencies {
  env?: EnvConfig;
  store?: IBackendStore;
  leaderboardCache?: ILeaderboardCache;
  tokenVerifier?: ITokenVerifier;
  receiptVerifier?: IGooglePlayReceiptVerifier;
}

export function createApp(deps: AppDependencies = {}): Express {
  const env = deps.env ?? loadEnv();
  const store: IBackendStore =
    deps.store ??
    (env.DATABASE_URL ? new PrismaBackendStore(getPrismaClient()) : new InMemoryBackendStore());
  const leaderboardCache: ILeaderboardCache =
    deps.leaderboardCache ??
    (env.REDIS_URL ? new RedisLeaderboardCache(env.REDIS_URL) : new InMemoryLeaderboardCache());
  const tokenVerifier: ITokenVerifier =
    deps.tokenVerifier ?? new FirebaseAdminTokenVerifier(env.FIREBASE_PROJECT_ID);
  const receiptVerifier: IGooglePlayReceiptVerifier =
    deps.receiptVerifier ??
    new RsaGooglePlayReceiptVerifier(env.GOOGLE_PLAY_PACKAGE_NAME, env.GOOGLE_PLAY_PUBLIC_KEY);

  const authMiddleware = requireFirebaseAuth(store, tokenVerifier);
  const dedicatedServerMiddleware = requireDedicatedServerKey(env.DEDICATED_SERVER_API_KEY);

  const matchesService = new MatchesService(store, leaderboardCache);
  const purchasesService = new PurchasesService(store, receiptVerifier);

  const allowedOrigins = env.CORS_ORIGINS.split(',')
    .map((o) => o.trim())
    .filter((o) => o.length > 0 && o !== '*');

  const app = express();
  app.disable('x-powered-by');
  app.use(helmet());
  app.use(
    cors({
      origin: (origin, callback) => {
        // Mobile native clients omit Origin; browser origins must match explicit allowlist.
        if (!origin || allowedOrigins.includes(origin)) {
          callback(null, true);
          return;
        }
        callback(new AppError(403, 'Origin not allowed by CORS', 'CORS_FORBIDDEN'));
      },
      credentials: true
    })
  );
  app.use(express.json({ limit: '64kb' }));
  if (env.NODE_ENV !== 'test') {
    app.use(pinoHttp({ logger }));
  }

  const standardApiLimiter = rateLimit({
    windowMs: 60_000,
    max: 120,
    standardHeaders: true,
    legacyHeaders: false
  });

  const sensitiveActionLimiter = rateLimit({
    windowMs: 60_000,
    max: 20,
    standardHeaders: true,
    legacyHeaders: false
  });

  app.use('/api/v1/matchmaking', rateLimit({ windowMs: 60_000, max: 60, standardHeaders: true, legacyHeaders: false }), createMatchmakingRouter());
  app.use('/api/v1/profiles', standardApiLimiter, createProfilesRouter(store, authMiddleware));
  app.use('/api/v1/inventory', standardApiLimiter, createInventoryRouter(store, authMiddleware));
  app.use('/api/v1/matches', standardApiLimiter, createMatchesRouter(store, matchesService, authMiddleware, dedicatedServerMiddleware));
  app.use('/api/v1/leaderboards', standardApiLimiter, createLeaderboardsRouter(store, leaderboardCache));
  app.use('/api/v1/achievements', standardApiLimiter, createAchievementsRouter(store, authMiddleware));
  app.use('/api/v1/purchases', sensitiveActionLimiter, createPurchasesRouter(purchasesService, authMiddleware));
  app.use('/api/v1/reports', sensitiveActionLimiter, createReportsRouter(store, authMiddleware));
  app.use('/api/v1/account', sensitiveActionLimiter, createAccountRouter(store, leaderboardCache, authMiddleware));

  app.get('/health', (_req, res) => {
    res.status(200).json({
      service: 'the-last-evidence-backend',
      phase: 10,
      status: 'ok'
    });
  });

  app.use(errorHandlerMiddleware);

  return app;
}

const app = createApp();
export { app };
