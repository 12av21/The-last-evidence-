import crypto from 'node:crypto';
import { Prisma, PrismaClient } from '@prisma/client';
import { AppError } from './errors.js';

export type StoredMatchMode = 'CLASSIC_MULTIPLAYER' | 'SOLO_PRACTICE' | 'PRIVATE_ROOM';
export type StoredMatchOutcome = 'DETECTIVES_WIN_ACCUSATION' | 'THIEF_WIN_ESCAPE' | 'THIEF_WIN_TIMEOUT' | 'ABORTED';
export type StoredPlayerRole = 'DETECTIVE' | 'THIEF';

export type StoredCosmeticSlot =
  | 'HAIRSTYLE'
  | 'SUIT'
  | 'CASUAL'
  | 'LUXURY_CLOTHING'
  | 'SHOES'
  | 'WATCH'
  | 'GLASSES'
  | 'CHAIN'
  | 'BACKPACK'
  | 'HAT'
  | 'EMOTE'
  | 'CHARACTER_SKIN'
  | 'HELICOPTER_SKIN'
  | 'VEHICLE_SKIN';

export interface StoredUser {
  id: string;
  firebaseUid: string;
  email: string | null;
  isBanned: boolean;
  createdAt: Date;
}

export interface StoredPlayerProfile {
  userId: string;
  username: string;
  displayName: string;
  avatarId: string | null;
  characterId: string;
  level: number;
  xp: number;
  coins: number;
  totalScore: number;
  matchesPlayed: number;
  wins: number;
  equippedSlots: Record<string, string>;
}

export interface StoredCharacterDef {
  id: string;
  name: string;
  genderModel: string;
  addressKey: string;
  isDefault: boolean;
}

export interface StoredCosmeticDef {
  id: string;
  name: string;
  slot: StoredCosmeticSlot;
  rarity: string;
  priceCoins: number;
  addressKey: string;
  isDefault: boolean;
}

export interface StoredAchievementDef {
  id: string;
  title: string;
  description: string;
  targetValue: number;
}

export interface StoredPlayerAchievement {
  userId: string;
  achievementId: string;
  progress: number;
  unlockedAt: Date | null;
}

export interface RecordMatchPlayerInput {
  userId: string;
  assignedRole: StoredPlayerRole;
  finalScore: number;
  cluesFound: number;
  tamperFound: number;
  destroyedEv: number;
  disconnected: boolean;
  xpGained: number;
  coinsGained: number;
  newLevel: number;
  wonMatch: boolean;
}

export interface RecordAuditEventInput {
  evidenceId: string;
  actorUserId: string;
  actionType: string;
  zoneId: string;
  integrityBefore: number;
  integrityAfter: number;
  occurredAt?: Date;
}

export interface RecordMatchInput {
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
  players: RecordMatchPlayerInput[];
  auditEvents: RecordAuditEventInput[];
}

export interface StoredMatchHistoryRow {
  matchId: string;
  mode: StoredMatchMode;
  mapId: string;
  outcome: StoredMatchOutcome;
  durationSec: number | null;
  endedAt: Date | null;
  assignedRole: StoredPlayerRole;
  finalScore: number;
  cluesFound: number;
  tamperFound: number;
  destroyedEv: number;
}

export interface StoredAuditEventRow {
  id: string;
  matchId: string;
  evidenceId: string;
  actorUserId: string;
  actionType: string;
  zoneId: string;
  integrityBefore: number;
  integrityAfter: number;
  occurredAt: Date;
}

export interface StoredReport {
  id: string;
  reporterId: string;
  reportedId: string;
  matchId: string | null;
  reason: string;
  details: string | null;
  status: string;
  createdAt: Date;
}

export interface IBackendStore {
  findOrCreateUserByFirebaseUid(firebaseUid: string, email: string | null): Promise<StoredUser>;
  findUserById(userId: string): Promise<StoredUser | null>;
  deleteUserAccount(userId: string): Promise<void>;

  getProfileWithInventory(userId: string): Promise<{
    profile: StoredPlayerProfile;
    ownedCosmeticIds: string[];
  } | null>;
  updateProfile(userId: string, patch: { displayName?: string; avatarId?: string | null; characterId?: string }): Promise<StoredPlayerProfile>;
  listCharacters(): Promise<StoredCharacterDef[]>;
  listCosmetics(): Promise<StoredCosmeticDef[]>;
  purchaseCosmeticWithCoins(userId: string, cosmeticId: string): Promise<{ profile: StoredPlayerProfile; ownedCosmeticIds: string[] }>;
  equipCosmetic(userId: string, slot: StoredCosmeticSlot, cosmeticId: string): Promise<StoredPlayerProfile>;

