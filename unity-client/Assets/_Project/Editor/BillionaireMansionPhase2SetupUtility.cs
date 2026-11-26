#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;
using TheLastEvidence.Core.Math;
using TheLastEvidence.Gameplay.Environment;

namespace TheLastEvidence.Editor
{
    /// <summary>
    /// Phase 2 Unity Editor utility: generates the MapDefinition & 14 MansionZoneSO assets,
    /// builds the modular 3D BillionaireMansion.unity scene with doors, CCTV, searchable props,
    /// hiding spots, hidden passage, LODs, baked-ready lighting, and NavMeshSurface.
    /// </summary>
    public static class BillionaireMansionPhase2SetupUtility
    {
        private const string ZonesDir = "Assets/_Project/Core/ScriptableObjects/Assets/Zones";
        private const string MapAssetPath = "Assets/_Project/Core/ScriptableObjects/Assets/MapDefinition_BillionaireMansion.asset";
        private const string ScenePath = "Assets/_Project/Scenes/BillionaireMansion.unity";

        private struct ZoneLayoutSpec
        {
            public MansionZoneId Id;
            public string Name;
            public Vector3 Center;
            public Vector3 Size;
            public bool Indoor;
            public bool Restricted;
            public Color Tint;
        }

        private static readonly ZoneLayoutSpec[] MansionSpecs =
        {
            new ZoneLayoutSpec { Id = MansionZoneId.MainEntrance, Name = "Main Entrance", Center = new Vector3(0f, 0f, -14f), Size = new Vector3(10f, 4f, 8f), Indoor = true, Restricted = false, Tint = new Color(0.95f, 0.88f, 0.72f) },
            new ZoneLayoutSpec { Id = MansionZoneId.LuxuryLivingRoom, Name = "Luxury Living Room", Center = new Vector3(0f, 0f, -2f), Size = new Vector3(14f, 4f, 12f), Indoor = true, Restricted = false, Tint = new Color(1.0f, 0.90f, 0.75f) },
            new ZoneLayoutSpec { Id = MansionZoneId.DiningRoom, Name = "Dining Room", Center = new Vector3(-13f, 0f, -2f), Size = new Vector3(10f, 4f, 10f), Indoor = true, Restricted = false, Tint = new Color(0.98f, 0.86f, 0.70f) },
            new ZoneLayoutSpec { Id = MansionZoneId.Kitchen, Name = "Kitchen", Center = new Vector3(-13f, 0f, 10f), Size = new Vector3(10f, 4f, 10f), Indoor = true, Restricted = false, Tint = new Color(0.95f, 0.97f, 1.0f) },
            new ZoneLayoutSpec { Id = MansionZoneId.SecurityRoom, Name = "Security Room", Center = new Vector3(13f, 0f, -6f), Size = new Vector3(9f, 4f, 8f), Indoor = true, Restricted = true, Tint = new Color(0.75f, 0.88f, 1.0f) },
            new ZoneLayoutSpec { Id = MansionZoneId.ForensicLaboratory, Name = "Forensic Laboratory", Center = new Vector3(13f, 0f, 6f), Size = new Vector3(10f, 4f, 10f), Indoor = true, Restricted = false, Tint = new Color(0.82f, 0.96f, 1.0f) },
            new ZoneLayoutSpec { Id = MansionZoneId.Garage, Name = "Garage", Center = new Vector3(24f, 0f, -10f), Size = new Vector3(12f, 4f, 12f), Indoor = true, Restricted = false, Tint = new Color(0.85f, 0.87f, 0.90f) },
            new ZoneLayoutSpec { Id = MansionZoneId.Garden, Name = "Garden", Center = new Vector3(-26f, 0f, 4f), Size = new Vector3(14f, 4f, 22f), Indoor = false, Restricted = false, Tint = new Color(0.70f, 0.84f, 0.95f) },
            new ZoneLayoutSpec { Id = MansionZoneId.SwimmingPool, Name = "Swimming Pool", Center = new Vector3(0f, 0f, 18f), Size = new Vector3(18f, 4f, 14f), Indoor = false, Restricted = false, Tint = new Color(0.65f, 0.90f, 1.0f) },
            new ZoneLayoutSpec { Id = MansionZoneId.HelicopterLandingZone, Name = "Helicopter Landing Zone", Center = new Vector3(24f, 0f, 18f), Size = new Vector3(16f, 4f, 16f), Indoor = false, Restricted = true, Tint = new Color(0.75f, 0.82f, 0.92f) },
            new ZoneLayoutSpec { Id = MansionZoneId.MasterBedroom, Name = "Master Bedroom", Center = new Vector3(-8f, 4.5f, -2f), Size = new Vector3(12f, 4f, 10f), Indoor = true, Restricted = false, Tint = new Color(0.95f, 0.82f, 0.78f) },
            new ZoneLayoutSpec { Id = MansionZoneId.GuestBedrooms, Name = "Guest Bedrooms", Center = new Vector3(8f, 4.5f, -2f), Size = new Vector3(12f, 4f, 10f), Indoor = true, Restricted = false, Tint = new Color(0.92f, 0.85f, 0.78f) },
            new ZoneLayoutSpec { Id = MansionZoneId.Office, Name = "Office", Center = new Vector3(0f, 4.5f, 8f), Size = new Vector3(12f, 4f, 8f), Indoor = true, Restricted = true, Tint = new Color(0.95f, 0.85f, 0.65f) },
            new ZoneLayoutSpec { Id = MansionZoneId.UndergroundVault, Name = "Underground Vault", Center = new Vector3(0f, -4.5f, 4f), Size = new Vector3(14f, 4f, 12f), Indoor = true, Restricted = true, Tint = new Color(0.65f, 0.75f, 0.88f) }
        };

