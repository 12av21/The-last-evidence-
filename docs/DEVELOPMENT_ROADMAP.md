# Development Roadmap — THE LAST EVIDENCE

Following Section 15 & Rule 16.16, this roadmap tracks every phase and requirement status (`Completed`, `Pending`, `Blocked`).

## Phase 0 — Foundation [Completed]
- [x] Inspect available environment & toolchain
- [x] Unity 6 project foundation (`unity-client/ProjectSettings/ProjectVersion.txt`)
- [x] Package manifest (`URP 17.0.3`, `Cinemachine 3.1.2`, `Input System 1.11.2`, `Addressables 2.2.2`, `AI Navigation 2.0.5`, `TextMeshPro 3.0.9`, `Test Framework 1.4.5`)
- [x] Modular `.asmdef` folder hierarchy (`Core`, `Networking`, `Gameplay`, `UI`, `Editor`, `Tests.EditMode`, `Tests.PlayMode`)
- [x] Android URP 3-tier configuration script (`Low`, `Medium`, `High`) + IL2CPP/ARM64/ASTC settings
- [x] Node.js + TypeScript + Express + Prisma (`12+` tables) + Redis backend scaffold (`backend/`)
- [x] Git initialization & Phase 0 milestone commits
- [x] Documentation (`GDD.md`, `ARCHITECTURE.md`, `MULTIPLAYER_STRATEGY.md`, `URP_ANDROID_CONFIG.md`, `TESTING_STRATEGY.md`, `DEVELOPMENT_ROADMAP.md`, `PHASE_0_REPORT.md`)
- [ ] *Blocked in cloud container:* Local Unity 6 Editor compilation & Photon Fusion 2 / Firebase `.unitypackage` import (must be run locally on Unity 6 workstation)

## Phase 1 — Character [Code Complete — Pending Local Unity 6 Build/PlayMode Verification]
- [x] Shared contracts & deterministic math (`CharacterInputFrame`, `LocomotionMath`)
- [x] Configurable ScriptableObjects (`CharacterMovementConfigSO`, `CameraRigConfigSO`, `MobileInputConfigSO`)
- [x] Third-person character controller (`ThirdPersonCharacterController`: walk, run, crouch with clearance check, coyote/buffered jump, slope/gravity)
- [x] Cinemachine 3 camera rig (`ThirdPersonCameraRig`: yaw/pitch pivot, crouch offset, run/inspect FOV, runtime sensitivity & invert-Y)
- [x] Unity Animator driver (`CharacterAnimatorDriver` + `CharacterPhase1SetupUtility` AnimatorController builder)
- [x] Unity Input System & Mobile HUD (`MobileInputManager`, `VirtualJoystickWidget`, `TouchLookZoneWidget`, `HudActionButtonWidget`, `MobileHudLayoutController` with SafeArea & custom layout persistence)
- [x] EditMode unit tests written (`CharacterLocomotionTests`)
- [ ] *Blocked in cloud container:* Run `CharacterPhase1SetupUtility`, compile C# assemblies, and execute PlayMode/EditMode tests in Unity 6 Editor locally

## Phase 2 — Environment [Code Complete — Pending Local Unity 6 Scene/NavMesh Verification]
- [x] Scalable map & zone contracts (`MapDefinitionSO`, `MansionZoneSO`, `MapId`, `MansionZoneId` with all 14 Billionaire Mansion areas)
- [x] Interactive doors & hidden passages (`InteractiveDoor` with `NavMeshObstacle` carving)
- [x] CCTV camera nodes (`SecurityCameraNode` with sweep, FOV + occlusion raycast, sabotage state)
- [x] Searchable props, evidence anchors & stealth cover (`SearchableContainer`, `EvidenceSpawnPoint`, `HidingSpot`)
- [x] Zone triggers & player proximity detector (`MansionZoneVolume`, `InteractionDetector`)
- [x] Modular 3D Mansion generator & validator (`BillionaireMansionPhase2SetupUtility` + `NavMeshSurface` baking + `LODGroup`s)
- [x] EditMode unit tests written (`MansionEnvironmentTests`)
- [ ] *Blocked in cloud container:* Run `BillionaireMansionPhase2SetupUtility` & `MansionEnvironmentTests` inside Unity 6 Editor locally

## Phase 3 — Multiplayer [Code Complete — Backend Tests Verified; Unity Fusion Import Pending]
- [x] Authoritative 6-player lobby, countdown gating & spawn coordinator (`AuthoritativeMatchCoordinator`, `MatchConfigSO`, `ServerAntiCheatMath`)
- [x] Transport abstraction & 6-client simulation harness (`IMultiplayerTransport`, `SimulatedAuthoritativeTransport`)
- [x] Photon Fusion 2 Dedicated Server (`GameMode.Server`) adapter & public state sync (`FusionDedicatedNetworkAdapter`, `FusionPlayerSyncBehaviour`, `NetworkPlayerInterpolator`)
- [x] Reconnection ticket flow & movement sanity anti-cheat validation
- [x] Backend 6-player matchmaking, private room codes, friend invites & reconnection API (`backend/src/modules/matchmaking/`)
- [x] Vitest backend suite (`backend/tests/matchmaking.test.ts`) & Unity EditMode tests (`MultiplayerLobbyAndSyncTests.cs`)
- [ ] *Blocked in cloud container:* Import Photon Fusion 2 `.unitypackage` locally and run Unity PlayMode 6-client tests