  recordAuthoritativeMatch(input: RecordMatchInput): Promise<void>;
  getMatchHistoryForUser(userId: string, limit: number): Promise<StoredMatchHistoryRow[]>;
  getMatchParticipantIds(matchId: string): Promise<{ endedAt: Date | null; participantIds: string[] } | null>;
  getMatchAuditEvents(matchId: string): Promise<StoredAuditEventRow[]>;
  getTopProfileScores(limit: number): Promise<Array<{ userId: string; displayName: string; totalScore: number; wins: number }>>;

  listAchievementsForUser(userId: string): Promise<Array<StoredAchievementDef & { progress: number; unlockedAt: Date | null }>>;
  hasPurchaseReceipt(receiptToken: string): Promise<boolean>;
  recordVerifiedPurchaseAndGrantCoins(input: {
    userId: string;
    productId: string;
    receiptToken: string;
    coinsToAdd: number;
  }): Promise<StoredPlayerProfile>;
  createPlayerReport(input: {
    reporterId: string;
    reportedId: string;
    matchId: string | null;
    reason: string;
    details: string | null;
  }): Promise<StoredReport>;
}

const DEFAULT_CHARACTERS: StoredCharacterDef[] = [
  { id: 'det_male_01', name: 'Inspector Arthur', genderModel: 'Male', addressKey: 'chars/det_male_01', isDefault: true },
  { id: 'det_female_01', name: 'Detective Elena', genderModel: 'Female', addressKey: 'chars/det_female_01', isDefault: true }
];

const DEFAULT_COSMETICS: StoredCosmeticDef[] = [
  { id: 'suit_classic', name: 'Classic Trench Suit', slot: 'SUIT', rarity: 'Common', priceCoins: 0, addressKey: 'cosmetics/suit_classic', isDefault: true },
  { id: 'hair_slick', name: 'Slick Back Hair', slot: 'HAIRSTYLE', rarity: 'Common', priceCoins: 0, addressKey: 'cosmetics/hair_slick', isDefault: true },
  { id: 'suit_tux_gold', name: 'Gold-Trimmed Tuxedo', slot: 'LUXURY_CLOTHING', rarity: 'Luxury', priceCoins: 350, addressKey: 'cosmetics/suit_tux_gold', isDefault: false },
  { id: 'watch_chronograph', name: 'Platinum Chronograph', slot: 'WATCH', rarity: 'Rare', priceCoins: 200, addressKey: 'cosmetics/watch_chronograph', isDefault: false },
  { id: 'heli_stealth_obsidian', name: 'Obsidian Executive Heli', slot: 'HELICOPTER_SKIN', rarity: 'Luxury', priceCoins: 600, addressKey: 'cosmetics/heli_stealth_obsidian', isDefault: false },
  { id: 'car_mansion_gt', name: 'Mansion GT Coupe', slot: 'VEHICLE_SKIN', rarity: 'Luxury', priceCoins: 500, addressKey: 'cosmetics/car_mansion_gt', isDefault: false }
];

const DEFAULT_ACHIEVEMENTS: StoredAchievementDef[] = [
  { id: 'first_match', title: 'First Case Closed', description: 'Complete your first match in Billionaire Mansion.', targetValue: 1 },
  { id: 'clue_hunter', title: 'Clue Hunter', description: 'Collect 25 verified forensic clues.', targetValue: 25 },
  { id: 'master_detective', title: 'Master Detective', description: 'Win 10 matches as a Detective.', targetValue: 10 },
  { id: 'phantom_thief', title: 'Phantom Thief', description: 'Win 5 matches via Helicopter Escape or Timeout as the Thief.', targetValue: 5 }
];

function computeLevelForXp(totalXp: number): number {
  let remaining = Math.max(0, totalXp);
  let level = 1;
  while (true) {
    const threshold = 250 + (level - 1) * 100;
    if (remaining < threshold) break;
    remaining -= threshold;
    level++;
  }
  return level;
}

