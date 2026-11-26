import crypto from 'node:crypto';
import { NextFunction, Request, RequestHandler, Response } from 'express';
import { applicationDefault, getApps, initializeApp } from 'firebase-admin/app';
import { getAuth } from 'firebase-admin/auth';
import { AppError } from '../../infra/errors.js';
import { IBackendStore } from '../../infra/store.js';

export interface VerifiedTokenClaims {
  uid: string;
  email: string | null;
}

export interface ITokenVerifier {
  verifyIdToken(idToken: string): Promise<VerifiedTokenClaims>;
}

export interface AuthenticatedCaller {
  userId: string;
  firebaseUid: string;
  email: string | null;
}

export interface AuthenticatedRequest extends Request {
  auth?: AuthenticatedCaller;
}

export class FirebaseAdminTokenVerifier implements ITokenVerifier {
  constructor(projectId?: string) {
    if (getApps().length === 0) {
      initializeApp(
        projectId
          ? { credential: applicationDefault(), projectId }
          : { credential: applicationDefault() }
      );
    }
  }

  public async verifyIdToken(idToken: string): Promise<VerifiedTokenClaims> {
    const decoded = await getAuth().verifyIdToken(idToken, true);
    return {
      uid: decoded.uid,
      email: decoded.email ?? null
    };
  }
}

export function requireFirebaseAuth(store: IBackendStore, verifier: ITokenVerifier): RequestHandler {
  return async (req: Request, _res: Response, next: NextFunction): Promise<void> => {
    try {
      const authHeader = req.header('authorization') ?? '';
      const match = /^Bearer\s+(.+)$/i.exec(authHeader.trim());
      if (!match || !match[1]) {
        next(new AppError(401, 'Missing or malformed Bearer authorization header', 'UNAUTHORIZED'));
        return;
      }

      let claims: VerifiedTokenClaims;
      try {
        claims = await verifier.verifyIdToken(match[1]);
      } catch {
        next(new AppError(401, 'Invalid or expired Firebase ID token', 'INVALID_TOKEN'));
        return;
      }

      const user = await store.findOrCreateUserByFirebaseUid(claims.uid, claims.email);
      if (user.isBanned) {
        next(new AppError(403, 'Account is suspended', 'ACCOUNT_BANNED'));
        return;
      }

      (req as AuthenticatedRequest).auth = {
        userId: user.id,
        firebaseUid: user.firebaseUid,
        email: user.email
      };
      next();
    } catch (err) {
      next(err);
    }
  };
}

export function requireDedicatedServerKey(expectedKey: string | undefined): RequestHandler {
  return (req: Request, _res: Response, next: NextFunction): void => {
    if (!expectedKey || expectedKey.trim().length < 16) {
      next(new AppError(503, 'Dedicated server key is not configured on backend', 'SERVER_KEY_UNCONFIGURED'));
      return;
    }

    const provided = req.header('x-dedicated-server-key') ?? '';
    const expectedBuf = Buffer.from(expectedKey, 'utf8');
    const providedBuf = Buffer.from(provided, 'utf8');

    if (expectedBuf.length !== providedBuf.length || !crypto.timingSafeEqual(expectedBuf, providedBuf)) {
      next(new AppError(403, 'Unauthorized dedicated server credentials', 'FORBIDDEN_DEDICATED_SERVER'));
      return;
    }

    next();
  };
}
