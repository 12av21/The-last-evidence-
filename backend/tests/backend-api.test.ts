import crypto from 'node:crypto';
import http from 'node:http';
import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { InMemoryLeaderboardCache } from '../src/infra/redis.js';
import { InMemoryBackendStore } from '../src/infra/store.js';
import { ITokenVerifier, VerifiedTokenClaims } from '../src/modules/auth/auth.middleware.js';
import { RsaGooglePlayReceiptVerifier } from '../src/modules/purchases/purchases.service.js';
import { createApp } from '../src/server.js';

class StubTokenVerifier implements ITokenVerifier {
  public readonly tokens = new Map<string, VerifiedTokenClaims>([
    ['token_alice', { uid: 'fb_alice_101', email: 'alice@example.com' }],
    ['token_bob', { uid: 'fb_bob_202', email: 'bob@example.com' }],
    ['token_outsider', { uid: 'fb_out_303', email: 'outsider@example.com' }]
  ]);

  public async verifyIdToken(idToken: string): Promise<VerifiedTokenClaims> {
    const found = this.tokens.get(idToken);
    if (!found) {
      throw new Error('Invalid token');
    }
    return found;
  }
}

describe('Phase 10 Backend API (Auth, Inventory, Matches, Receipts, Leaderboards, Reports)', () => {
  const dedicatedKey = 'test_dedicated_server_secret_key_999';
  const packageName = 'com.aistudio.lastevidence.kxmpzq';
  const { publicKey, privateKey } = crypto.generateKeyPairSync('rsa', { modulusLength: 2048 });
  const publicKeyPem = publicKey.export({ type: 'spki', format: 'pem' }).toString();

  const store = new InMemoryBackendStore();
  const cache = new InMemoryLeaderboardCache();
  const verifier = new StubTokenVerifier();
  const receiptVerifier = new RsaGooglePlayReceiptVerifier(packageName, publicKeyPem);

  const app = createApp({
    env: {
      PORT: 0,
      NODE_ENV: 'test',
      DEDICATED_SERVER_API_KEY: dedicatedKey,
      GOOGLE_PLAY_PACKAGE_NAME: packageName,
      GOOGLE_PLAY_PUBLIC_KEY: publicKeyPem,
      CORS_ORIGINS: 'http://localhost:3000'
    },
    store,
    leaderboardCache: cache,
    tokenVerifier: verifier,
    receiptVerifier
  });

  let server: http.Server;
  let baseUrl = '';

  beforeAll(async () => {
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
    await new Promise<void>((resolve) => {
      server.close(() => resolve());
    });
  });

  it('rejects unauthenticated requests and auto-provisions verified Firebase users', async () => {
    const unauth = await fetch(`${baseUrl}/api/v1/profiles/me`);
    expect(unauth.status).toBe(401);

    const invalid = await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: { Authorization: 'Bearer forged_token' }
    });
    expect(invalid.status).toBe(401);

    const aliceRes = await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: { Authorization: 'Bearer token_alice' }
    });
    expect(aliceRes.status).toBe(200);
    const aliceBody = (await aliceRes.json()) as {
      profile: { userId: string; coins: number; level: number };
      ownedCosmeticIds: string[];
    };
    expect(aliceBody.profile.coins).toBe(150);
    expect(aliceBody.ownedCosmeticIds).toContain('suit_classic');
  });

  it('enforces ownership checks and server-side coin deductions for cosmetics', async () => {
    // Cannot equip unowned watch_chronograph (costs 200 coins; Alice currently has 150)
    const unownedEquip = await fetch(`${baseUrl}/api/v1/inventory/equip`, {
      method: 'PUT',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({ slot: 'WATCH', cosmeticId: 'watch_chronograph' })
    });
    expect(unownedEquip.status).toBe(403);

    // Insufficient coins for watch_chronograph (150 < 200)
    const buyFail = await fetch(`${baseUrl}/api/v1/inventory/purchase`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({ cosmeticId: 'watch_chronograph' })
    });
    expect(buyFail.status).toBe(400);
  });

  it('verifies RSA-signed Google Play receipts, prevents replay attacks, and unlocks coin purchases', async () => {
    const receiptToken = 'gp_purchase_token_valid_0001';
    const productId = 'coin_pack_small';
    const signer = crypto.createSign('RSA-SHA1');
    signer.update(`${packageName}:${productId}:${receiptToken}`);
    signer.end();
    const signatureBase64 = signer.sign(privateKey, 'base64');

    // Forged signature rejected
    const forged = await fetch(`${baseUrl}/api/v1/purchases/verify-google-play`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({
        packageName,
        productId,
        receiptToken,
        signatureBase64: 'AAAAinvalidSignatureBBBB=='
      })
    });
    expect(forged.status).toBe(403);

    // Valid signature credits 500 coins (150 + 500 = 650)
    const ok = await fetch(`${baseUrl}/api/v1/purchases/verify-google-play`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({ packageName, productId, receiptToken, signatureBase64 })
    });
    expect(ok.status).toBe(200);
    const okJson = (await ok.json()) as { coinsAdded: number; newCoinBalance: number };
    expect(okJson.coinsAdded).toBe(500);
    expect(okJson.newCoinBalance).toBe(650);

    // Replay with exact same receiptToken rejected with 409 Conflict
    const replay = await fetch(`${baseUrl}/api/v1/purchases/verify-google-play`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({ packageName, productId, receiptToken, signatureBase64 })
    });
    expect(replay.status).toBe(409);

    // Now Alice can buy and equip watch_chronograph (650 - 200 = 450)
    const buyOk = await fetch(`${baseUrl}/api/v1/inventory/purchase`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({ cosmeticId: 'watch_chronograph' })
    });
    expect(buyOk.status).toBe(200);

    const equipOk = await fetch(`${baseUrl}/api/v1/inventory/equip`, {
      method: 'PUT',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({ slot: 'WATCH', cosmeticId: 'watch_chronograph' })
    });
    expect(equipOk.status).toBe(200);
    const eqJson = (await equipOk.json()) as { profile: { equippedSlots: Record<string, string> } };
    expect(eqJson.profile.equippedSlots.WATCH).toBe('watch_chronograph');
  });

  it('gates match recording behind dedicated server key, computes scores, updates leaderboard/achievements, and protects audit logs', async () => {
    const aliceProfRes = await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: { Authorization: 'Bearer token_alice' }
    });
    const bobProfRes = await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: { Authorization: 'Bearer token_bob' }
    });
    const aliceUserId = ((await aliceProfRes.json()) as { profile: { userId: string } }).profile.userId;
    const bobUserId = ((await bobProfRes.json()) as { profile: { userId: string } }).profile.userId;

    const matchId = crypto.randomUUID();
    const payload = {
      matchId,
      mode: 'CLASSIC_MULTIPLAYER',
      mapId: 'billionaire_mansion',
      durationSec: 1200, // 20 min -> -2 time penalty
      serverRegion: 'ap-south-1',
      outcome: 'DETECTIVES_WIN_ACCUSATION',
      thiefUserId: bobUserId,
      accusedUserId: bobUserId,
      accusationValid: true,
      extracted: false,
      players: [
        { userId: aliceUserId, assignedRole: 'DETECTIVE', cluesFound: 3, tamperFound: 1, destroyedEv: 0, disconnected: false },
        { userId: bobUserId, assignedRole: 'THIEF', cluesFound: 0, tamperFound: 0, destroyedEv: 2, disconnected: false }
      ],
      auditEvents: [
        {
          evidenceId: 'ev_101',
          actorUserId: bobUserId,
          actionType: 'EvidenceDestruction',
          zoneId: 'SafeVault',
          integrityBefore: 1.0,
          integrityAfter: 0.0
        }
      ]
    };

    // Client token must NOT be accepted for match recording
    const clientAttempt = await fetch(`${baseUrl}/api/v1/matches/record`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify(payload)
    });
    expect(clientAttempt.status).toBe(403);

    // Valid dedicated server key succeeds
    // Alice (Detective win): 3*4 + 1*5 - 2 + 20 = 35
    // Bob (Thief loss): 2*3 - 2 = 4
    const serverAttempt = await fetch(`${baseUrl}/api/v1/matches/record`, {
      method: 'POST',
      headers: {
        'X-Dedicated-Server-Key': dedicatedKey,
        'Content-Type': 'application/json'
      },
      body: JSON.stringify(payload)
    });
    expect(serverAttempt.status).toBe(201);
    const recorded = (await serverAttempt.json()) as {
      playerScores: Array<{ userId: string; finalScore: number }>;
    };
    expect(recorded.playerScores.find((p) => p.userId === aliceUserId)?.finalScore).toBe(35);
    expect(recorded.playerScores.find((p) => p.userId === bobUserId)?.finalScore).toBe(4);

    // Leaderboard reflects updated scores
    const lbRes = await fetch(`${baseUrl}/api/v1/leaderboards/global?limit=10`);
    expect(lbRes.status).toBe(200);
    const lbJson = (await lbRes.json()) as { entries: Array<{ userId: string; totalScore: number; rank: number }> };
    expect(lbJson.entries[0].userId).toBe(aliceUserId);
    expect(lbJson.entries[0].totalScore).toBe(35);

    // Achievements unlocked first_match
    const achRes = await fetch(`${baseUrl}/api/v1/achievements/me`, {
      headers: { Authorization: 'Bearer token_alice' }
    });
    expect(achRes.status).toBe(200);
    const achJson = (await achRes.json()) as {
      achievements: Array<{ id: string; progress: number; unlockedAt: string | null }>;
    };
    const firstMatch = achJson.achievements.find((a) => a.id === 'first_match');
    expect(firstMatch?.unlockedAt).not.toBeNull();

    // Non-participant cannot inspect match audit log; participant can
    const outsiderAudit = await fetch(`${baseUrl}/api/v1/matches/${matchId}/audit`, {
      headers: { Authorization: 'Bearer token_outsider' }
    });
    expect(outsiderAudit.status).toBe(403);

    const aliceAudit = await fetch(`${baseUrl}/api/v1/matches/${matchId}/audit`, {
      headers: { Authorization: 'Bearer token_alice' }
    });
    expect(aliceAudit.status).toBe(200);
    const auditJson = (await aliceAudit.json()) as { events: Array<{ evidenceId: string }> };
    expect(auditJson.events).toHaveLength(1);
    expect(auditJson.events[0].evidenceId).toBe('ev_101');
  });

  it('blocks self-reports, records valid player reports, and supports privacy account deletion', async () => {
    const aliceProf = (await (await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: { Authorization: 'Bearer token_alice' }
    })).json()) as { profile: { userId: string } };
    const bobProf = (await (await fetch(`${baseUrl}/api/v1/profiles/me`, {
      headers: { Authorization: 'Bearer token_bob' }
    })).json()) as { profile: { userId: string } };

    const selfReport = await fetch(`${baseUrl}/api/v1/reports`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({
        reportedId: aliceProf.profile.userId,
        reason: 'CHEATING'
      })
    });
    expect(selfReport.status).toBe(400);

    const validReport = await fetch(`${baseUrl}/api/v1/reports`, {
      method: 'POST',
      headers: {
        Authorization: 'Bearer token_alice',
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({
        reportedId: bobProf.profile.userId,
        reason: 'CHEATING',
        details: 'Suspected teleport in Safe Vault'
      })
    });
    expect(validReport.status).toBe(201);

    const deleteOutsider = await fetch(`${baseUrl}/api/v1/account/me`, {
      method: 'DELETE',
      headers: { Authorization: 'Bearer token_outsider' }
    });
    expect(deleteOutsider.status).toBe(200);
  });
});
