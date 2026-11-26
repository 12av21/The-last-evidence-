# THE LAST EVIDENCE

A 6-player semi-realistic 3D Android multiplayer detective vs. secret thief social deduction game (**5 Detectives vs. 1 Hidden Thief**) set inside **Billionaire Mansion**.

---

## 1. Core Gameplay Overview

- **Players & Roles:** 6 players per match (5 Detectives vs. 1 Secret Thief). Roles are assigned server-side using cryptographic RNG and sent exclusively to each owner via private packets so Detective clients never receive Thief identity data.
- **Default Match Timer:** 25 minutes (configurable for Private Rooms).
- **Billionaire Mansion (14 Zones):** Main Hall, Grand Staircase, Gallery Corridor, Living Room, Dining Hall, Kitchen, Library, Office, Safe Vault, Master Bedroom, Security Room, Garage, Garden Courtyard, and Roof Helipad.
- **10 Evidence Categories:** Fingerprints, Footprints, Security Logs, Broken Glass, Dropped Item, DNA Traces, Hair Fibers, Access Keycard History, Safe Tampering Marks, and Stolen Artifact Traces.
- **6 Thief Abilities (Server-Validated Cooldowns & Charges):** Evidence Destruction, CCTV Sabotage, Noise Distraction, Evidence Contamination, Silent Movement, and Emergency Escape Gadget. Every tamper/destruction action records an immutable server `EvidenceAuditEvent`.
- **Forensic Analysis & Consensus Accusation:** Detectives submit clues to the 3D Forensic Laboratory Machine, which calculates deterministic weighted suspect rankings. Detectives coordinate a consensus vote (`60%` active detectives) to unmask the Thief—or suffer score/time penalties on wrong accusations.
- **Helicopter Extraction:** After meeting Thief sabotage objectives, the Thief can call the Roof Helipad extraction helicopter, wait out the inbound timer, and channel boarding (which nearby Detectives can interrupt).
- **Authoritative Mode Scoring:** `+4` valid clue, `0` duplicate clue, `+5` tampering discovery, `+3` evidence destruction, `-1` per 10 minutes elapsed, `+20` correct accusation bonus, `+30` Thief escape/timeout bonus.
- **Modes & Progression:** Classic Multiplayer, Solo Practice (NavMesh AI Detectives & Thief), Private Rooms (6-char room code + friend invites), XP/level curve, coins, purely cosmetic Male/Female modular outfits, luxury vehicles, helicopter skins, achievements, and leaderboards.

---

## 2. Repository Layout

```text
.
├── unity-client/                 # Unity 6 (6000.0.23f1) C# 3D game client & dedicated server code
│   ├── Assets/_Project/
│   │   ├── Core/                 # Acyclic contracts, deterministic math, ScriptableObject configs
│   │   ├── Networking/           # Server authority services, Fusion 2 adapters, simulated transport
│   │   ├── Gameplay/             # Character, camera, mansion interactables, forensics, AI, audio, URP tiers
│   │   ├── UI/                   # 25-screen router & HUD/menu controllers
│   │   ├── Editor/               # URP setup, Character/Mansion builders, ARM64 AAB release builder
│   │   ├── Tests/EditMode/       # 9 NUnit deterministic EditMode test suites
│   │   ├── Tests/PlayMode/       # 6-client E2E PlayMode simulation & URP quality switcher tests
│   │   └── link.xml              # IL2CPP managed code stripping preservation rules
│   └── Packages/                 # UPM manifest.json & external SDK import guide
├── backend/                      # Node.js v22 + TypeScript + Express + Prisma + Redis meta-backend
│   ├── prisma/schema.prisma      # 13 PostgreSQL models (Users, Profiles, Cosmetics, Matches, Audit, IAP, Reports)
│   ├── src/
│   │   ├── config/               # Zod environment configuration
│   │   ├── infra/                # Prisma/In-memory stores, Redis leaderboard cache, Pino logger, errors
│   │   └── modules/              # Auth, Matchmaking, Matches, Profiles, Inventory, Purchases, Reports, Account
│   ├── tests/                    # Vitest API, role-secrecy, matchmaking & security test suites
│   ├── Dockerfile                # Multi-stage production container build
│   └── docker-compose.yml        # PostgreSQL 16 + Redis 7 + Backend production stack
├── app/                          # Android Kotlin/Compose companion wrapper & live backend probe
└── docs/                         # GDD, Architecture, Roadmap, Testing Report, Privacy & Play Checklist
```

---

## 3. Prerequisites