export class InMemoryBackendStore implements IBackendStore {
  private readonly users = new Map<string, StoredUser>();
  private readonly usersByFirebaseUid = new Map<string, string>();
  private readonly profiles = new Map<string, StoredPlayerProfile>();
  private readonly inventory = new Map<string, Set<string>>();
  private readonly characters = new Map<string, StoredCharacterDef>(DEFAULT_CHARACTERS.map((c) => [c.id, c]));
  private readonly cosmetics = new Map<string, StoredCosmeticDef>(DEFAULT_COSMETICS.map((c) => [c.id, c]));
  private readonly achievements = new Map<string, StoredAchievementDef>(DEFAULT_ACHIEVEMENTS.map((a) => [a.id, a]));
  private readonly playerAchievements = new Map<string, Map<string, StoredPlayerAchievement>>();
  private readonly matchParticipants = new Map<string, { endedAt: Date | null; participantIds: string[] }>();
  private readonly matchHistoryByUser = new Map<string, StoredMatchHistoryRow[]>();
  private readonly auditEventsByMatch = new Map<string, StoredAuditEventRow[]>();
  private readonly receipts = new Set<string>();
  private readonly reports: StoredReport[] = [];

  public async findOrCreateUserByFirebaseUid(firebaseUid: string, email: string | null): Promise<StoredUser> {
    const existingId = this.usersByFirebaseUid.get(firebaseUid);
    if (existingId) {
      const existing = this.users.get(existingId);
      if (existing) return existing;
    }

    const userId = crypto.randomUUID();
    const user: StoredUser = {
      id: userId,
      firebaseUid,
      email,
      isBanned: false,
      createdAt: new Date()
    };
    this.users.set(userId, user);
    this.usersByFirebaseUid.set(firebaseUid, userId);

    const shortTag = firebaseUid.replace(/[^a-zA-Z0-9]/g, '').slice(0, 6) || userId.slice(0, 6);
    this.profiles.set(userId, {
      userId,
      username: `det_${shortTag}_${userId.slice(0, 4)}`.toLowerCase(),
      displayName: `Detective ${shortTag}`,
      avatarId: null,
      characterId: 'det_male_01',
      level: 1,
      xp: 0,
      coins: 150,
      totalScore: 0,
      matchesPlayed: 0,
      wins: 0,
      equippedSlots: { SUIT: 'suit_classic', HAIRSTYLE: 'hair_slick' }
    });

    const owned = new Set<string>();
    for (const cos of this.cosmetics.values()) {
      if (cos.isDefault) owned.add(cos.id);
    }
    this.inventory.set(userId, owned);
    return user;
  }

  public async findUserById(userId: string): Promise<StoredUser | null> {
    return this.users.get(userId) ?? null;
  }

  public async deleteUserAccount(userId: string): Promise<void> {
    const user = this.users.get(userId);
    if (!user) return;
    this.usersByFirebaseUid.delete(user.firebaseUid);
    this.users.delete(userId);
    this.profiles.delete(userId);
    this.inventory.delete(userId);
    this.playerAchievements.delete(userId);
    this.matchHistoryByUser.delete(userId);
  }

  public async getProfileWithInventory(userId: string): Promise<{ profile: StoredPlayerProfile; ownedCosmeticIds: string[] } | null> {
    const profile = this.profiles.get(userId);
    if (!profile) return null;
    const owned = Array.from(this.inventory.get(userId) ?? []);
    return {
      profile: { ...profile, equippedSlots: { ...profile.equippedSlots } },
      ownedCosmeticIds: owned
    };
  }

  public async updateProfile(
    userId: string,
    patch: { displayName?: string; avatarId?: string | null; characterId?: string }
  ): Promise<StoredPlayerProfile> {
    const profile = this.profiles.get(userId);
    if (!profile) throw new AppError(404, 'Profile not found', 'PROFILE_NOT_FOUND');

    if (patch.characterId !== undefined) {
      if (!this.characters.has(patch.characterId)) {
        throw new AppError(400, 'Unknown characterId', 'INVALID_CHARACTER');
      }
      profile.characterId = patch.characterId;
    }
    if (patch.displayName !== undefined) profile.displayName = patch.displayName;
    if (patch.avatarId !== undefined) profile.avatarId = patch.avatarId;

    return { ...profile, equippedSlots: { ...profile.equippedSlots } };
  }

  public async listCharacters(): Promise<StoredCharacterDef[]> {
    return Array.from(this.characters.values());
  }

