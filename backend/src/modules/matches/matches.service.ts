import { ILeaderboardCache } from '../../infra/redis.js';
import {
  IBackendStore,
  RecordAuditEventInput,
  StoredMatchHistoryRow,
  StoredMatchMode,
  StoredMatchOutcome,
  StoredPlayerRole
} from '../../infra/store.js';

export interface AuthoritativeMatchPlayerSubmission {
  userId: string;
  assignedRole: StoredPlayerRole;
  cluesFound: number;
  tamperFound: number;
  destroyedEv: number;
  disconnected: boolean;
}

export interface AuthoritativeMatchSubmission {
  matchId: string;
  roomCode?: string | null;
  mode: StoredMatchMode;
  mapId: string;
  durationSec: number;
  serverRegion: string;
  outcome: StoredMatchOutcome;
  thiefUserId: string;
  accusedUserId?: string | null;
  accusationValid?: boolean | null;
  extracted: boolean;
  players: AuthoritativeMatchPlayerSubmission[];
  auditEvents: RecordAuditEventInput[];
}

export class MatchesService {
  constructor(
    private readonly store: IBackendStore,
    private readonly leaderboardCache: ILeaderboardCache
  ) {}

  public static computeScoreBreakdown(
    role: StoredPlayerRole,
    outcome: StoredMatchOutcome,
    durationSec: number,
    cluesFound: number,
    tamperFound: number,
    destroyedEv: number
  ): { finalScore: number; wonMatch: boolean; xpGained: number; coinsGained: number } {
    const intervals10Min = Math.floor(Math.max(0, durationSec) / 600);
    const timePenalty = intervals10Min * -1;

    const wonAsDetective = role === 'DETECTIVE' && outcome === 'DETECTIVES_WIN_ACCUSATION';
    const wonAsThief =
      role === 'THIEF' && (outcome === 'THIEF_WIN_ESCAPE' || outcome === 'THIEF_WIN_TIMEOUT');
    const wonMatch = wonAsDetective || wonAsThief;

    let outcomeBonus = 0;
    if (wonAsDetective) outcomeBonus = 20;
    if (wonAsThief) outcomeBonus = 30;

    const rawScore =
      Math.max(0, cluesFound) * 4 +
      Math.max(0, tamperFound) * 5 +
      Math.max(0, destroyedEv) * 3 +
      timePenalty +
      outcomeBonus;

    const finalScore = Math.max(0, rawScore);
    const xpGained = 60 + (wonMatch ? 90 : 0) + finalScore;
    const coinsGained = 40 + (wonMatch ? 60 : 0);

    return { finalScore, wonMatch, xpGained, coinsGained };
  }

  public async recordAuthoritativeMatch(submission: AuthoritativeMatchSubmission): Promise<{
    matchId: string;
    playerScores: Array<{ userId: string; finalScore: number; xpGained: number; coinsGained: number }>;
  }> {
    const computedPlayers = submission.players.map((p) => {
      const calc = MatchesService.computeScoreBreakdown(
        p.assignedRole,
        submission.outcome,
        submission.durationSec,
        p.cluesFound,
        p.tamperFound,
        p.destroyedEv
      );
      return {
        ...p,
        finalScore: calc.finalScore,
        xpGained: calc.xpGained,
        coinsGained: calc.coinsGained,
        newLevel: 1,
        wonMatch: calc.wonMatch
      };
    });

    await this.store.recordAuthoritativeMatch({
      ...submission,
      players: computedPlayers
    });

    for (const p of computedPlayers) {
      const prof = await this.store.getProfileWithInventory(p.userId);
      if (prof) {
        await this.leaderboardCache.upsertPlayerScore({
          userId: prof.profile.userId,
          displayName: prof.profile.displayName,
          totalScore: prof.profile.totalScore,
          wins: prof.profile.wins
        });
      }
    }

    return {
      matchId: submission.matchId,
      playerScores: computedPlayers.map((p) => ({
        userId: p.userId,
        finalScore: p.finalScore,
        xpGained: p.xpGained,
        coinsGained: p.coinsGained
      }))
    };
  }

  public async getUserMatchHistory(userId: string, limit = 20): Promise<StoredMatchHistoryRow[]> {
    return this.store.getMatchHistoryForUser(userId, Math.max(1, Math.min(50, limit)));
  }
}
