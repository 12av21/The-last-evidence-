#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Gameplay.Camera;
using TheLastEvidence.Gameplay.Input;
using TheLastEvidence.Gameplay.Player;
using TheLastEvidence.UI.Controls;

namespace TheLastEvidence.Editor
{
    /// <summary>
    /// Phase 1 Unity Editor generator: creates ScriptableObject configs, DetectiveHumanoid AnimatorController,
    /// and a playable Phase1_CharacterSandbox scene with Cinemachine 3 + Mobile HUD.
    /// </summary>
    public static class CharacterPhase1SetupUtility
    {
        private const string ConfigDir = "Assets/_Project/Core/ScriptableObjects/Assets";
        private const string AnimDir = "Assets/_Project/Gameplay/Player/Animator";
        private const string SceneDir = "Assets/_Project/Scenes";

        [MenuItem("TheLastEvidence/Phase 1/Create Configs, Animator & Sandbox Scene")]
        public static void CreatePhase1AssetsAndScene()
        {
            EnsureDir(ConfigDir);
            EnsureDir(AnimDir);
            EnsureDir(SceneDir);

            var moveConfig = CreateOrLoadAsset<CharacterMovementConfigSO>($"{ConfigDir}/CharacterMovementConfig.asset");
            var camConfig = CreateOrLoadAsset<CameraRigConfigSO>($"{ConfigDir}/CameraRigConfig.asset");
            var inputConfig = CreateOrLoadAsset<MobileInputConfigSO>($"{ConfigDir}/MobileInputConfig.asset");
            var animatorController = CreateDetectiveAnimatorController($"{AnimDir}/DetectiveHumanoid.controller");

            BuildSandboxScene(
                $"{SceneDir}/Phase1_CharacterSandbox.unity",
                moveConfig,
                camConfig,
                inputConfig,
                animatorController);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Phase 1] Created ScriptableObject configs, DetectiveHumanoid.controller, and Phase1_CharacterSandbox.unity.");
        }