  public async listCosmetics(): Promise<StoredCosmeticDef[]> {
    return Array.from(this.cosmetics.values());
  }

  public async purchaseCosmeticWithCoins(
    userId: string,
    cosmeticId: string
  ): Promise<{ profile: StoredPlayerProfile; ownedCosmeticIds: string[] }> {
    const profile = this.profiles.get(userId);
    if (!profile) throw new AppError(404, 'Profile not found', 'PROFILE_NOT_FOUND');

    const cosmetic = this.cosmetics.get(cosmeticId);
    if (!cosmetic) throw new AppError(404, 'Cosmetic item not found', 'COSMETIC_NOT_FOUND');

    const owned = this.inventory.get(userId) ?? new Set<string>();
    if (cosmetic.isDefault || owned.has(cosmeticId)) {
      throw new AppError(409, 'Cosmetic already owned', 'ALREADY_OWNED');
    }

    if (profile.coins < cosmetic.priceCoins) {
      throw new AppError(400, 'Insufficient coins', 'INSUFFICIENT_COINS');
    }

    profile.coins -= cosmetic.priceCoins;
    owned.add(cosmeticId);
    this.inventory.set(userId, owned);

    return {
      profile: { ...profile, equippedSlots: { ...profile.equippedSlots } },
      ownedCosmeticIds: Array.from(owned)
    };
  }

  public async equipCosmetic(userId: string, slot: StoredCosmeticSlot, cosmeticId: string): Promise<StoredPlayerProfile> {
    const profile = this.profiles.get(userId);
    if (!profile) throw new AppError(404, 'Profile not found', 'PROFILE_NOT_FOUND');

    const cosmetic = this.cosmetics.get(cosmeticId);
    if (!cosmetic) throw new AppError(404, 'Cosmetic item not found', 'COSMETIC_NOT_FOUND');
    if (cosmetic.slot !== slot) {
      throw new AppError(400, 'Cosmetic does not match requested slot', 'SLOT_MISMATCH');
    }

    const owned = this.inventory.get(userId) ?? new Set<string>();
    if (!cosmetic.isDefault && !owned.has(cosmeticId)) {
      throw new AppError(403, 'You do not own this cosmetic item', 'NOT_OWNED');
    }

    profile.equippedSlots[slot] = cosmeticId;
    return { ...profile, equippedSlots: { ...profile.equippedSlots } };
  }

  public async recordAuthoritativeMatch(input: RecordMatchInput): Promise<void> {
    const endedAt = new Date();
    this.matchParticipants.set(input.matchId, {
      endedAt,
      participantIds: input.players.map((p) => p.userId)
    });

    const storedAudits: StoredAuditEventRow[] = input.auditEvents.map((ev) => ({
      id: crypto.randomUUID(),
      matchId: input.matchId,
      evidenceId: ev.evidenceId,
      actorUserId: ev.actorUserId,
      actionType: ev.actionType,
      zoneId: ev.zoneId,
      integrityBefore: ev.integrityBefore,
      integrityAfter: ev.integrityAfter,
      occurredAt: ev.occurredAt ?? new Date()
    }));
    this.auditEventsByMatch.set(input.matchId, storedAudits);

    for (const p of input.players) {
      const history = this.matchHistoryByUser.get(p.userId) ?? [];
      history.unshift({
        matchId: input.matchId,
        mode: input.mode,
        mapId: input.mapId,
        outcome: input.outcome,
        durationSec: input.durationSec,
        endedAt,
        assignedRole: p.assignedRole,
        finalScore: p.finalScore,
        cluesFound: p.cluesFound,
        tamperFound: p.tamperFound,
        destroyedEv: p.destroyedEv
      });
      this.matchHistoryByUser.set(p.userId, history);

      const profile = this.profiles.get(p.userId);
      if (profile) {
        profile.matchesPlayed += 1;
        if (p.wonMatch) profile.wins += 1;
        profile.totalScore += Math.max(0, p.finalScore);
        profile.xp += Math.max(0, p.xpGained);
        profile.coins += Math.max(0, p.coinsGained);
        profile.level = computeLevelForXp(profile.xp);
      }

      this.incrementAchievementInMemory(p.userId, 'first_match', 1);
      if (p.cluesFound > 0) {
        this.incrementAchievementInMemory(p.userId, 'clue_hunter', p.cluesFound);
      }
      if (p.wonMatch && p.assignedRole === 'DETECTIVE') {
        this.incrementAchievementInMemory(p.userId, 'master_detective', 1);
      }
      if (p.wonMatch && p.assignedRole === 'THIEF') {
        this.incrementAchievementInMemory(p.userId, 'phantom_thief', 1);
      }
    }
  }

