# Privacy Policy — The Last Evidence

**Effective Date:** November 26, 2026  
**Application Identifier:** `com.aistudio.lastevidence.kxmpzq`

## 1. Information We Collect
- **Authentication Data:** Firebase User ID (`firebaseUid`), email address (when signing in via email or Google Sign-In), and display name.
- **Gameplay & Progression Records:** Level, XP, virtual coin balance, owned cosmetic item IDs, match outcomes, match scores, and post-match evidence audit summaries.
- **Moderation & Safety:** Player-submitted abuse/cheating reports (`reason`, optional `details`, match reference).
- **Purchases:** Google Play purchase tokens and product IDs stored strictly for server-side receipt verification and anti-replay validation.
- **Voice Chat (Optional):** Proximity voice audio is streamed ephemerally during live multiplayer sessions and is never persisted on disk by our servers; players can mute or disable proximity voice in Settings at any time.

## 2. How We Use Data
- Authenticate accounts, synchronize cosmetic inventories, maintain leaderboards, and prevent cheating or duplicate purchase redemptions.
- We do **not** sell personal data or collect broad device file storage permissions.

## 3. Data Retention & Self-Service Account Deletion
- Players may permanently delete their account and associated progression, inventory, match history links, and achievement records inside the app or via `DELETE /api/v1/account/me` (authenticated with a valid Firebase ID token).
- Receipt tokens and moderation logs may be retained only as required for anti-fraud auditing and legal compliance.
