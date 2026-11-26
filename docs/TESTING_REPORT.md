# Testing Report — THE LAST EVIDENCE

Generated at **Phase 12 (Release)** following strict truthfulness and reproducibility rules.

## 1. Executed & Verified in Cloud Container
| Check | Scope | Result | Notes |
| :--- | :--- | :---: | :--- |
| `npm --prefix backend run typecheck` | TypeScript strict type-checking across `backend/src/` | **Passed** | `tsc --noEmit` exit `0` |
| `npm --prefix backend run build` | Production ESM compilation to `backend/dist/` | **Passed** | `tsc` exit `0` |
| `npm --prefix backend test` (`Vitest`) | `matchmaking.test.ts` (3), `role-assignment.test.ts` (2), `backend-api.test.ts` (5), `security-anticheat.test.ts` (5) | **15/15 Passed** | Covers 6-player matchmaking, role secrecy, Firebase auth, RSA Google Play receipt anti-replay, dedicated server scoring, CORS 403, rate limits |
| `prisma validate` & `prisma generate` | 13 PostgreSQL models (`User`, `PlayerProfile`, `CharacterDef`, `Cosmetic`, `PlayerInventory`, `Match`, `MatchPlayer`, `MatchResult`, `EvidenceAuditEvent`, `Achievement`, `PlayerAchievement`, `Purchase`, `PlayerReport`) | **Passed** | Schema valid & client generated |
| `compile_applet` (Android Gradle wrapper) | Baseline Android module (`com.aistudio.lastevidence.kxmpzq`) | **Passed** | Clean APK build |

## 2. Written & Queued for Local Unity 6 Workstation / Live Infrastructure
Unity 6 Editor, Photon Fusion 2 SDK, PostgreSQL, and Redis daemons are not installed inside the cloud build container; the following suites are implemented and ready to run locally:

- **Unity EditMode Suites (`unity-client/Assets/_Project/Tests/EditMode/`):**
  1. `CharacterLocomotionTests.cs` (walk/run/crouch clearance, jump buffering, coyote time)
  2. `MansionEnvironmentTests.cs` (14 mansion zones, door NavMesh carving, CCTV FOV occlusion, hiding spots)
  3. `MultiplayerLobbyAndSyncTests.cs` (6-player gate, countdown cancel, reconnect ticket TTL, server speed clamp)
  4. `RoleAssignmentAndSecrecyTests.cs` (1 Thief / 5 Detectives distribution & zero packet leakage)
  5. `EvidenceInvestigationTests.cs` (10 evidence categories, proximity gating, duplicate prevention, container search)
  6. `ThiefAbilitiesAndAuditTests.cs` (6 abilities, cooldowns/charges, immutable audit logs)
  7. `ForensicAnalysisAndAccusationTests.cs` (deterministic weighted ranking, consensus team accusation, wrong accusation penalty)
  8. `ExtractionAndScoringTests.cs` (helicopter arrival/boarding/interruption, `+4`/`0`/`+5`/`+3`/`-1 per 10m`/`+20`/`+30` scoring)
  9. `ProgressionAndCustomizationTests.cs` (XP curve, ownership-gated cosmetics, zero-stat check, 25-screen router, solo AI)
- **Unity PlayMode Suite (`unity-client/Assets/_Project/Tests/PlayMode/`):**
  - `SixPlayerEndToEndMatchTests.cs` (end-to-end 6-client lobby -> secret role delivery -> forensic accusation victory, thief escape + disconnect/reconnect, and URP Low/Medium/High quality preset switcher)
- **Live Backend Infrastructure:**
  - Start Postgres + Redis via `docker compose up -d` inside `backend/` and run `npx prisma migrate deploy` before launching `node dist/main.js`.