        [MenuItem("TheLastEvidence/Phase 2/Build Billionaire Mansion Map & NavMesh")]
        public static void BuildMansionMap()
        {
            EnsureDir(ZonesDir);
            EnsureDir("Assets/_Project/Scenes");

            MapDefinitionSO mapDef = CreateMapDefinitionAndZones();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var root = new GameObject("BillionaireMansion_Root");
            var zonesRoot = new GameObject("Zones");
            zonesRoot.transform.SetParent(root.transform);

            var navRoot = new GameObject("NavMeshRoot");
            navRoot.transform.SetParent(root.transform);

            for (int i = 0; i < MansionSpecs.Length; i++)
            {
                ZoneLayoutSpec spec = MansionSpecs[i];
                MansionZoneSO zoneSo = mapDef.zones.Find(z => z != null && z.zoneId == spec.Id);
                CreateZoneModule(zonesRoot.transform, navRoot.transform, spec, zoneSo);
            }

            CreateConnectingRamps(navRoot.transform);
            CreateInteractivePropsAndLandmarks(root.transform);

            var navSurface = navRoot.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.Children;
            navSurface.BuildNavMesh();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase 2] Built BillionaireMansion.unity with all 14 zones, props, doors, CCTV, and baked NavMesh.");
        }

        [MenuItem("TheLastEvidence/Phase 2/Validate Mansion Zones & Navigation")]
        public static void ValidateMansionScene()
        {
            MansionZoneVolume[] volumes = Object.FindObjectsByType<MansionZoneVolume>(FindObjectsSortMode.None);
            var present = new List<MansionZoneId>();
            for (int i = 0; i < volumes.Length; i++)
            {
                present.Add(volumes[i].ZoneId);
            }

            bool hasAll14 = EnvironmentMath.HasAllRequiredMansionZones(present);
            EvidenceSpawnPoint[] spawns = Object.FindObjectsByType<EvidenceSpawnPoint>(FindObjectsSortMode.None);
            int navValidSpawns = 0;
            for (int i = 0; i < spawns.Length; i++)
            {
                if (NavMesh.SamplePosition(spawns[i].transform.position, out _, 2.5f, NavMesh.AllAreas))
                {
                    navValidSpawns++;
                }
            }

            Debug.Log($"[Phase 2 Validation] All 14 zones present: {hasAll14} ({present.Count}/14) | NavMesh-reachable EvidenceSpawns: {navValidSpawns}/{spawns.Length}");
        }

        private static MapDefinitionSO CreateMapDefinitionAndZones()
        {
            MapDefinitionSO map = AssetDatabase.LoadAssetAtPath<MapDefinitionSO>(MapAssetPath);
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<MapDefinitionSO>();
                AssetDatabase.CreateAsset(map, MapAssetPath);
            }

            map.mapId = MapId.BillionaireMansion;
            map.displayName = "Billionaire Mansion";
            map.sceneAddressKey = "Scenes/BillionaireMansion";
            map.maxPlayers = 6;
            map.defaultMatchDurationMinutes = 25f;
            map.zones.Clear();

