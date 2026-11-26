# Google Play Release & Store Checklist — The Last Evidence

## 1. Store Listing & Policy Compliance
- **App Title:** `The Last Evidence` (17 characters — within 30-character Play Store limit; no emojis, ALL CAPS, or promotional buzzwords).
- **Category:** Game -> Role Playing / Strategy (Multiplayer Social Deduction).
- **Short Description:** *Investigate Billionaire Mansion, analyze forensic clues, and unmask the hidden Thief before extraction.*
- **Content Rating & Safety:** Target Teen+ / 12+ (stylized detective investigation, no graphic violence; online multiplayer interaction & proximity voice opt-out).
- **Permissions Audit:** Only `INTERNET` / `ACCESS_NETWORK_STATE` (plus optional `RECORD_AUDIO` requested explicitly at runtime only if proximity voice is enabled). Zero broad storage (`READ_EXTERNAL_STORAGE`, `READ_MEDIA_*`) permissions.

## 2. Build & Signing Configuration (Unity 6 Workstation)
1. Open `/unity-client/` in **Unity 6 (`6000.0.23f1`)** with Android Build Support + IL2CPP + OpenJDK/SDK installed.
2. Import Photon Fusion 2 SDK (`GameMode.Server` + `PHOTON_FUSION_2` scripting define) and Firebase Unity SDK (`Auth`).
3. Run `TheLastEvidence -> Phase 0 -> Configure Android URP & Project Settings`.
4. Run `TheLastEvidence -> Phase 1 -> Build Phase 1 Character Animator & Demo Prefab` and `TheLastEvidence -> Phase 2 -> Build Billionaire Mansion Scene & Bake NavMesh`.
5. Export signing environment variables (never store secrets in code):
   - `ANDROID_KEYSTORE_PATH`
   - `ANDROID_KEYSTORE_PASS`
   - `ANDROID_KEYALIAS_NAME`
   - `ANDROID_KEYALIAS_PASS`
6. Run `TheLastEvidence -> Phase 12 -> Build Signed Release AAB (Google Play)` to emit an **ARM64 IL2CPP `.aab`** with ASTC texture compression and `link.xml` code preservation.

## 3. Data Safety Form Mapping
- **Account Info (Firebase UID, Email):** Collected, encrypted in transit (HTTPS/TLS), required for account functionality, supports in-app & API self-service deletion (`DELETE /api/v1/account/me`).
- **App Activity & Game Stats:** Collected for leaderboards, achievements, and anti-cheat validation.
- **Purchase History:** Collected strictly for Google Play Billing verification & fraud/replay prevention.