        private static AnimatorController CreateDetectiveAnimatorController(string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(assetPath);
            controller.AddParameter(CharacterAnimatorDriver.Params.MoveSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(CharacterAnimatorDriver.Params.VerticalVelocity, AnimatorControllerParameterType.Float);
            controller.AddParameter(CharacterAnimatorDriver.Params.IsGrounded, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CharacterAnimatorDriver.Params.IsRunning, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CharacterAnimatorDriver.Params.IsCrouching, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CharacterAnimatorDriver.Params.Jump, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.Investigate, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.PickUpEvidence, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.UseGadget, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.DestroyEvidence, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.InteractMachinery, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.OpenDoor, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.BoardHelicopter, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.Victory, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.Defeat, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CharacterAnimatorDriver.Params.EmoteId, AnimatorControllerParameterType.Int);
            controller.AddParameter(CharacterAnimatorDriver.Params.EmoteTrigger, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;
            var idle = rootSm.AddState("Idle");
            var walk = rootSm.AddState("Walk");
            var run = rootSm.AddState("Run");
            var crouch = rootSm.AddState("Crouch");
            var jump = rootSm.AddState("Jump");

            rootSm.defaultState = idle;

            AddTransition(idle, walk, AnimatorConditionMode.Greater, 0.05f, CharacterAnimatorDriver.Params.MoveSpeed);
            AddTransition(walk, idle, AnimatorConditionMode.Less, 0.05f, CharacterAnimatorDriver.Params.MoveSpeed);
            AddBoolTransition(walk, run, true, CharacterAnimatorDriver.Params.IsRunning);
            AddBoolTransition(run, walk, false, CharacterAnimatorDriver.Params.IsRunning);
            AddBoolTransition(idle, crouch, true, CharacterAnimatorDriver.Params.IsCrouching);
            AddBoolTransition(walk, crouch, true, CharacterAnimatorDriver.Params.IsCrouching);
            AddBoolTransition(crouch, idle, false, CharacterAnimatorDriver.Params.IsCrouching);

            var anyToJump = rootSm.AddAnyStateTransition(jump);
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, CharacterAnimatorDriver.Params.Jump);
            anyToJump.hasExitTime = false;

            var jumpToIdle = jump.AddTransition(idle);
            jumpToIdle.AddCondition(AnimatorConditionMode.If, 0f, CharacterAnimatorDriver.Params.IsGrounded);
            jumpToIdle.hasExitTime = true;
            jumpToIdle.exitTime = 0.75f;

            string[] actionStates =
            {
                CharacterAnimatorDriver.Params.Investigate,
                CharacterAnimatorDriver.Params.PickUpEvidence,
                CharacterAnimatorDriver.Params.UseGadget,
                CharacterAnimatorDriver.Params.DestroyEvidence,
                CharacterAnimatorDriver.Params.InteractMachinery,
                CharacterAnimatorDriver.Params.OpenDoor,
                CharacterAnimatorDriver.Params.BoardHelicopter,
                CharacterAnimatorDriver.Params.Victory,
                CharacterAnimatorDriver.Params.Defeat
            };

            foreach (string action in actionStates)
            {
                AnimatorState state = rootSm.AddState(action);
                var anyToAction = rootSm.AddAnyStateTransition(state);
                anyToAction.AddCondition(AnimatorConditionMode.If, 0f, action);
                anyToAction.hasExitTime = false;

                var backToIdle = state.AddTransition(idle);
                backToIdle.hasExitTime = true;
                backToIdle.exitTime = 0.9f;
            }

            return controller;
        }

        private static void BuildSandboxScene(
            string scenePath,
            CharacterMovementConfigSO moveConfig,
            CameraRigConfigSO camConfig,
            MobileInputConfigSO inputConfig,
            AnimatorController animatorController)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Ground & Crouch Clearance Test Arch
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "SandboxFloor";
            floor.transform.localScale = new Vector3(6f, 1f, 6f);

            var lowArch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lowArch.name = "CrouchClearanceBeam";
            lowArch.transform.position = new Vector3(0f, 1.45f, 5f);
            lowArch.transform.localScale = new Vector3(4f, 0.35f, 2f);

            // Input Manager
            var inputObj = new GameObject("MobileInputManager");
            var inputManager = inputObj.AddComponent<MobileInputManager>();
            inputManager.SetConfig(inputConfig);

            // Player Root
            var playerObj = new GameObject("DetectivePlayer");
            playerObj.transform.position = new Vector3(0f, 0.1f, 0f);
            var charController = playerObj.AddComponent<CharacterController>();
            charController.height = moveConfig.standingHeight;
            charController.radius = moveConfig.capsuleRadius;
            charController.center = new Vector3(0f, moveConfig.standingHeight * 0.5f, 0f);

            var visualCapsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visualCapsule.name = "CharacterMesh";
            Object.DestroyImmediate(visualCapsule.GetComponent<Collider>());
            visualCapsule.transform.SetParent(playerObj.transform, false);
            visualCapsule.transform.localPosition = new Vector3(0f, 0.91f, 0f);

            var animator = visualCapsule.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;

            var movement = playerObj.AddComponent<ThirdPersonCharacterController>();
            var animDriver = playerObj.AddComponent<CharacterAnimatorDriver>();

            // Camera Pivot & Cinemachine 3 Rig
            var pivotObj = new GameObject("CameraPivot");
            var cmCamObj = new GameObject("CinemachineThirdPersonCamera");
            var cmCam = cmCamObj.AddComponent<CinemachineCamera>();
            cmCamObj.AddComponent<CinemachineThirdPersonFollow>();
            cmCam.Follow = pivotObj.transform;

            var mainCam = UnityEngine.Camera.main;
            if (mainCam != null && mainCam.GetComponent<CinemachineBrain>() == null)
            {
                mainCam.gameObject.AddComponent<CinemachineBrain>();
            }

            var rigObj = new GameObject("ThirdPersonCameraRig");
            var camRig = rigObj.AddComponent<ThirdPersonCameraRig>();
            camRig.BindDependencies(
                camConfig,
                playerObj.transform,
                pivotObj.transform,
                cmCam,
                movement,
                inputManager);

            movement.BindDependencies(
                moveConfig,
                mainCam != null ? mainCam.transform : cmCamObj.transform,
                inputManager);

            CreateMobileHudCanvas(inputManager, camRig);
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void CreateMobileHudCanvas(MobileInputManager inputManager, ThirdPersonCameraRig camRig)
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var canvasObj = new GameObject("MobileHudCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            var safeAreaObj = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeAreaObj.transform.SetParent(canvasObj.transform, false);
            var safeRect = safeAreaObj.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;

            // Right-half Touch Look Zone
            var lookZoneObj = new GameObject("TouchLookZone", typeof(RectTransform), typeof(Image));
            lookZoneObj.transform.SetParent(safeAreaObj.transform, false);
            var lookRect = lookZoneObj.GetComponent<RectTransform>();
            lookRect.anchorMin = new Vector2(0.4f, 0f);
            lookRect.anchorMax = Vector2.one;
            lookZoneObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var lookWidget = lookZoneObj.AddComponent<TouchLookZoneWidget>();
            lookWidget.Bind(inputManager);

            // Virtual Joystick
            var joyZoneObj = new GameObject("VirtualJoystickZone", typeof(RectTransform), typeof(Image));
            joyZoneObj.transform.SetParent(safeAreaObj.transform, false);
            var joyZoneRect = joyZoneObj.GetComponent<RectTransform>();
            joyZoneRect.anchorMin = new Vector2(0f, 0f);
            joyZoneRect.anchorMax = new Vector2(0.35f, 0.55f);
            joyZoneObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);

            var joyBase = CreateCircleUi("JoystickBase", joyZoneObj.transform, new Vector2(180f, 180f), new Vector2(210f, 210f), new Color(1f, 1f, 1f, 0.16f));
            var joyHandle = CreateCircleUi("JoystickHandle", joyBase, new Vector2(86f, 86f), Vector2.zero, new Color(0.95f, 0.8f, 0.35f, 0.85f));
            var joyWidget = joyZoneObj.AddComponent<VirtualJoystickWidget>();
            joyWidget.Bind(inputManager, joyBase, joyHandle);

            var controlsList = new List<RectTransform> { joyBase };
            controlsList.Add(CreateHudButton(safeAreaObj.transform, "Btn_Jump", HudActionType.Jump, inputManager, new Vector2(-130f, 130f)));
            controlsList.Add(CreateHudButton(safeAreaObj.transform, "Btn_Crouch", HudActionType.CrouchToggle, inputManager, new Vector2(-270f, 110f)));
            controlsList.Add(CreateHudButton(safeAreaObj.transform, "Btn_Run", HudActionType.RunHold, inputManager, new Vector2(-130f, 270f)));
            controlsList.Add(CreateHudButton(safeAreaObj.transform, "Btn_Interact", HudActionType.Interact, inputManager, new Vector2(-270f, 250f)));

            var layoutCtrl = canvasObj.AddComponent<MobileHudLayoutController>();
            layoutCtrl.Bind(safeRect, inputManager, camRig, controlsList);
        }

        private static RectTransform CreateCircleUi(string name, Transform parent, Vector2 size, Vector2 anchoredPos, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPos;
            go.GetComponent<Image>().color = color;
            return rect;
        }

        private static RectTransform CreateHudButton(
            Transform parent,
            string name,
            HudActionType action,
            MobileInputManager inputManager,
            Vector2 bottomRightOffset)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(110f, 110f);
            rect.anchoredPosition = bottomRightOffset;

            var img = go.GetComponent<Image>();
            var widget = go.AddComponent<HudActionButtonWidget>();
            widget.Bind(name, action, inputManager, img);
            return rect;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string param)
        {
            var t = from.AddTransition(to);
            t.AddCondition(mode, threshold, param);
            t.hasExitTime = false;
            t.duration = 0.12f;
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, bool value, string param)
        {
            var t = from.AddTransition(to);
            t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
            t.hasExitTime = false;
            t.duration = 0.12f;
        }

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, path);
            return instance;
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
