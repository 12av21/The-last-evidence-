# Game Design Document (GDD) — THE LAST EVIDENCE

## 1. High Concept
**THE LAST EVIDENCE** is a semi-realistic 3D, third-person Android multiplayer detective vs. thief social deduction game for **6 players** (`5 Detectives` vs `1 Secret Thief`), with a **25-minute default match duration** (20–30 min target) set inside **Billionaire Mansion**.

Five detectives investigate rooms, recover clues, detect tampering, and feed physical/digital evidence into a 3D Forensic Analysis Machine inside the laboratory to rank suspects and execute one coordinated team accusation before the hidden thief completes escape preparations and boards an extraction helicopter.

## 2. Core Match Loop & Modes
### Game Modes
1. **Classic Online Multiplayer:** 6 real players (5 Detectives, 1 Thief) on a Dedicated Authoritative Server. Match starts only when 6/6 players are ready and connected.
2. **Solo Practice:** 1 human player + 5 NavMesh-driven AI characters (AI detectives/suspects and an AI thief with difficulty presets), preserving `+4` valid clue and `-1 per 10 min` scoring rules.
3. **Private Room:** Room-code / friend-invite matches with configurable timers and rule presets, still validated server-side.

### Roles & Secrecy
- All 6 characters share identical detective silhouettes and modular customization visibility.
- Role assignment occurs strictly server-side; detective clients never receive the thief's identity until match end.

## 3. Detective Investigation System
### 10 Evidence Categories
1. Fingerprints
2. Footprints
3. CCTV recordings
4. Broken objects
5. Blood traces
6. Missing valuables
7. Access logs
8. Tool marks
9. Suspicious room activity
10. Evidence tampering indicators

Each evidence item tracks: `UniqueId`, `Category`, `LocationZone`, `DiscoveryStatus`, `IntegrityStatus`, `ReliabilityValue`, `DiscoveryTimestamp`, `AssociatedEventId`, and `SubmissionStatus`.

## 4. Hidden Thief System
### 6 Configurable Thief Abilities
1. **Evidence Destruction** (limited charges, cooldown, leaves server-side `EvidenceAuditEvent` and tampering trace)
2. **CCTV Sabotage** (temporarily blinds/disables zone cameras)
3. **Noise Distraction** (triggers false audio/alert lure in distant zone)
4. **Evidence Contamination** (lowers integrity/reliability of clues)
5. **Silent Movement** (suppresses footstep audio & footprint generation for limited duration)
6. **Emergency Escape Gadget** (brief mobility/evasion burst)

## 5. 3D Forensic Evidence Analysis Machine & Accusation
Located in the **Forensic Laboratory**. Accepts server-validated evidence submissions, checks integrity, runs a deterministic weighted suspicion algorithm:
- Verified fingerprint association: `+30`
- Verified restricted CCTV activity: `+25`
- Footprint association: `+15`
- Confirmed evidence tampering: `+20`
- Verified innocent alibi/explanation: reduces suspicion
- Compromised evidence: lowers confidence weight

Scores normalize into a ranked suspect list with supporting evidence logs (preserving uncertainty). Detectives coordinate **one final team accusation** in Classic mode:
- **Correct:** Instant Detective Victory, thief revealed, `+20` points.
- **Incorrect:** Configurable team penalty; match continues and thief proceeds toward extraction.

## 6. Helicopter Extraction
1. Thief completes secret escape objectives -> **Helicopter Landing Zone** unlocks.
2. Extraction timer starts; **Extraction Alert** broadcasts to all 6 players.
3. Thief navigates to Landing Zone while remaining vulnerable; detectives can intercept and interrupt boarding.
4. Thief completes boarding interaction within server-validated distance & timing -> Escape cinematic + Thief Victory (`+30` points).

## 7. Scoring Rules (Server-Validated, Configurable via `ScoringRulesSO`)
| Action | Default Points |
| :--- | :---: |
| Valid clue discovered | `+4` |
| Every 10 minutes elapsed | `-1` |
| Correct accusation | `+20` |
| Successful thief escape | `+30` |
| Successful evidence destruction | `+3` |
| Detect evidence tampering | `+5` |
| Duplicate clue submission | `0` |

## 8. Map: Billionaire Mansion (14 Required Areas)
1. Main entrance  2. Luxury living room  3. Master bedroom  4. Guest bedrooms  5. Kitchen  6. Dining room  7. Office  8. Security room  9. Forensic laboratory  10. Garage  11. Garden  12. Swimming pool  13. Underground vault  14. Helicopter landing zone.
Future map architecture supports: Luxury Hotel, Private Island, Art Museum, Casino.

## 9. Customization, Controls & 25 UI Screens
- **Modular Cosmetics (Zero Pay-to-Win):** Male/female rigs, hairstyles, formal suits, casual/luxury outfits, shoes, watches, glasses, chains, backpacks, hats, emotes, plus scalable collection categories (sports cars, SUVs, motorcycles, helicopter skins, character skins).
- **Mobile HUD:** Customizable virtual joystick, camera drag, Run, Crouch, Jump, Interact, Evidence Collect, Gadget buttons, Mini-map, Match Timer, Objective Indicator, Player Status, Proximity Voice Chat toggle, Safe Area & sensitivity controls.
- **25 Required UI Screens:** Splash, Login, Registration, Main Menu, Player Profile, Character Selection, Character Customization, Inventory, Game Mode Selection, Matchmaking, Multiplayer Lobby, Role Reveal, Loading Screen, In-Game HUD, Evidence Inventory, Forensic Machine, Suspect Ranking, Final Accusation, Extraction Alert, Match Result, Leaderboard, Achievement Screen, Settings, Friends, Private Room.