  public async getMatchHistoryForUser(userId: string, limit: number): Promise<StoredMatchHistoryRow[]> {
    return (this.matchHistoryByUser.get(userId) ?? []).slice(0, limit);
  }

  public async getMatchParticipantIds(matchId: string): Promise<{ endedAt: Date | null; participantIds: string[] } | null> {
    return this.matchParticipants.get(matchId) ?? null;
  }

  public async getMatchAuditEvents(matchId: string): Promise<StoredAuditEventRow[]> {
    return this.auditEventsByMatch.get(matchId) ?? [];
  }

  public async getTopProfileScores(limit: number): Promise<Array<{ userId: string; displayName: string; totalScore: number; wins: number }>> {
    return Array.from(this.profiles.values())
      .sort((a, b) => b.totalScore - a.totalScore || b.wins - a.wins)
      .slice(0, limit)
      .map((p) => ({
        userId: p.userId,
        displayName: p.displayName,
        totalScore: p.totalScore,
        wins: p.wins
      }));
  }

  public async listAchievementsForUser(userId: string): Promise<Array<StoredAchievementDef & { progress: number; unlockedAt: Date | null }>> {
    const userMap = this.playerAchievements.get(userId) ?? new Map<string, StoredPlayerAchievement>();
    return Array.from(this.achievements.values()).map((def) => {
      const state = userMap.get(def.id);
      return {
        ...def,
        progress: state?.progress ?? 0,
        unlockedAt: state?.unlockedAt ?? null
      };
    });
  }

  public async hasPurchaseReceipt(receiptToken: string): Promise<boolean> {
    return this.receipts.has(receiptToken);
  }

  public async recordVerifiedPurchaseAndGrantCoins(input: {
    userId: string;
    productId: string;
    receiptToken: string;
    coinsToAdd: number;
  }): Promise<StoredPlayerProfile> {
    if (this.receipts.has(input.receiptToken)) {
      throw new AppError(409, 'Receipt token already redeemed', 'REPLAY_RECEIPT_DETECTED');
    }
    const profile = this.profiles.get(input.userId);
    if (!profile) {
      throw new AppError(404, 'Profile not found', 'PROFILE_NOT_FOUND');
    }

    this.receipts.add(input.receiptToken);
    profile.coins += Math.max(0, input.coinsToAdd);
    return { ...profile, equippedSlots: { ...profile.equippedSlots } };
  }

  public async createPlayerReport(input: {
    reporterId: string;
    reportedId: string;
    matchId: string | null;
    reason: string;
    details: string | null;
  }): Promise<StoredReport> {
    if (input.reporterId === input.reportedId) {
      throw new AppError(400, 'Cannot report yourself', 'SELF_REPORT_FORBIDDEN');
    }
    if (!this.users.has(input.reportedId)) {
      throw new AppError(404, 'Reported player does not exist', 'REPORTED_USER_NOT_FOUND');
    }

    const report: StoredReport = {
      id: crypto.randomUUID(),
      reporterId: input.reporterId,
      reportedId: input.reportedId,
      matchId: input.matchId,
      reason: input.reason,
      details: input.details,
      status: 'OPEN',
      createdAt: new Date()
    };
    this.reports.push(report);
    return report;
  }

  private incrementAchievementInMemory(userId: string, achievementId: string, delta: number): void {
    const def = this.achievements.get(achievementId);
    if (!def) return;
    let userMap = this.playerAchievements.get(userId);
    if (!userMap) {
      userMap = new Map<string, StoredPlayerAchievement>();
      this.playerAchievements.set(userId, userMap);
    }
    const existing = userMap.get(achievementId) ?? {
      userId,
      achievementId,
      progress: 0,
      unlockedAt: null
    };
    existing.progress = Math.min(def.targetValue, existing.progress + delta);
    if (existing.progress >= def.targetValue && !existing.unlockedAt) {
      existing.unlockedAt = new Date();
    }
    userMap.set(achievementId, existing);
  }
}

export class PrismaBackendStore implements IBackendStore {
  constructor(private readonly prisma: PrismaClient) {}

