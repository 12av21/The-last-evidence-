import { describe, expect, it } from 'vitest';
import { RoleAssignmentService } from '../src/modules/matches/role-assignment.service.js';

describe('RoleAssignmentService (Phase 4 - Secret Roles & Zero Leakage)', () => {
  it('assigns exactly 1 THIEF and 5 DETECTIVES among 6 players', () => {
    const svc = new RoleAssignmentService();
    const userIds = ['u1', 'u2', 'u3', 'u4', 'u5', 'u6'];

    for (let i = 0; i < 20; i++) {
      const roles = svc.assignMatchRoles(`match_${i}`, userIds);
      const values = Array.from(roles.values());
      expect(values.filter((r) => r === 'THIEF')).toHaveLength(1);
      expect(values.filter((r) => r === 'DETECTIVE')).toHaveLength(5);
    }
  });

  it('redacts all roles in public roster until matchCompleted is true', () => {
    const svc = new RoleAssignmentService();
    const roster = [
      { userId: 'u1', displayName: 'A', slotIndex: 0, characterId: 'c1' },
      { userId: 'u2', displayName: 'B', slotIndex: 1, characterId: 'c1' },
      { userId: 'u3', displayName: 'C', slotIndex: 2, characterId: 'c1' },
      { userId: 'u4', displayName: 'D', slotIndex: 3, characterId: 'c1' },
      { userId: 'u5', displayName: 'E', slotIndex: 4, characterId: 'c1' },
      { userId: 'u6', displayName: 'F', slotIndex: 5, characterId: 'c1' }
    ];

    svc.assignMatchRoles('m_live', roster.map((r) => r.userId));

    const inProgressView = svc.buildPublicPlayerRoster('m_live', roster, false);
    const serialized = JSON.stringify(inProgressView);
    expect(serialized).not.toContain('THIEF');
    expect(serialized).not.toContain('DETECTIVE');
    expect(inProgressView.every((p) => p.revealedRole === undefined)).toBe(true);

    // Individual private query returns only requester's own role
    const own = svc.getPrivateRoleForUser('m_live', 'u3');
    expect(own.userId).toBe('u3');
    expect(['THIEF', 'DETECTIVE']).toContain(own.role);

    // Completed match reveals roles
    const finalView = svc.buildPublicPlayerRoster('m_live', roster, true);
    expect(finalView.filter((p) => p.revealedRole === 'THIEF')).toHaveLength(1);
  });
});