- **Unity 6 Client:** Unity `6000.0.23f1` with **Android Build Support**, **IL2CPP**, **Android SDK & NDK**, and **OpenJDK** installed via Unity Hub.
- **Backend Server:** Node.js `22+`, npm `10+`, and **Docker + Docker Compose** (or local PostgreSQL `16` and Redis `7`).
- **External Unity SDKs (Imported Locally):**
  - Photon Fusion 2 (`2.0.x`)
  - Firebase Unity SDK (`12.x`: `FirebaseAuth`, `FirebaseMessaging`, `FirebaseCrashlytics`)

---

## 4. Backend Setup & Running (`backend/`)

### 4.1 Environment Variables
Copy `backend/.env.example` to `backend/.env` and configure your secrets (never commit real keys):

| Variable | Description |
| :--- | :--- |
| `PORT` | HTTP server port (default `8080`; use `4000` if running alongside another service on `8080`) |
| `NODE_ENV` | `development`, `test`, or `production` |
| `CORS_ORIGINS` | Comma-separated origin allowlist for browser clients |
| `DATABASE_URL` | PostgreSQL connection string for Prisma |
| `REDIS_URL` | Redis connection string for leaderboard sorted sets |
| `FIREBASE_PROJECT_ID` | Firebase project ID for verifying player ID tokens |
| `GOOGLE_APPLICATION_CREDENTIALS` | Path to Firebase Admin service account JSON |
| `DEDICATED_SERVER_API_KEY` | Shared secret (`>= 16` chars) authenticating Photon Fusion dedicated server match submissions |
| `GOOGLE_PLAY_PACKAGE_NAME` | Android application ID (`com.aistudio.lastevidence.kxmpzq`) |
| `GOOGLE_PLAY_PUBLIC_KEY` | RSA public key (PEM) for Google Play receipt signature verification |

### 4.2 Run Locally (Development / In-Memory Fallback or DB)
```bash
npm --prefix backend install
npm --prefix backend run prisma:generate
npm --prefix backend run typecheck
npm --prefix backend run build
npm --prefix backend test
PORT=4000 npm --prefix backend start
```

### 4.3 Run Production Stack with Docker Compose (PostgreSQL + Redis + API)
```bash
# Set POSTGRES_PASSWORD and populate backend/.env first
docker compose -f backend/docker-compose.yml up -d --build
# Run Prisma schema migrations against Postgres:
npx --prefix backend prisma migrate deploy --schema=backend/prisma/schema.prisma
```

### 4.4 Key API Endpoints
| Method & Path | Auth | Purpose |
| :--- | :--- | :--- |
| `GET /health` | Public | Liveness & active phase status |
| `GET /api/v1/inventory/catalog` | Public | Character models & cosmetic catalog |
| `GET /api/v1/leaderboards/global` | Public | Top players (Redis sorted sets + DB fallback) |
| `POST /api/v1/matchmaking/*` | Public/Lobby | Quick Match (`6/6`), Private Rooms (6-char code), Friend Invites, Reconnect tickets |
| `GET / PATCH /api/v1/profiles/me` | Firebase Bearer | Player profile stats, XP, level, coins, equipped character |
| `POST /api/v1/inventory/purchase` | Firebase Bearer | Server-validated coin purchase of cosmetics |
| `PUT /api/v1/inventory/equip` | Firebase Bearer | Ownership-gated cosmetic slot equip |
| `POST /api/v1/matches/record` | Dedicated Server Key | Authoritative match scoring, XP/coins, achievements & evidence audit persistence |
| `GET /api/v1/matches/history` | Firebase Bearer | Caller's past matches & personal breakdowns |
| `GET /api/v1/matches/:matchId/audit` | Firebase Bearer | Post-match evidence audit log (participants only, sealed while active) |
| `POST /api/v1/purchases/verify-google-play` | Firebase Bearer | RSA-verified Google Play coin purchase with receipt anti-replay |
| `GET /api/v1/achievements/me` | Firebase Bearer | Achievement definitions & player unlock progress |
| `POST /api/v1/reports` | Firebase Bearer | Submit moderation/cheat report (blocks self-reporting) |
| `GET / DELETE /api/v1/account/me` | Firebase Bearer | Account metadata & self-service cascading deletion |

---

## 5. Unity 6 Client Setup (`unity-client/`)

Unity 6 is not installed in headless cloud containers, so run these steps on your local Unity 6 workstation:

1. Open `unity-client/` in **Unity Hub** using **Unity `6000.0.23f1`**. Wait for UPM packages (`URP 17`, `Cinemachine 3`, `Input System`, `Addressables`, `AI Navigation`, `TextMeshPro`, `Test Framework`) to resolve.
2. Import **Photon Fusion 2** (`Photon-Fusion-2.x.unitypackage`) and add `PHOTON_FUSION_2` under **Project Settings -> Player -> Android -> Scripting Define Symbols** to activate `FusionDedicatedNetworkAdapter`, `FusionPlayerSyncBehaviour`, and `FusionPrivateRoleChannel`.
3. Import **Firebase Unity SDK** (`FirebaseAuth`, `FirebaseMessaging`, `FirebaseCrashlytics`) and place your `google-services.json` in `unity-client/Assets/Plugins/Android/`.
4. Run the automated Editor setup utilities in order from the top menu bar:
   - `TheLastEvidence -> Phase 0 -> Configure Android URP & Project Settings` (creates `URP_Android_Low`, `URP_Android_Medium`, `URP_Android_High` & sets IL2CPP/ARM64/ASTC/API 26+)
   - `TheLastEvidence -> Phase 1 -> Create Configs, Animator & Sandbox Scene`
   - `TheLastEvidence -> Phase 2 -> Build Billionaire Mansion Map & NavMesh`
   - `TheLastEvidence -> Phase 2 -> Validate Mansion Zones & Navigation`
5. **Run Unity Test Suites:** Open **Window -> General -> Test Runner** and run all **EditMode** (9 test fixtures) and **PlayMode** (`SixPlayerEndToEndMatchTests`) suites.
6. **Build Signed Release `.aab` / `.apk`:** Export these environment variables before launching Unity or CI:
   ```bash
   export ANDROID_KEYSTORE_PATH=/path/to/upload.jks
   export ANDROID_KEYSTORE_PASS=your_keystore_password
   export ANDROID_KEYALIAS_NAME=upload
   export ANDROID_KEYALIAS_PASS=your_key_password
   ```
   Then select `TheLastEvidence -> Phase 12 -> Build Signed Release AAB (Google Play)` (or `Build Verification APK (ARM64 IL2CPP)`). Outputs are written to `unity-client/Builds/Android/`.

---

## 6. Android Companion App (`app/`)

The baseline Gradle Android module (`com.aistudio.lastevidence.kxmpzq`) compiles in Android Studio / AI Studio (`gradle assembleDebug`) and runs a diagnostic companion UI in `MainActivity.kt` that probes the local backend (`http://10.0.2.2:4000/health`, `/api/v1/inventory/catalog`, and `/api/v1/matchmaking/quick-match`), summarizes the 14 Billionaire Mansion zones, and shows Unity 6 export setup info.

---

## 7. Verification Status & Documentation

- **Verified in Cloud Container:**
  - `npm --prefix backend run typecheck` (`tsc --noEmit`) — **Passed**
  - `npm --prefix backend run build` (`tsc`) — **Passed**
  - `npm --prefix backend test` (Vitest: `matchmaking`, `role-assignment`, `backend-api`, `security-anticheat`) — **15/15 Passed**
  - `prisma validate` & `prisma generate` — **Passed**
  - Android Gradle build (`assembleDebug`) — **Passed**
- **Pending Local Workstation / Live DB Execution:**
  - Unity 6 C# compilation, scene/NavMesh generation, EditMode/PlayMode Test Runner, and ARM64 `.aab` export (`Unity 6` required).
  - `prisma migrate deploy` against live PostgreSQL & Redis servers.

### Further Reading (`docs/`)
- [`docs/GDD.md`](docs/GDD.md) — Game design specification
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — Modular assembly & authority architecture
- [`docs/MULTIPLAYER_STRATEGY.md`](docs/MULTIPLAYER_STRATEGY.md) — Photon Fusion 2 dedicated server & zero-leakage protocol
- [`docs/URP_ANDROID_CONFIG.md`](docs/URP_ANDROID_CONFIG.md) — 4 GB RAM Android optimization & URP quality tiers
- [`docs/DEVELOPMENT_ROADMAP.md`](docs/DEVELOPMENT_ROADMAP.md) — Phase 0–12 implementation tracker
- [`docs/TESTING_REPORT.md`](docs/TESTING_REPORT.md) — Container-verified checks & queued Unity tests
- [`docs/MVP_ACCEPTANCE_CHECKLIST.md`](docs/MVP_ACCEPTANCE_CHECKLIST.md) — Feature completeness matrix
- [`docs/GOOGLE_PLAY_RELEASE_CHECKLIST.md`](docs/GOOGLE_PLAY_RELEASE_CHECKLIST.md) — Play Store compliance & signing guide
- [`docs/PRIVACY_POLICY.md`](docs/PRIVACY_POLICY.md) — Data handling & account deletion policy
