import crypto from 'node:crypto';
import {
  FriendInvite,
  LobbySlot,
  MatchmakingMode,
  MatchRoom,
  ReconnectSessionTicket
} from './matchmaking.types.js';

const ROOM_CODE_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';

export class MatchmakingError extends Error {
  constructor(
    public readonly statusCode: number,
    message: string
  ) {
    super(message);
    this.name = 'MatchmakingError';
  }
}

export class MatchmakingService {
  private readonly rooms = new Map<string, MatchRoom>();
  private readonly roomIdByCode = new Map<string, string>();
  private readonly quickMatchQueue: Array<{ userId: string; displayName: string; characterId: string }> = [];
  private readonly invites = new Map<string, FriendInvite>();
  private readonly reconnectTickets = new Map<string, ReconnectSessionTicket>();

  private readonly countdownDurationMs = 5_000;
  private readonly disconnectGraceMs = 90_000;

  public enqueueQuickMatch(
    userId: string,
    displayName: string,
    characterId: string,
    nowMs: number = Date.now()
  ): { status: 'QUEUED' | 'MATCH_FORMED'; room?: MatchRoom; queueSize: number } {
    const alreadyQueued = this.quickMatchQueue.some((q) => q.userId === userId);
    if (!alreadyQueued) {
      this.quickMatchQueue.push({ userId, displayName, characterId });
    }

    if (this.quickMatchQueue.length < 6) {
      return { status: 'QUEUED', queueSize: this.quickMatchQueue.length };
    }

    const batch = this.quickMatchQueue.splice(0, 6);
    const room = this.createRoomInternal('CLASSIC_MULTIPLAYER', 25, nowMs);
    batch.forEach((entry, idx) => {
      room.players.push({
        userId: entry.userId,
        displayName: entry.displayName,
        characterId: entry.characterId,
        slotIndex: idx,
        isReady: false,
        isHost: false,
        connectionStatus: 'CONNECTED'
      });
    });

    return { status: 'MATCH_FORMED', room: this.cloneRoom(room), queueSize: this.quickMatchQueue.length };
  }

  public createPrivateRoom(
    hostUserId: string,
    hostDisplayName: string,
    characterId: string,
    durationMinutes = 25,
    nowMs: number = Date.now()
  ): MatchRoom {
    const clampedDuration = Math.min(35, Math.max(10, Math.round(durationMinutes)));
    const room = this.createRoomInternal('PRIVATE_ROOM', clampedDuration, nowMs);
    room.players.push({
      userId: hostUserId,
      displayName: hostDisplayName,
      characterId,
      slotIndex: 0,
      isReady: false,
      isHost: true,
      connectionStatus: 'CONNECTED'
    });
    return this.cloneRoom(room);
  }

  public joinPrivateRoomByCode(
    roomCode: string,
    userId: string,
    displayName: string,
    characterId: string
  ): MatchRoom {
    const normalized = roomCode.trim().toUpperCase();
    const roomId = this.roomIdByCode.get(normalized);
    if (!roomId) {
      throw new MatchmakingError(404, 'Room code not found.');
    }

    const room = this.requireRoom(roomId);
    if (room.mode !== 'PRIVATE_ROOM') {
      throw new MatchmakingError(403, 'Cannot join public match via room code.');
    }
    if (room.state !== 'LOBBY') {
      throw new MatchmakingError(409, 'Match already started.');
    }

    const existing = room.players.find((p) => p.userId === userId);
    if (existing) {
      existing.connectionStatus = 'CONNECTED';
      return this.cloneRoom(room);
    }

    if (room.players.length >= room.maxPlayers) {
      throw new MatchmakingError(409, 'Room is full (6/6).');
    }

    room.players.push({
      userId,
      displayName,
      characterId,
      slotIndex: room.players.length,
      isReady: false,
      isHost: false,
      connectionStatus: 'CONNECTED'
    });

    return this.cloneRoom(room);
  }

  public setPlayerReady(roomId: string, userId: string, isReady: boolean, nowMs: number = Date.now()): MatchRoom {
    const room = this.requireRoom(roomId);
    if (room.state !== 'LOBBY' && room.state !== 'COUNTDOWN') {
      throw new MatchmakingError(409, 'Cannot change ready state outside lobby.');
    }

    const player = room.players.find((p) => p.userId === userId);
    if (!player) {
      throw new MatchmakingError(404, 'Player is not in this room.');
    }

    player.isReady = isReady;
    this.evaluateCountdown(room, nowMs);
    return this.cloneRoom(room);
  }

  public canStartMatch(roomId: string): boolean {
    const room = this.requireRoom(roomId);
    if (room.mode === 'CLASSIC_MULTIPLAYER' && room.players.length !== 6) {
      return false;
    }
    if (room.mode === 'PRIVATE_ROOM' && room.players.length < 2) {
      return false;
    }
    return room.players.every((p) => p.connectionStatus === 'CONNECTED' && p.isReady);
  }