## Phase 4 — Roles [Code Complete — Backend Secrecy Tests Verified; Unity Test Runner Pending]
- [x] Role contracts & configurable objectives (`RoleContracts.cs`, `RoleObjectivesConfigSO`)
- [x] Server-side cryptographic RNG role assignment & zero-leak targeted delivery (`ServerRoleAssignmentService`, `LocalPrivateRoleStore`, `FusionPrivateRoleChannel`, `SimulatedAuthoritativeTransport`)
- [x] Private Role Reveal screen, Objective Tracker HUD, Detective HUD panel & Thief HUD panel (`UI/Roles/*`)
- [x] Backend role assignment & public roster redaction (`backend/src/modules/matches/role-assignment.service.ts`) + Vitest (`role-assignment.test.ts`)
- [x] Unity EditMode 6-client zero-leakage tests written (`RoleAssignmentAndSecrecyTests.cs`)
- [ ] *Blocked in cloud container:* Execute Unity EditMode/PlayMode tests in Unity 6 Editor locally

## Phase 5 — Investigation [Code Complete — Pending Local Unity 6 Test Runner Verification]
- [x] Evidence contracts & config across all 10 evidence categories (`EvidenceContracts.cs`, `EvidenceSpawnConfigSO`)
- [x] Server-authoritative evidence registry (`ServerEvidenceRegistry`: spawning, proximity check, container search gating, duplicate collection/submission prevention, tampering discovery)
- [x] Interactive 3D world clue & forensic scanner (`EvidenceWorldItem`, `DetectiveForensicScanner`)
- [x] Client Evidence Inventory UI (`EvidenceInventoryController`)
- [x] EditMode tests written (`EvidenceInvestigationTests.cs`)
- [ ] *Blocked in cloud container:* Execute Unity EditMode/PlayMode tests in Unity 6 Editor locally

## Phase 6 — Thief [Code Complete — Pending Local Unity 6 Test Runner Verification]
- [x] Contracts & configurable `ThiefAbilityConfigSO` for all 6 abilities (`EvidenceDestruction`, `CctvSabotage`, `NoiseDistraction`, `EvidenceContamination`, `SilentMovement`, `EmergencyEscapeGadget`)
- [x] Server-authoritative `ServerThiefAbilityService` (role auth, cooldowns, finite charges, proximity checks, immutable `ServerEvidenceAuditEvent` logs)
- [x] Gameplay feedback & UI (`ThiefAbilityExecutor`, `DistractionEmitter`, `ThiefAbilityBarController`)
- [x] EditMode tests written (`ThiefAbilitiesAndAuditTests.cs`)
- [ ] *Blocked in cloud container:* Execute Unity EditMode/PlayMode tests in Unity 6 Editor locally

## Phase 7 — Forensics [Code Complete — Pending Local Unity 6 Test Runner Verification]
- [x] Forensic contracts & configurable weights (`ForensicContracts.cs`, `ForensicWeightsConfigSO`, `ForensicAnalysisMath`)
- [x] 3D Forensic Laboratory Machine (`ForensicAnalysisMachine`)
- [x] Server-authoritative analysis & coordinated team accusation (`ServerForensicAndAccusationService`)
- [x] Forensic Machine, Suspect Ranking & Final Accusation UI (`UI/Forensics/*`)
- [x] EditMode tests written (`ForensicAnalysisAndAccusationTests.cs`)
- [ ] *Blocked in cloud container:* Execute Unity EditMode/PlayMode tests in Unity 6 Editor locally

## Phase 8 — Extraction [Code Complete — Pending Local Unity 6 Test Runner Verification]
- [x] Extraction & Scoring contracts + configs (`ExtractionAndScoringContracts.cs`, `ExtractionConfigSO`, `ScoringRulesConfigSO`)
- [x] Server-authoritative extraction & interruption (`ServerHelicopterExtractionService`)
- [x] Server-authoritative mode-specific scoring (`ServerMatchScoringService`: `+4` valid clue, `0` duplicate, `+5` tampering, `+3` destruction, `-1/10m`, `+20` accusation, `+30` escape)
- [x] 3D Helicopter rig (`HelicopterController`: rotors, landing/takeoff, boarding & interrupt interactable) + UI (`ExtractionAlertHudController`, `MatchResultScreenController`)
- [x] EditMode tests written (`ExtractionAndScoringTests.cs`)
- [ ] *Blocked in cloud container:* Execute Unity EditMode/PlayMode tests in Unity 6 Editor locally