  public async ensureSeedData(): Promise<void> {
    for (const c of DEFAULT_CHARACTERS) {
      await this.prisma.characterDef.upsert({
        where: { id: c.id },
        update: {},
        create: c
      });
    }
    for (const cos of DEFAULT_COSMETICS) {
      await this.prisma.cosmetic.upsert({
        where: { id: cos.id },
        update: {},
        create: cos
      });
    }
    for (const ach of DEFAULT_ACHIEVEMENTS) {
      await this.prisma.achievement.upsert({
        where: { id: ach.id },
        update: {},
        create: ach
      });
    }
  }

  public async findOrCreateUserByFirebaseUid(firebaseUid: string, email: string | null): Promise<StoredUser> {
    const existing = await this.prisma.user.findUnique({ where: { firebaseUid } });
    if (existing) {
      return existing;
    }

    await this.ensureSeedData();
    const shortTag = firebaseUid.replace(/[^a-zA-Z0-9]/g, '').slice(0, 6) || 'agent';
    const uniqueSuffix = crypto.randomBytes(3).toString('hex');

    const created = await this.prisma.user.create({
      data: {
        firebaseUid,
        email,
        profile: {
          create: {
            username: `det_${shortTag}_${uniqueSuffix}`.toLowerCase(),
            displayName: `Detective ${shortTag}`,
            characterId: 'det_male_01',
            coins: 150,
            equippedSlots: { SUIT: 'suit_classic', HAIRSTYLE: 'hair_slick' }
          }
        },
        inventory: {
          create: DEFAULT_COSMETICS.filter((c) => c.isDefault).map((c) => ({ cosmeticId: c.id }))
        }
      }
    });
    return created;
  }

  public async findUserById(userId: string): Promise<StoredUser | null> {
    return this.prisma.user.findUnique({ where: { id: userId } });
  }

  public async deleteUserAccount(userId: string): Promise<void> {
    await this.prisma.user.deleteMany({ where: { id: userId } });
  }

  public async getProfileWithInventory(userId: string): Promise<{ profile: StoredPlayerProfile; ownedCosmeticIds: string[] } | null> {
    const profile = await this.prisma.playerProfile.findUnique({ where: { userId } });
    if (!profile) return null;
    const inv = await this.prisma.playerInventory.findMany({ where: { userId }, select: { cosmeticId: true } });
    return {
      profile: {
        ...profile,
        equippedSlots: (profile.equippedSlots as Record<string, string>) ?? {}
      },
      ownedCosmeticIds: inv.map((i) => i.cosmeticId)
    };
  }

  public async updateProfile(
    userId: string,
    patch: { displayName?: string; avatarId?: string | null; characterId?: string }
  ): Promise<StoredPlayerProfile> {
    if (patch.characterId !== undefined) {
      const charExists = await this.prisma.characterDef.findUnique({ where: { id: patch.characterId } });
      if (!charExists) throw new AppError(400, 'Unknown characterId', 'INVALID_CHARACTER');
    }
    const updated = await this.prisma.playerProfile.update({
      where: { userId },
      data: {
        ...(patch.displayName !== undefined ? { displayName: patch.displayName } : {}),
        ...(patch.avatarId !== undefined ? { avatarId: patch.avatarId } : {}),
        ...(patch.characterId !== undefined ? { characterId: patch.characterId } : {})
      }
    });
    return {
      ...updated,
      equippedSlots: (updated.equippedSlots as Record<string, string>) ?? {}
    };
  }

  public async listCharacters(): Promise<StoredCharacterDef[]> {
    return this.prisma.characterDef.findMany();
  }

  public async listCosmetics(): Promise<StoredCosmeticDef[]> {
    const rows = await this.prisma.cosmetic.findMany();
    return rows as StoredCosmeticDef[];
  }