  public transitionToMatchIfReady(roomId: string, nowMs: number = Date.now()): MatchRoom {
    const room = this.requireRoom(roomId);
    if (!this.canStartMatch(roomId)) {
      throw new MatchmakingError(409, 'Not all required players are connected and ready.');
    }
    if (room.countdownEndsAtMs !== null && nowMs < room.countdownEndsAtMs) {
      throw new MatchmakingError(409, 'Lobby countdown still in progress.');
    }
    room.state = 'IN_MATCH';
    return this.cloneRoom(room);
  }

  public sendFriendInvite(
    fromUserId: string,
    toUserId: string,
    roomId: string,
    nowMs: number = Date.now()
  ): FriendInvite {
    const room = this.requireRoom(roomId);
    const senderInRoom = room.players.some((p) => p.userId === fromUserId);
    if (!senderInRoom) {
      throw new MatchmakingError(403, 'Only room participants can send invites.');
    }

    const invite: FriendInvite = {
      inviteId: crypto.randomUUID(),
      fromUserId,
      toUserId,
      roomId: room.roomId,
      roomCode: room.roomCode,
      expiresAtMs: nowMs + 5 * 60_000
    };
    this.invites.set(invite.inviteId, invite);
    return { ...invite };
  }

  public markDisconnectedAndIssueTicket(
    roomId: string,
    userId: string,
    nowMs: number = Date.now()
  ): ReconnectSessionTicket {
    const room = this.requireRoom(roomId);
    const player = room.players.find((p) => p.userId === userId);
    if (!player) {
      throw new MatchmakingError(404, 'Player not found in match.');
    }

    player.connectionStatus = 'DISCONNECTED_GRACE';
    if (room.state === 'COUNTDOWN') {
      room.state = 'LOBBY';
      room.countdownEndsAtMs = null;
    }

    const ticket: ReconnectSessionTicket = {
      matchId: room.roomId,
      userId,
      roomCode: room.roomCode,
      token: crypto.randomBytes(24).toString('hex'),
      expiresAtMs: nowMs + this.disconnectGraceMs
    };
    this.reconnectTickets.set(`${room.roomId}:${userId}`, ticket);
    return { ...ticket };
  }

  public redeemReconnectTicket(
    matchId: string,
    userId: string,
    token: string,
    nowMs: number = Date.now()
  ): MatchRoom {
    const key = `${matchId}:${userId}`;
    const stored = this.reconnectTickets.get(key);
    if (!stored || stored.token !== token || nowMs > stored.expiresAtMs) {
      throw new MatchmakingError(401, 'Invalid or expired reconnection ticket.');
    }

    const room = this.requireRoom(matchId);
    const player = room.players.find((p) => p.userId === userId);
    if (!player) {
      throw new MatchmakingError(404, 'Player slot no longer exists.');
    }

    player.connectionStatus = 'CONNECTED';
    this.reconnectTickets.delete(key);
    return this.cloneRoom(room);
  }

  private evaluateCountdown(room: MatchRoom, nowMs: number): void {
    const allReady = this.canStartMatch(room.roomId);
    if (allReady) {
      if (room.state === 'LOBBY') {
        room.state = 'COUNTDOWN';
        room.countdownEndsAtMs = nowMs + this.countdownDurationMs;
      }
    } else if (room.state === 'COUNTDOWN') {
      room.state = 'LOBBY';
      room.countdownEndsAtMs = null;
    }
  }

  private createRoomInternal(mode: MatchmakingMode, durationMinutes: number, nowMs: number): MatchRoom {
    const roomId = crypto.randomUUID();
    const roomCode = this.generateUniqueRoomCode();
    const room: MatchRoom = {
      roomId,
      roomCode,
      mode,
      mapId: 'billionaire_mansion',
      durationMinutes,
      maxPlayers: 6,
      state: 'LOBBY',
      countdownEndsAtMs: null,
      players: [],
      createdAtMs: nowMs
    };
    this.rooms.set(roomId, room);
    this.roomIdByCode.set(roomCode, roomId);
    return room;
  }

  private generateUniqueRoomCode(): string {
    for (let attempt = 0; attempt < 20; attempt++) {
      let code = '';
      for (let i = 0; i < 6; i++) {
        code += ROOM_CODE_ALPHABET[crypto.randomInt(0, ROOM_CODE_ALPHABET.length)];
      }
      if (!this.roomIdByCode.has(code)) {
        return code;
      }
    }
    throw new MatchmakingError(500, 'Unable to allocate unique room code.');
  }

  private requireRoom(roomId: string): MatchRoom {
    const room = this.rooms.get(roomId);
    if (!room) {
      throw new MatchmakingError(404, 'Room not found.');
    }
    return room;
  }

  private cloneRoom(room: MatchRoom): MatchRoom {
    return {
      ...room,
      players: room.players.map((p: LobbySlot) => ({ ...p }))
    };
  }
}
