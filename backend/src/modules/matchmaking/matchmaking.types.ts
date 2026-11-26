export type MatchmakingMode = 'CLASSIC_MULTIPLAYER' | 'SOLO_PRACTICE' | 'PRIVATE_ROOM';

export type ConnectionState = 'CONNECTED' | 'DISCONNECTED_GRACE' | 'TIMED_OUT';

export type RoomState = 'LOBBY' | 'COUNTDOWN' | 'IN_MATCH' | 'COMPLETED';

export interface LobbySlot {
  userId: string;
  displayName: string;
  characterId: string;
  slotIndex: number;
  isReady: boolean;
  isHost: boolean;
  connectionStatus: ConnectionState;
}

export interface MatchRoom {
  roomId: string;
  roomCode: string;
  mode: MatchmakingMode;
  mapId: string;
  durationMinutes: number;
  maxPlayers: number;
  state: RoomState;
  countdownEndsAtMs: number | null;
  players: LobbySlot[];
  createdAtMs: number;
}

export interface FriendInvite {
  inviteId: string;
  fromUserId: string;
  toUserId: string;
  roomId: string;
  roomCode: string;
  expiresAtMs: number;
}

export interface ReconnectSessionTicket {
  matchId: string;
  userId: string;
  roomCode: string;
  token: string;
  expiresAtMs: number;
}