  public async purchaseCosmeticWithCoins(
    userId: string,
    cosmeticId: string
  ): Promise<{ profile: StoredPlayerProfile; ownedCosmeticIds: string[] }> {
    return this.prisma.$transaction(async (tx) => {
      const cosmetic = await tx.cosmetic.findUnique({ where: { id: cosmeticId } });
      if (!cosmetic) throw new AppError(404, 'Cosmetic item not found', 'COSMETIC_NOT_FOUND');

      const existingInv = await tx.playerInventory.findUnique({
        where: { userId_cosmeticId: { userId, cosmeticId } }
      });
      if (cosmetic.isDefault || existingInv) {
        throw new AppError(409, 'Cosmetic already owned', 'ALREADY_OWNED');
      }

      const debit = await tx.playerProfile.updateMany({
        where: { userId, coins: { gte: cosmetic.priceCoins } },
        data: { coins: { decrement: cosmetic.priceCoins } }
      });
      if (debit.count === 0) {
        throw new AppError(400, 'Insufficient coins or profile not found', 'INSUFFICIENT_COINS');
      }

      await tx.playerInventory.create({ data: { userId, cosmeticId } });
      const profile = await tx.playerProfile.findUniqueOrThrow({ where: { userId } });
      const inv = await tx.playerInventory.findMany({ where: { userId }, select: { cosmeticId: true } });

      return {
        profile: { ...profile, equippedSlots: (profile.equippedSlots as Record<string, string>) ?? {} },
        ownedCosmeticIds: inv.map((i) => i.cosmeticId)
      };
    });
  }

  public async equipCosmetic(userId: string, slot: StoredCosmeticSlot, cosmeticId: string): Promise<StoredPlayerProfile> {
    const cosmetic = await this.prisma.cosmetic.findUnique({ where: { id: cosmeticId } });
    if (!cosmetic) throw new AppError(404, 'Cosmetic item not found', 'COSMETIC_NOT_FOUND');
    if (cosmetic.slot !== slot) throw new AppError(400, 'Cosmetic does not match requested slot', 'SLOT_MISMATCH');

    if (!cosmetic.isDefault) {
      const owned = await this.prisma.playerInventory.findUnique({
        where: { userId_cosmeticId: { userId, cosmeticId } }
      });
      if (!owned) throw new AppError(403, 'You do not own this cosmetic item', 'NOT_OWNED');
    }

    const profile = await this.prisma.playerProfile.findUnique({ where: { userId } });
    if (!profile) throw new AppError(404, 'Profile not found', 'PROFILE_NOT_FOUND');

    const nextSlots: Record<string, string> = {
      ...((profile.equippedSlots as Record<string, string>) ?? {}),
      [slot]: cosmeticId
    };
    const updated = await this.prisma.playerProfile.update({
      where: { userId },
      data: { equippedSlots: nextSlots as Prisma.InputJsonValue }
    });
    return { ...updated, equippedSlots: nextSlots };
  }

  public async recordAuthoritativeMatch(input: RecordMatchInput): Promise<void> {
    const endedAt = new Date();
    await this.prisma.$transaction(async (tx) => {
      await tx.match.create({
        data: {
          id: input.matchId,
          roomCode: input.roomCode ?? null,
          mode: input.mode,
          mapId: input.mapId,
          endedAt,
          durationSec: input.durationSec,
          serverRegion: input.serverRegion,
          players: {
            create: input.players.map((p) => ({
              userId: p.userId,
              assignedRole: p.assignedRole,
              finalScore: p.finalScore,
              cluesFound: p.cluesFound,
              tamperFound: p.tamperFound,
              destroyedEv: p.destroyedEv,
              disconnected: p.disconnected
            }))
          },
          result: {
            create: {
              outcome: input.outcome,
              thiefUserId: input.thiefUserId,
              accusedUserId: input.accusedUserId ?? null,
              accusationValid: input.accusationValid ?? null,
              extracted: input.extracted
            }
          },
          auditEvents: {
            create: input.auditEvents.map((ev) => ({
              evidenceId: ev.evidenceId,
              actorUserId: ev.actorUserId,
              actionType: ev.actionType,
              zoneId: ev.zoneId,
              integrityBefore: ev.integrityBefore,
              integrityAfter: ev.integrityAfter,
              occurredAt: ev.occurredAt ?? new Date()
            }))
          }
        }
      });

      for (const p of input.players) {
        const current = await tx.playerProfile.findUnique({ where: { userId: p.userId } });
        if (current) {
          const nextXp = current.xp + Math.max(0, p.xpGained);
          await tx.playerProfile.update({
            where: { userId: p.userId },
            data: {
              matchesPlayed: { increment: 1 },
              wins: { increment: p.wonMatch ? 1 : 0 },
              totalScore: { increment: Math.max(0, p.finalScore) },
              xp: nextXp,
              coins: { increment: Math.max(0, p.coinsGained) },
              level: computeLevelForXp(nextXp)
            }
          });
        }
      }
    });
  }

