# Testing Strategy — THE LAST EVIDENCE

## 1. Test Pyramids & Assemblies
- **Unity EditMode (`TheLastEvidence.Tests.EditMode`):** Pure C# deterministic tests for:
  - ScriptableObject configuration validation (`MatchConfigSO`, `ScoringRulesSO`, `AbilityConfigSO`, `ForensicWeightsSO`).
  - Forensic weighted suspicion scoring determinism (verifying real evidence weights, tampering bonuses, integrity penalties, and zero random suspect selection).
  - Scoring table calculations across Classic Multiplayer, Solo Practice, and Private Room modes (including `-1 per 10 min` and `0` for duplicate clues).
- **Unity PlayMode (`TheLastEvidence.Tests.PlayMode`):**
  - **6-Simulated-Client Multiplayer Tests:** Spawns 1 Dedicated Server instance + 6 client runners; verifies:
    - Public match refuses to start with `< 6` players and starts cleanly at `6/6` ready.
    - Exactly `1 Thief` and `5 Detectives` assigned server-side.
    - **Zero Role Leakage Assertion:** Inspects detective client state, replicated `[Networked]` buffers, and RPC payloads to confirm the thief's `PlayerRef` / role is never transmitted to detective clients.
    - Evidence collection, duplicate rejection, thief destruction + audit trail creation, tampering discovery, forensic ranking, accusation (correct & incorrect penalty), helicopter extraction + detective interruption, and disconnect/reconnection recovery.
- **Backend Tests (`backend/` via Vitest):**
  - Auth middleware rejection of invalid/expired Firebase tokens.
  - Input validation (Zod), rate-limiting, duplicate receipt rejection, and rejection of client-forged scores/purchases.
  - Redis 6-player matchmaking queue & private room code lifecycle tests.

## 2. Android Device & Performance Testing (Phases 11–12)
- Test compiled Android ARM64 IL2CPP builds across 4 GB RAM baseline devices and high-tier devices across aspect ratios (16:9, 19.5:9, 20:9, tablet).
- Verify stable **30 FPS** on `URP_Android_Medium` (4 GB RAM baseline) and **60 FPS** on `URP_Android_High`, monitoring thermal throttling, Addressables memory footprint, and GC allocations.
