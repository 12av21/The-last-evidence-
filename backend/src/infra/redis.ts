import { Redis } from 'ioredis';
import { logger } from './logger.js';

export interface LeaderboardEntry {
  rank: number;
  userId: string;
  displayName: string;
  totalScore: number;
  wins: number;
}

export interface ILeaderboardCache {
  upsertPlayerScore(entry: Omit<LeaderboardEntry, 'rank'>): Promise<void>;
  getTopEntries(limit: number): Promise<LeaderboardEntry[]>;
  removePlayer(userId: string): Promise<void>;
}

const LEADERBOARD_ZSET_KEY = 'tle:leaderboard:global:scores';
const LEADERBOARD_META_HASH = 'tle:leaderboard:global:meta';

export class RedisLeaderboardCache implements ILeaderboardCache {
  private readonly redis: Redis;

  constructor(redisUrl: string) {
    this.redis = new Redis(redisUrl, {
      lazyConnect: true,
      maxRetriesPerRequest: 2
    });
    this.redis.on('error', (err: Error) => {
      logger.warn({ err: err.message }, 'Redis connection warning');
    });
  }

  public async upsertPlayerScore(entry: Omit<LeaderboardEntry, 'rank'>): Promise<void> {
    await this.redis.zadd(LEADERBOARD_ZSET_KEY, entry.totalScore, entry.userId);
    await this.redis.hset(
      LEADERBOARD_META_HASH,
      entry.userId,
      JSON.stringify({ displayName: entry.displayName, wins: entry.wins })
    );
  }

  public async getTopEntries(limit: number): Promise<LeaderboardEntry[]> {
    const clampedLimit = Math.max(1, Math.min(100, limit));
    const raw = await this.redis.zrevrange(LEADERBOARD_ZSET_KEY, 0, clampedLimit - 1, 'WITHSCORES');
    if (raw.length === 0) {
      return [];
    }

    const userIds: string[] = [];
    const scores = new Map<string, number>();
    for (let i = 0; i < raw.length; i += 2) {
      const uid = raw[i];
      const score = Number(raw[i + 1]);
      userIds.push(uid);
      scores.set(uid, Number.isFinite(score) ? score : 0);
    }

    const metas = await this.redis.hmget(LEADERBOARD_META_HASH, ...userIds);
    return userIds.map((uid, idx) => {
      let displayName = uid;
      let wins = 0;
      const metaJson = metas[idx];
      if (metaJson) {
        try {
          const parsed = JSON.parse(metaJson) as { displayName?: string; wins?: number };
          displayName = parsed.displayName ?? uid;
          wins = parsed.wins ?? 0;
        } catch {
          // ignore malformed cache metadata
        }
      }
      return {
        rank: idx + 1,
        userId: uid,
        displayName,
        totalScore: scores.get(uid) ?? 0,
        wins
      };
    });
  }

  public async removePlayer(userId: string): Promise<void> {
    await this.redis.zrem(LEADERBOARD_ZSET_KEY, userId);
    await this.redis.hdel(LEADERBOARD_META_HASH, userId);
  }
}

export class InMemoryLeaderboardCache implements ILeaderboardCache {
  private readonly entries = new Map<string, Omit<LeaderboardEntry, 'rank'>>();

  public async upsertPlayerScore(entry: Omit<LeaderboardEntry, 'rank'>): Promise<void> {
    this.entries.set(entry.userId, { ...entry });
  }

  public async getTopEntries(limit: number): Promise<LeaderboardEntry[]> {
    const clampedLimit = Math.max(1, Math.min(100, limit));
    return Array.from(this.entries.values())
      .sort((a, b) => b.totalScore - a.totalScore || b.wins - a.wins)
      .slice(0, clampedLimit)
      .map((entry, idx) => ({
        ...entry,
        rank: idx + 1
      }));
  }

  public async removePlayer(userId: string): Promise<void> {
    this.entries.delete(userId);
  }
}
