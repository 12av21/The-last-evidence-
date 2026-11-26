# Multiplayer Implementation Strategy — Photon Fusion 2 Dedicated Server

## 1. Topology Choice
- **Public Competitive Matches:** **Dedicated Authoritative Server** (`GameMode.Server` in Photon Fusion 2). No player device acts as host, preventing host-peeking into memory for the thief's identity or manipulating match outcomes.
- **Private / Custom Rooms:** Server-authoritative simulation running on dedicated regional containers spun up on demand via backend room allocation.
- **Target Capacity:** Strictly **6 players** (`1 Thief`, `5 Detectives`) for public competitive matches. Public match countdown will not start with fewer than 6 ready players.

## 2. Role Assignment & Secrecy Guarantees
1. Upon 6/6 player connection and readiness confirmation, the dedicated server executes a cryptographically unbiased shuffle (`System.Security.Cryptography.RandomNumberGenerator`) to select 1 `PlayerRef` as `THIEF` and 5 as `DETECTIVE`.
2. **Zero Shared Role State:**
   - The `PlayerNetworkState` `[Networked]` struct **does not contain** a `Role` field.
   - All 6 player avatars share identical detective visual silhouettes, animations, and public metadata.
   - Thief-specific ability cooldowns and charges are replicated **only** via a private `PlayerPrivateSecret` object whose `NetworkObject` interest/visibility or targeted `RPC` is restricted strictly to the owning `InputAuthority` `PlayerRef`.
3. **Verification Requirement (Phase 13):** Automated 6-client simulation tests inspect every packet/RPC and local client memory model on detective clients to verify zero leakage of the thief's `PlayerRef` or role enum.

## 3. Server-Authoritative Gameplay Validation
| Action | Client Request | Server Validation & Authority |
| :--- | :--- | :--- |
| Movement & Crouch/Jump | `NetworkInput` (move vector, look yaw, action buttons) | Server ticks movement, enforces speed limits & silent-step stamina/cooldowns. |
| Evidence Collection | `RPC_RequestCollectEvidence(evidenceId)` | Checks player proximity (< 2.5m), line-of-sight/zone, item not destroyed, not already collected by player; updates integrity/discovery status. |
| Evidence Destruction / Tamper | `RPC_RequestTamperEvidence(evidenceId, action)` | Verifies caller is `THIEF`, ability off cooldown & charges > 0, proximity valid; records `EvidenceAuditEvent` (leaving forensic tampering traces). |
| Forensic Submission & Analysis | `RPC_SubmitEvidenceToMachine(evidenceId[])` | Verifies proximity to Forensic Machine in Laboratory/Security; prevents duplicate scoring; executes weighted suspicion algorithm server-side. |
| Final Accusation | `RPC_InitiateAccusation(suspectId)` | Validates cooldown/consensus rules; checks true role server-side; awards +20 & Detective Victory if correct, or applies configurable penalty if wrong. |
| Helicopter Extraction | `RPC_ActivateExtraction()` / `RPC_BoardHelicopter()` | Validates caller is `THIEF`, extraction unlocked/timer complete, thief inside Landing Zone; broadcasts Extraction Alert to all clients; detectives can interrupt via proximity/interdiction. |

## 4. Disconnection, Reconnection & Lag Compensation
- **Disconnect Grace Window:** Configurable (default `90s` in `MatchConfigSO`). Disconnected player's character remains in-world in an inactive/vulnerable state; role is preserved server-side.
- **Reconnection:** Client authenticates with Firebase JWT -> requests active match ticket from Redis -> rejoins Photon Fusion 2 session with matching `PlayerRef` / user token -> server resends private role & current replicated match state snapshot.
- **Timeout & Thief Disconnect:** If the thief fails to reconnect past the grace window (configurable rule), the match resolves cleanly and logs server telemetry.
- **Lag Compensation:** Uses Photon Fusion 2 `LagCompensated` hitbox/raycast queries for detective scanner targeting, CCTV line-of-sight, and extraction interruption checks.