  public async getMatchHistoryForUser(userId: string, limit: number): Promise<StoredMatchHistoryRow[]> {
    const rows = await this.prisma.matchPlayer.findMany({
      where: { userId },
      take: limit,
      orderBy: { match: { startedAt: 'desc' } },
      include: { match: { include: { result: true } } }
    });
    return rows.map((r) => ({
      matchId: r.matchId,
      mode: r.match.mode,
      mapId: r.match.mapId,
      outcome: r.match.result?.outcome ?? 'ABORTED',
      durationSec: r.match.durationSec,
      endedAt: r.match.endedAt,
      assignedRole: r.assignedRole,
      finalScore: r.finalScore,
      cluesFound: r.cluesFound,
      tamperFound: r.tamperFound,
      destroyedEv: r.destroyedEv
    }));
  }

  public async getMatchParticipantIds(matchId: string): Promise<{ endedAt: Date | null; participantIds: string[] } | null> {
    const match = await this.prisma.match.findUnique({
      where: { id: matchId },
      include: { players: { select: { userId: true } } }
    });
    if (!match) return null;
    return {
      endedAt: match.endedAt,
      participantIds: match.players.map((p) => p.userId)
    };
  }

  public async getMatchAuditEvents(matchId: string): Promise<StoredAuditEventRow[]> {
    return this.prisma.evidenceAuditEvent.findMany({
      where: { matchId },
      orderBy: { occurredAt: 'asc' }
    });
  }

  public async getTopProfileScores(limit: number): Promise<Array<{ userId: string; displayName: string; totalScore: number; wins: number }>> {
    return this.prisma.playerProfile.findMany({
      take: limit,
      orderBy: [{ totalScore: 'desc' }, { wins: 'desc' }],
      select: { userId: true, displayName: true, totalScore: true, wins: true }
    });
  }

  public async listAchievementsForUser(userId: string): Promise<Array<StoredAchievementDef & { progress: number; unlockedAt: Date | null }>> {
    const defs = await this.prisma.achievement.findMany();
    const userProgress = await this.prisma.playerAchievement.findMany({ where: { userId } });
    const byId = new Map(userProgress.map((p) => [p.achievementId, p]));
    return defs.map((d) => ({
      ...d,
      progress: byId.get(d.id)?.progress ?? 0,
      unlockedAt: byId.get(d.id)?.unlockedAt ?? null
    }));
  }

  public async hasPurchaseReceipt(receiptToken: string): Promise<boolean> {
    const found = await this.prisma.purchase.findUnique({ where: { receiptToken } });
    return Boolean(found);
  }

  public async recordVerifiedPurchaseAndGrantCoins(input: {
    userId: string;
    productId: string;
    receiptToken: string;
    coinsToAdd: number;
  }): Promise<StoredPlayerProfile> {
    return this.prisma.$transaction(async (tx) => {
      const existing = await tx.purchase.findUnique({ where: { receiptToken: input.receiptToken } });
      if (existing) {
        throw new AppError(409, 'Receipt token already redeemed', 'REPLAY_RECEIPT_DETECTED');
      }

      await tx.purchase.create({
        data: {
          userId: input.userId,
          productId: input.productId,
          storePlatform: 'google_play',
          receiptToken: input.receiptToken,
          verified: true
        }
      });

      const updated = await tx.playerProfile.update({
        where: { userId: input.userId },
        data: { coins: { increment: Math.max(0, input.coinsToAdd) } }
      });

      return { ...updated, equippedSlots: (updated.equippedSlots as Record<string, string>) ?? {} };
    });
  }

  public async createPlayerReport(input: {
    reporterId: string;
    reportedId: string;
    matchId: string | null;
    reason: string;
    details: string | null;
  }): Promise<StoredReport> {
    if (input.reporterId === input.reportedId) {
      throw new AppError(400, 'Cannot report yourself', 'SELF_REPORT_FORBIDDEN');
    }
    const target = await this.prisma.user.findUnique({ where: { id: input.reportedId } });
    if (!target) {
      throw new AppError(404, 'Reported player does not exist', 'REPORTED_USER_NOT_FOUND');
    }

    return this.prisma.playerReport.create({
      data: {
        reporterId: input.reporterId,
        reportedId: input.reportedId,
        matchId: input.matchId,
        reason: input.reason,
        details: input.details
      }
    });
  }
}
