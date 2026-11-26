import crypto from 'node:crypto';
import http from 'node:http';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { InMemoryLeaderboardCache } from '../src/infra/redis.js';
import { InMemoryBackendStore } from '../src/infra/store.js';
import { ITokenVerifier, VerifiedTokenClaims } from '../src/modules/auth/auth.middleware.js';
import { RoleAssignmentService } from '../src/modules/matches/role-assignment.service.js';
import { RsaGooglePlayReceiptVerifier } from '../src/modules/purchases/purchases.service.js';
import { createApp } from '../src/server.js';

class SecurityStubVerifier implements ITokenVerifier {
  public async verifyIdToken(idToken: string): Promise<VerifiedTokenClaims> {
    if (idToken === 'valid_detective') {
      return { uid: 'fb_sec_det', email: 'det@example.com' };
    }
    if (idToken === 'valid_banned') {
      return { uid: 'fb_sec_banned', email: 'banned@example.com' };
    }
    throw new Error('Unauthorized token');
  }
}

describe('Phase 11 Security & Anti-Cheat Regression Suite', () => {
  const dedicatedKey = 'super_secure_dedicated_key_123456';
  const store = new InMemoryBackendStore();
  const cache = new InMemoryLeaderboardCache();
  const verifier = new SecurityStubVerifier();

  const app = createApp({
    env: {
      PORT: 0,
      NODE_ENV: 'test',
      DEDICATED_SERVER_API_KEY: dedicatedKey,
      GOOGLE_PLAY_PACKAGE_NAME: 'com.aistudio.lastevidence.kxmpzq',
      CORS_ORIGINS: 'https://trusted.thelastevidence.app'
    },
    store,
    leaderboardCache: cache,
    tokenVerifier: verifier,
    receiptVerifier: new RsaGooglePlayReceiptVerifier('com.aistudio.lastevidence.kxmpzq')
  });

  let server: http.Server;
  let baseUrl = '';

  beforeAll(async () => {
    const bannedUser = await store.findOrCreateUserByFirebaseUid('fb_sec_banned', 'banned@example.com');
    bannedUser.isBanned = true;

    await new Promise<void>((resolve) => {
      server = app.listen(0, '127.0.0.1', () => {
        const addr = server.address();
        if (addr && typeof addr === 'object') {
          baseUrl = `http://127.0.0.1:${addr.port}`;
        }
        resolve();
      });
    });
  });

  afterAll(async () => {
    await new Promise<void>((resolve) => server.close(() => resolve()));
  });

  it('rejects suspended/banned accounts even with a valid Firebase token', async () => {
    const res = await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: { Authorization: 'Bearer valid_banned' }
    });
    expect(res.status).toBe(403);
    const json = (await res.json()) as { code: string };
    expect(json.code).toBe('ACCOUNT_BANNED');
  });

  it('rejects untrusted browser CORS origins on authenticated APIs', async () => {
    const res = await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: {
        Authorization: 'Bearer valid_detective',
        Origin: 'https://evil-attacker.example'
      }
    });
    expect(res.status).toBe(403);
  });

  it('rejects malformed, negative, or client-forged match score submissions', async () => {
    // Attempt without dedicated server key
    const noKey = await fetch(`${baseUrl}/api/v1/matches/record`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({})
    });
    expect(noKey.status).toBe(403);

    // Wrong length / timing-safe mismatch key
    const badKey = await fetch(`${baseUrl}/api/v1/matches/record`, {
      method: 'POST',
      headers: {
        'X-Dedicated-Server-Key': 'wrong_key',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({})
    });
    expect(badKey.status).toBe(403);

    // Valid dedicated key with invalid/negative clue counts -> rejected by Zod 400
    const badPayload = await fetch(`${baseUrl}/api/v1/matches/record`, {
      method: 'POST',
      headers: {
        'X-Dedicated-Server-Key': dedicatedKey,
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({
        matchId: crypto.randomUUID(),
        mode: 'CLASSIC_MULTIPLAYER',
        durationSec: -10,
        serverRegion: 'us-east-1',
        outcome: 'DETECTIVES_WIN_ACCUSATION',
        thiefUserId: 'u1',
        extracted: false,
        players: [
          { userId: 'u1', assignedRole: 'THIEF', cluesFound: -5, tamperFound: 0, destroyedEv: 0, disconnected: false }
        ]
      })
    });
    expect(badPayload.status).toBe(400);
  });

  it('never leaks Thief identity in serialized public roster payloads while active', () => {
    const svc = new RoleAssignmentService();
    const players = Array.from({ length: 6 }, (_, i) => ({
      userId: `sec_u${i}`,
      displayName: `Agent ${i}`,
      slotIndex: i,
      characterId: 'det_male_01'
    }));
    svc.assignMatchRoles('sec_match', players.map((p) => p.userId));

    const publicJson = JSON.stringify(svc.buildPublicPlayerRoster('sec_match', players, false));
    expect(publicJson).not.toContain('THIEF');
    expect(publicJson).not.toContain('DETECTIVE');
    expect(publicJson).not.toContain('revealedRole');
  });

  it('enforces rate-limiting on sensitive endpoints after burst threshold', async () => {
    let lastStatus = 200;
    for (let i = 0; i < 25; i++) {
      const res = await fetch(`${baseUrl}/api/v1/purchases/verify-google-play`, {
        method: 'POST',
        headers: {
          Authorization: 'Bearer valid_detective',
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({
          packageName: 'com.aistudio.lastevidence.kxmpzq',
          productId: 'coin_pack_small',
          receiptToken: `burst_token_invalid_${i.toString().padStart(4, '0')}`
        })
      });
      lastStatus = res.status;
      if (lastStatus === 429) break;
    }
    expect(lastStatus).toBe(429);
  });
});
