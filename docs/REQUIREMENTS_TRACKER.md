# Requirements Tracker — THE LAST EVIDENCE

See `docs/DEVELOPMENT_ROADMAP.md` for full phase breakdowns.

## Phase 0 — Foundation [Completed]
- [x] Inspect system & repository environment
- [x] Unity 6 project foundation & package manifest (`URP 17.0.3`, `Cinemachine 3.1.2`, `Input System 1.11.2`, `Addressables 2.2.2`, `AI Navigation 2.0.5`, `TextMeshPro 3.0.9`, `Test Framework 1.4.5`)
- [x] Android URP 3-tier setup (`Low`, `Medium`, `High`) + IL2CPP/ARM64/ASTC PlayerSettings script
- [x] Modular `.asmdef` folder hierarchy (`Core`, `Networking`, `Gameplay`, `UI`, `Editor`, `Tests.EditMode`, `Tests.PlayMode`)
- [x] Node.js + TypeScript + Express + Prisma (`12+` tables) + Redis backend scaffold
- [x] Git configuration & Phase 0 milestone commits
- [x] Documentation (`GDD.md`, `ARCHITECTURE.md`, `DEVELOPMENT_ROADMAP.md`, `TESTING_STRATEGY.md`, `MULTIPLAYER_STRATEGY.md`, `URP_ANDROID_CONFIG.md`, `PHASE_0_REPORT.md`)

## Pending Phases (Awaiting Approval)
- [x] Phase 1 – Character (code & EditMode tests complete; local Unity 6 compile/test pending)
- [x] Phase 2 – Environment (code & EditMode tests complete; local Unity 6 NavMesh/scene build pending)
- [x] Phase 3 – Multiplayer (authoritative 6-player lobby, Fusion 2 adapters, backend matchmaking API & Vitest suite verified; local Fusion SDK import pending)
- [x] Phase 4 – Roles (cryptographic 1v5 role assignment, private Role Reveal/Detective/Thief UI & secrecy Vitest verified; local Unity runner pending)
- [x] Phase 5 – Investigation (10 evidence types, server registry, forensic scanner, inventory UI & EditMode tests complete; local Unity runner pending)
- [x] Phase 6 – Thief (6 cooldown/charge-limited abilities, immutable audit events, tampering traces & EditMode tests complete; local Unity runner pending)
- [x] Phase 7 – Forensics (3D lab machine, weighted analysis, suspect ranking, consensus accusation & EditMode tests complete; local Unity runner pending)
- [x] Phase 8 – Extraction (helicopter extraction, detective interruption, mode scoring engine, results UI & EditMode tests complete; local Unity runner pending)
- [x] Phase 9 – Progression (XP/level curve, coins, modular Male/Female cosmetics, luxury vehicles/helicopter skins, 25-screen router, solo AI, audio manager & EditMode tests complete; local Unity runner pending)
- [x] Phase 10 – Backend (Firebase Auth middleware, Prisma/in-memory repository store, Redis leaderboard cache, authoritative match & audit persistence, Google Play anti-replay receipt verification, reports, account deletion, rate limiting & `10/10` Vitest tests verified; live Postgres/Redis instance pending)
- [x] Phase 11 – Quality (6-client PlayMode simulation tests, runtime URP Low/Medium/High preset switcher & `15/15` Vitest security/anti-cheat suite verified; local Unity runner & 4 GB RAM hardware profiling pending)
- [x] Phase 12 – Release (Unity `link.xml`, ARM64 IL2CPP AAB/APK release builder, backend Dockerfile/Compose, Privacy Policy, Google Play Checklist, Testing Report & MVP Acceptance Checklist complete; local Unity AAB build pending)
