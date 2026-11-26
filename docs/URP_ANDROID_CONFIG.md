# URP & Android Performance Configuration Strategy

## 1. Hardware Target & Budgets
- **Minimum Baseline:** Android devices with **4 GB RAM**, Android 8.0+ (API 26+), ARM64 (IL2CPP).
- **Texture Compression:** ASTC (`MobileTextureSubtarget.ASTC`).

## 2. Scalable Quality Profiles (`AndroidUrpSetupUtility.cs`)
| Profile | Render Scale | MSAA | Shadow Distance | Cascades | Target FPS |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Low** (`URP_Android_Low`) | `0.70x` | Off (1x) | `25m` | 1 | 30 FPS |
| **Medium** (`URP_Android_Medium`, Default) | `0.85x` | 2x | `35m` | 2 | 30 FPS |
| **High** (`URP_Android_High`) | `1.00x` | 4x | `55m` | 2 | 60 FPS (optional) |

## 3. Rendering & Memory Optimizations
1. **Baked Lighting + Light Probes:** Static architectural geometry in all 14 mansion areas uses baked lightmaps + Light Probes, minimizing real-time shadow casters.
2. **Occlusion Culling & LODs:** Umbra occlusion culling baked per room/corridor; LOD0–LOD2 + GPU instancing on modular mansion props.
3. **Object Pooling & Addressables:** Pre-warmed pools for footprints, evidence markers, and audio emitters; Addressables groups load/unload room props and cosmetics cleanly within 4 GB RAM budgets.
