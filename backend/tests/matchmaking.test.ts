import { describe, expect, it } from 'vitest';
import { MatchmakingError, MatchmakingService } from '../src/modules/matchmaking/matchmaking.service.js';

describe('MatchmakingService (Phase 3 - 6-Player Lobby & Reconnection)', () => {
  it('forms a classic public match only when 6 players enter the queue', () => {
    const svc = new MatchmakingService();

    for (let i = 1; i <= 5; i++) {
      const res = svc.enqueueQuickMatch(`u${i}`, `Detective${i}`, 'det_m');
      expect(res.status).toBe('QUEUED');
      expect(res.queueSize).toBe(i);
    }

    const sixth = svc.enqueueQuickMatch('u6', 'Detective6', 'det_f');
    expect(sixth.status).toBe('MATCH_FORMED');
    expect(sixth.room?.players).toHaveLength(6);
    expect(sixth.room?.state).toBe('LOBBY');
  });

  it('refuses to start a classic public match unless all 6 players are connected and ready', () => {
    const svc = new MatchmakingService();
    let roomId = '';

    for (let i = 1; i <= 6; i++) {
      const res = svc.enqueueQuickMatch(`u${i}`, `P${i}`, 'det_m');
      if (res.room) roomId = res.room.roomId;
    }

    for (let i = 1; i <= 5; i++) {
      const r = svc.setPlayerReady(roomId, `u${i}`, true, 1_000);
      expect(r.state).toBe('LOBBY');
    }
    expect(svc.canStartMatch(roomId)).toBe(false);

    const ready6 = svc.setPlayerReady(roomId, 'u6', true, 1_000);
    expect(ready6.state).toBe('COUNTDOWN');
    expect(svc.canStartMatch(roomId)).toBe(true);

    expect(() => svc.transitionToMatchIfReady(roomId, 3_000)).toThrow(MatchmakingError);
    const started = svc.transitionToMatchIfReady(roomId, 7_000);
    expect(started.state).toBe('IN_MATCH');
  });

  it('supports private room creation, room-code joining, friend invites, and reconnection tickets', () => {
    const svc = new MatchmakingService();
    const room = svc.createPrivateRoom('host1', 'Host', 'det_m', 25, 1_000);
    expect(room.roomCode).toHaveLength(6);

    const invite = svc.sendFriendInvite('host1', 'guest1', room.roomId, 1_000);
    expect(invite.roomCode).toBe(room.roomCode);

    const joined = svc.joinPrivateRoomByCode(room.roomCode, 'guest1', 'Guest', 'det_f');
    expect(joined.players).toHaveLength(2);

    svc.setPlayerReady(room.roomId, 'host1', true, 2_000);
    svc.setPlayerReady(room.roomId, 'guest1', true, 2_000);
    svc.transitionToMatchIfReady(room.roomId, 8_000);

    const ticket = svc.markDisconnectedAndIssueTicket(room.roomId, 'guest1', 10_000);
    const restored = svc.redeemReconnectTicket(room.roomId, 'guest1', ticket.token, 25_000);
    expect(restored.players.find((p) => p.userId === 'guest1')?.connectionStatus).toBe('CONNECTED');

    expect(() => svc.redeemReconnectTicket(room.roomId, 'guest1', 'bad_token', 25_000)).toThrow(MatchmakingError);
  });
});
