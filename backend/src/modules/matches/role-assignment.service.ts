import crypto from 'node:crypto';

export type ServerPlayerRole = 'DETECTIVE' | 'THIEF';

export interface PrivateRoleAssignment {
  matchId: string;
  userId: string;
  role: ServerPlayerRole;
}

export interface PublicMatchPlayerView {
  userId: string;
  displayName: string;
  slotIndex: number;
  characterId: string;
  /** Only populated once matchCompleted === true */
  revealedRole?: ServerPlayerRole;
}

export class RoleAssignmentService {
  private readonly serverRolesByMatch = new Map<string, Map<string, ServerPlayerRole>>();

  public assignMatchRoles(matchId: string, userIds: string[]): Map<string, ServerPlayerRole> {
    if (userIds.length < 2) {
      throw new Error('At least 2 players are required for role assignment.');
    }

    const thiefIndex = crypto.randomInt(0, userIds.length);
    const assignment = new Map<string, ServerPlayerRole>();
    userIds.forEach((uid, idx) => {
      assignment.set(uid, idx === thiefIndex ? 'THIEF' : 'DETECTIVE');
    });

    this.serverRolesByMatch.set(matchId, assignment);
    return new Map(assignment);
  }

  public getPrivateRoleForUser(matchId: string, requesterUserId: string): PrivateRoleAssignment {
    const roles = this.serverRolesByMatch.get(matchId);
    if (!roles) {
      throw new Error('Match roles not initialized.');
    }
    const role = roles.get(requesterUserId);
    if (!role) {
      throw new Error('Requester is not a participant in this match.');
    }

    return {
      matchId,
      userId: requesterUserId,
      role
    };
  }

  /**
   * Builds a safe public roster view. Strictly omits roles while matchCompleted is false.
   */
  public buildPublicPlayerRoster(
    matchId: string,
    players: Array<{ userId: string; displayName: string; slotIndex: number; characterId: string }>,
    matchCompleted: boolean
  ): PublicMatchPlayerView[] {
    const roles = this.serverRolesByMatch.get(matchId);
    return players.map((p) => {
      const view: PublicMatchPlayerView = {
        userId: p.userId,
        displayName: p.displayName,
        slotIndex: p.slotIndex,
        characterId: p.characterId
      };
      if (matchCompleted && roles) {
        view.revealedRole = roles.get(p.userId);
      }
      return view;
    });
  }
}