## Phase 9 — Progression [Code Complete — Pending Local Unity 6 Test Runner Verification]
- [x] Progression contracts & ScriptableObject config (`ProgressionContracts.cs`, `ProgressionConfigSO`, `ProgressionMath`: XP/level curve, coins, ownership-gated cosmetic equip/unlock with zero stat modifiers)
- [x] Modular Male/Female character appearance rig & cosmetic slots (`ModularCharacterAppearance`: hairstyles, suits, luxury outfits, accessories, vehicles, helicopter skins)
- [x] Solo Practice AI NavMesh controller (`SoloPracticeAiController`) & centralized mansion audio manager (`MansionAudioManager`)
- [x] 25-screen UI router with back-stack (`GameScreenRouter`) + Customization/Inventory & Profile/Leaderboard/Achievements/Settings UI controllers (`UI/Progression/*`)
- [x] EditMode tests written (`ProgressionAndCustomizationTests.cs`)
- [ ] *Blocked in cloud container:* Execute Unity EditMode/PlayMode tests in Unity 6 Editor locally

## Phase 10 — Backend [Code & Vitest API Suite Complete — Live Postgres/Redis Integration Pending]
- [x] Firebase Auth Bearer verification middleware (`requireFirebaseAuth`) + timing-safe dedicated server auth (`requireDedicatedServerKey`) (`modules/auth/auth.middleware.ts`)
- [x] Prisma ORM (`PrismaBackendStore`) & test-harness (`InMemoryBackendStore`) repository abstraction across Users, Profiles, Inventory, Cosmetics, Matches, EvidenceAuditEvents, Achievements, Purchases & Reports (`infra/store.ts`)
- [x] Redis sorted-set leaderboard cache (`RedisLeaderboardCache` + in-memory fallback) (`infra/redis.ts`, `modules/leaderboards/leaderboards.router.ts`)
- [x] Authoritative match recording, mode-specific scoring parity, XP/coin awards, achievement unlocks & sealed post-match audit retrieval (`modules/matches/matches.service.ts`, `matches.router.ts`)
- [x] Google Play RSA signature verification with unique-token anti-replay protection (`modules/purchases/purchases.service.ts`, `purchases.router.ts`)
- [x] Profiles, ownership-gated Inventory, Achievements, Player Reports & Account deletion routes + Helmet, allowlisted CORS, Pino redaction & tiered rate limiting (`server.ts`)
- [x] TypeScript typecheck (`tsc --noEmit`), build (`tsc`), and Vitest HTTP/API test suite (`10/10` tests passing across `matchmaking`, `role-assignment`, and `backend-api`)
- [ ] *Blocked in cloud container:* Live PostgreSQL (`prisma migrate`) & Redis server execution (no Postgres/Redis daemons in container)

## Phase 11 — Quality [Code & Security Tests Complete — Unity Device Profiling Pending]
- [x] PlayMode 6-client end-to-end simulation test suite (`SixPlayerEndToEndMatchTests`: lobby gate, zero Thief role leakage, evidence + tamper audit, forensic consensus accusation, helicopter escape/interrupt, disconnect/reconnect recovery)
- [x] Runtime URP Low / Medium / High quality preset switcher (`GraphicsPresetSpec`, `GraphicsQualityManager`: `0.70x`/`0.85x`/`1.00x` render scales, `30`/`60` FPS targets)
- [x] Backend security & anti-cheat Vitest suite (`security-anticheat.test.ts`: banned user rejection, CORS 403 origin check, client score/forged server key blocking, role-secrecy serialization check, burst rate-limiting — `15/15` total Vitest tests passing)
- [ ] *Blocked in cloud container:* Execute Unity PlayMode tests & profile on physical 4 GB RAM Android hardware locally

## Phase 12 — Release [Release Packaging & Docs Complete — Local Unity AAB Build Pending]
- [x] Unity IL2CPP stripping rules (`unity-client/Assets/_Project/link.xml`) & automated Android ARM64 AAB/APK builder reading env signing credentials (`AndroidReleaseBuildUtility.cs`)
- [x] Production backend server entrypoint (`backend/src/main.ts`), multi-stage container (`backend/Dockerfile`), and PostgreSQL + Redis + Backend stack (`backend/docker-compose.yml`)
- [x] Release documentation & verification reports (`PRIVACY_POLICY.md`, `GOOGLE_PLAY_RELEASE_CHECKLIST.md`, `TESTING_REPORT.md`, `MVP_ACCEPTANCE_CHECKLIST.md`)
- [ ] *Blocked in cloud container:* Local Unity 6 Editor AAB export (`AndroidReleaseBuildUtility.BuildSignedReleaseAab`) & Google Play Console upload
