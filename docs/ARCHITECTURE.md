# System Architecture — THE LAST EVIDENCE

## 1. Overview
**THE LAST EVIDENCE** is a 6-player semi-realistic 3D social deduction and forensic investigation game for Android (1 hidden thief vs. 5 detectives) set in **Billionaire Mansion**.

The architecture separates responsibilities across three layers:
1. **Unity 6 Android Client (`unity-client/`)**
   - Rendering (URP 17 with Low/Medium/High quality tiers), Cinemachine 3 camera, Unity Input System mobile HUD, Animator, Audio, Addressables, NavMesh (for Solo Practice AI), and 25 mobile UI screens.
2. **Authoritative Multiplayer Server (Photon Fusion 2 `GameMode.Server`)**
   - Owns private role assignment, match state, evidence spawning & collection validation, thief ability cooldowns/charges, evidence destruction audit logs, deterministic weighted forensic calculations, accusation validation, helicopter extraction, and match scoring.
3. **Backend & Persistence Layer (`backend/`)**
   - Node.js, TypeScript, Express.js, PostgreSQL, Prisma ORM (`users`, `player_profiles`, `characters`, `cosmetics`, `player_inventory`, `matches`, `match_players`, `match_results`, `evidence_audit_events`, `achievements`, `player_achievements`, `purchases`, `player_reports`), Redis, Firebase Authentication, Firebase Cloud Messaging, and Firebase Crashlytics.

## 2. Unity Modular Assembly Layout
Under `unity-client/Assets/_Project/`:
- `Core/` (`TheLastEvidence.Core`): Shared contracts, enums, ScriptableObject configuration assets (`MatchConfigSO`, `ScoringRulesSO`, `AbilityConfigSO`, `ForensicWeightsSO`, `MansionZoneSO`), and event bus.
- `Networking/` (`TheLastEvidence.Networking`): Photon Fusion 2 `NetworkRunner`, dedicated server guards, private role delivery, reconnection sync, and lag compensation.
- `Gameplay/` (`TheLastEvidence.Gameplay`): Player controller, Cinemachine rig, Input System bindings, Billionaire Mansion 14 areas, 10 evidence types, 6 thief abilities, 3D forensic machine, helicopter extraction, scoring rules, NavMesh solo AI, and audio.
- `UI/` (`TheLastEvidence.UI`): 25 mobile screens, customizable HUD layout, safe-area support.
- `Editor/` (`TheLastEvidence.Editor`): Android URP 3-tier pipeline setup (`Low`, `Medium`, `High`) and build configuration.
- `Tests/EditMode/` & `Tests/PlayMode/`: Deterministic unit tests and 6-client multiplayer/security tests.

## 3. Security & Anti-Cheat Boundaries
- **No Client Trust:** Clients send *intent* (`NetworkInput` or validation RPCs). The dedicated server and backend validate proximity, cooldowns, charges, receipts, and scores.
- **Role Isolation:** `PlayerNetworkState` contains zero role information. Thief role and private ability state replicate strictly to the owning `PlayerRef`.
- **Tamper Audit:** Evidence destruction never erases historical server state; `EvidenceAuditEvent` records preserve tampering traces for detective discovery and post-match persistence.
