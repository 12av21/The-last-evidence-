# Unity 6 Required External SDKs & Packages

The UPM packages in `manifest.json` (`com.unity.render-pipelines.universal`, `com.unity.cinemachine`, `com.unity.inputsystem`, `com.unity.addressables`, `com.unity.test-framework`) resolve automatically when opened in **Unity 6 (6000.0.23f1+)**.

The following SDKs are distributed as `.unitypackage` / tarball archives and must be imported into `unity-client/Assets/` inside the Unity 6 Editor before building multiplayer/Firebase phases:

1. **Photon Fusion 2 (2.0.x Stable)**
   - Source: Photon Engine SDK download (`Photon-Fusion-2.x.unitypackage`).
   - Required for: Dedicated Server authoritative networking, `[Networked]` state replication, RPCs, lag compensation, and 6-player lobby/session management.
   - Configure App ID in `PhotonAppSettings` via local environment / CI secret injection (never commit real App IDs).

2. **Firebase Unity SDK (12.x)**
   - Required modules:
     - `FirebaseAuth.unitypackage` (Firebase Authentication)
     - `FirebaseMessaging.unitypackage` (Firebase Cloud Messaging)
     - `FirebaseCrashlytics.unitypackage` (Firebase Crashlytics)
   - Place `google-services.json` under `unity-client/Assets/Plugins/Android/` (excluded from version control if containing project secrets, or injected in CI).

3. **Android Build Support & OpenJDK / NDK (via Unity Hub)**
   - Ensure Unity 6 **Android Build Support**, **Android SDK & NDK Tools**, and **OpenJDK** modules are installed in Unity Hub.