            for (int i = 0; i < MansionSpecs.Length; i++)
            {
                ZoneLayoutSpec spec = MansionSpecs[i];
                string zonePath = $"{ZonesDir}/Zone_{spec.Id}.asset";
                MansionZoneSO zone = AssetDatabase.LoadAssetAtPath<MansionZoneSO>(zonePath);
                if (zone == null)
                {
                    zone = ScriptableObject.CreateInstance<MansionZoneSO>();
                    AssetDatabase.CreateAsset(zone, zonePath);
                }

                zone.zoneId = spec.Id;
                zone.displayName = spec.Name;
                zone.isIndoor = spec.Indoor;
                zone.isRestrictedAccess = spec.Restricted;
                zone.ambientTint = spec.Tint;
                zone.ambientAudioCueId = spec.Indoor ? "amb_mansion_interior" : "amb_mansion_exterior";
                EditorUtility.SetDirty(zone);
                map.zones.Add(zone);
            }

            EditorUtility.SetDirty(map);
            return map;
        }

        private static void CreateZoneModule(
            Transform zonesParent,
            Transform navParent,
            ZoneLayoutSpec spec,
            MansionZoneSO zoneSo)
        {
            var zoneObj = new GameObject($"Zone_{spec.Id}");
            zoneObj.transform.SetParent(zonesParent, false);
            zoneObj.transform.position = spec.Center;

            var collider = zoneObj.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = spec.Size;

            var volume = zoneObj.AddComponent<MansionZoneVolume>();
            volume.Configure(spec.Id, spec.Name, zoneSo);

            // Walkable floor slab with static flag + LOD placeholder
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = $"Floor_{spec.Id}";
            floor.transform.SetParent(navParent, false);
            floor.transform.position = spec.Center - new Vector3(0f, 0.25f, 0f);
            floor.transform.localScale = new Vector3(spec.Size.x, 0.5f, spec.Size.z);
            GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic);

            // Evidence Spawn Point inside each zone
            var spawnObj = new GameObject($"EvidenceSpawn_{spec.Id}");
            spawnObj.transform.SetParent(zoneObj.transform, false);
            spawnObj.transform.localPosition = new Vector3(1.5f, 0.5f, 0f);
            var spawn = spawnObj.AddComponent<EvidenceSpawnPoint>();
            spawn.Configure(
                $"spawn_{spec.Id}",
                spec.Id,
                insideContainer: false,
                EvidenceCategory.Fingerprints,
                EvidenceCategory.Footprints,
                EvidenceCategory.BrokenObjects);

            // CCTV mount for indoor/restricted rooms
            if (spec.Id != MansionZoneId.Garden && spec.Id != MansionZoneId.SwimmingPool)
            {
                CreateCctvMount(zoneObj.transform, spec);
            }
        }

        private static void CreateCctvMount(Transform zoneParent, ZoneLayoutSpec spec)
        {
            var camRoot = new GameObject($"CCTV_{spec.Id}");
            camRoot.transform.SetParent(zoneParent, false);
            camRoot.transform.localPosition = new Vector3(-spec.Size.x * 0.4f, 3.2f, -spec.Size.z * 0.4f);
            camRoot.transform.LookAt(zoneParent.position + Vector3.up * 1.0f);

            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.transform.SetParent(camRoot.transform, false);
            housing.transform.localScale = new Vector3(0.28f, 0.22f, 0.45f);
            Object.DestroyImmediate(housing.GetComponent<Collider>());

            var cctv = camRoot.AddComponent<SecurityCameraNode>();
            cctv.Configure($"cctv_{spec.Id}", spec.Id, 14f);
        }

        private static void CreateConnectingRamps(Transform navParent)
        {
            // Stair ramp from Luxury Living Room (y=0) to Upper Landing/Office (y=4.5)
            CreateWalkRamp(navParent, "StairRamp_MainToUpper", new Vector3(-4f, 2.25f, 5f), new Vector3(3.2f, 0.35f, 11f), -24f);
            // Vault stairs from Security Room corridor (y=0) down to Underground Vault (y=-4.5)
            CreateWalkRamp(navParent, "StairRamp_MainToVault", new Vector3(6f, -2.25f, 0f), new Vector3(3.0f, 0.35f, 11f), 24f);
        }

        private static void CreateWalkRamp(Transform parent, string name, Vector3 pos, Vector3 scale, float pitchX)
        {
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = name;
            ramp.transform.SetParent(parent, false);
            ramp.transform.position = pos;
            ramp.transform.localScale = scale;
            ramp.transform.rotation = Quaternion.Euler(pitchX, 0f, 0f);
            GameObjectUtility.SetStaticEditorFlags(ramp, StaticEditorFlags.ContributeGI);
        }

        private static void CreateInteractivePropsAndLandmarks(Transform root)
        {
            var propsRoot = new GameObject("InteractiveProps");
            propsRoot.transform.SetParent(root, false);

            // Key Interactive Doors + Hidden Passage from Office to Underground Vault
            CreateDoor(propsRoot.transform, "door_entrance", "Main Entrance Double Door", MansionZoneId.MainEntrance, new Vector3(0f, 1.2f, -9.8f), false, false);
            CreateDoor(propsRoot.transform, "door_security", "Security Room Door", MansionZoneId.SecurityRoom, new Vector3(8.5f, 1.2f, -6f), true, false);
            CreateDoor(propsRoot.transform, "door_vault", "Underground Vault Door", MansionZoneId.UndergroundVault, new Vector3(0f, -3.3f, -2f), true, false);
            CreateDoor(propsRoot.transform, "passage_office_vault", "Hidden Bookshelf Passage", MansionZoneId.Office, new Vector3(5.2f, 5.7f, 8f), false, true);

            // Searchable Containers
            CreateSearchableProp(propsRoot.transform, "desk_office", "Billionaire Executive Desk", MansionZoneId.Office, new Vector3(0f, 5.0f, 9f));
            CreateSearchableProp(propsRoot.transform, "cabinet_living", "Antique Display Cabinet", MansionZoneId.LuxuryLivingRoom, new Vector3(-4f, 0.7f, -4f));
            CreateSearchableProp(propsRoot.transform, "safe_vault", "Vault Deposit Box", MansionZoneId.UndergroundVault, new Vector3(0f, -3.8f, 6f));

            // Hiding Spots
            CreateHidingSpot(propsRoot.transform, "hide_master", "Master Wardrobe", MansionZoneId.MasterBedroom, new Vector3(-11f, 4.5f, -4f));
            CreateHidingSpot(propsRoot.transform, "hide_garage", "Garage Tool Locker", MansionZoneId.Garage, new Vector3(27f, 0f, -12f));

            // Forensic Machine Mount (Phase 7) & Helipad Marker (Phase 8)
            var forensicMount = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            forensicMount.name = "ForensicMachineMount_Lab";
            forensicMount.transform.SetParent(propsRoot.transform, false);
            forensicMount.transform.position = new Vector3(13f, 0.75f, 6f);
            forensicMount.transform.localScale = new Vector3(1.8f, 0.75f, 1.8f);

            var helipad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            helipad.name = "HelipadLandingZone_Pad";
            helipad.transform.SetParent(propsRoot.transform, false);
            helipad.transform.position = new Vector3(24f, 0.05f, 18f);
            helipad.transform.localScale = new Vector3(8f, 0.05f, 8f);
        }

        private static void CreateDoor(Transform parent, string id, string title, MansionZoneId zone, Vector3 pos, bool locked, bool hidden)
        {
            var doorObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorObj.name = id;
            doorObj.transform.SetParent(parent, false);
            doorObj.transform.position = pos;
            doorObj.transform.localScale = new Vector3(1.8f, 2.4f, 0.22f);

            var obstacle = doorObj.AddComponent<NavMeshObstacle>();
            var door = doorObj.AddComponent<InteractiveDoor>();
            door.Configure(id, title, zone, locked, hidden);
            // Attach LODGroup for mobile draw-call scaling
            var lod = doorObj.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.15f, new Renderer[] { doorObj.GetComponent<Renderer>() }) });
        }

        private static void CreateSearchableProp(Transform parent, string id, string title, MansionZoneId zone, Vector3 pos)
        {
            var propObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            propObj.name = id;
            propObj.transform.SetParent(parent, false);
            propObj.transform.position = pos;
            propObj.transform.localScale = new Vector3(1.6f, 1.1f, 0.9f);

            var spawnObj = new GameObject($"{id}_HiddenSpawn");
            spawnObj.transform.SetParent(propObj.transform, false);
            var spawn = spawnObj.AddComponent<EvidenceSpawnPoint>();
            spawn.Configure($"{id}_ev", zone, insideContainer: true, EvidenceCategory.AccessLogs, EvidenceCategory.MissingValuables);

            var container = propObj.AddComponent<SearchableContainer>();
            container.Configure(id, title, zone, spawn);
        }

        private static void CreateHidingSpot(Transform parent, string id, string title, MansionZoneId zone, Vector3 pos)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = id;
            obj.transform.SetParent(parent, false);
            obj.transform.position = pos + new Vector3(0f, 1.1f, 0f);
            obj.transform.localScale = new Vector3(1.2f, 2.2f, 1.0f);

            var inside = new GameObject("InsideAnchor").transform;
            inside.SetParent(obj.transform, false);
            var exit = new GameObject("ExitAnchor").transform;
            exit.SetParent(obj.transform, false);
            exit.localPosition = new Vector3(0f, 0f, 1.4f);

            var spot = obj.AddComponent<HidingSpot>();
            spot.Configure(id, title, zone, inside, exit);
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }
    }
}
#endif
