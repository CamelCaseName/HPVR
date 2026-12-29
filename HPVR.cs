using HPVR.Gameplay.Behaviours;
using HPVR.UI;
using HPVR.utils;
using HPVR.VR;
using Il2Cpp;
using Il2CppCinemachine;
using Il2CppEekCharacterEngine;
using Il2CppEekCharacterEngine.Canvas;
using Il2CppEekCharacterEngine.Events;
using Il2CppEekCharacterEngine.Interaction;
using Il2CppEekCharacterEngine.Interface;
using Il2CppEekEvents;
using Il2CppEekEvents.Helper;
using Il2CppEekUI;
using Il2CppHouseParty;
using Il2CppHouseParty.Interface;
using Il2CppInterop.Runtime;
using Il2CppRootMotion.FinalIK;
using MelonLoader;
using SteamVR_Melon.Util;
using System.Reflection;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;
using Valve.VR;
using Valve.VR.InteractionSystem;
using static UnityEngine.UI.Image;
using Object = UnityEngine.Object;

namespace HPVR
{
    public class HPVR : MelonMod
    {
        public bool inDisclaimer;
        public bool inGameMain = false;
        public bool inLoadingScreen;
        public bool inMainMenu = false;
        public Vector3 leftHandFingerRotation = new(0, 25, 60);
        public Vector3 leftHandThumbRotation = new(40, -40, 10);
        public Transform? playerChar;
        public Vector3 rightHandFingerRotation = new(0, -20, -60);
        public Vector3 rightHandThumbRotation = new(40, 40, -10);
        private static VRIK? vrik;
        private static FullBodyBipedIK? fbbik;
        private static List<Tuple<double, double, Transform>> cutsceneCameras = new();
        private static bool justStarted;
        private static double PlayerCutsceneStartedAt = 0;
        private static Vector3 PlayerCutsceneStartedPos = default;
        private static Vector3 PlayerCutsceneStartedRot = default;
        private static bool playerInCutScene = false;
        private static bool POVScene = false;
        private static int lastShot = -1;
        private static CinemachineBrain? cinemachineBrain;
        private static bool shownLoadingScreenInfo = false;
        // 0 = none, 1 = fxaa, 2 = smaa
        private int AA = 2;

        private readonly List<BoxCollider> colliders = new(5);
        public static readonly int II = LayerMask.NameToLayer("InteractiveItems");
        public static readonly int IIHighlighted = LayerMask.NameToLayer("InteractiveItemsHighlighted");
        private readonly List<InteractiveItem> Items = new();
        private readonly List<NonPlayerCharacter> NPCs = new();
        private bool createdPlayerHandTargets;
        private Canvas? Dialogue;
        private CharacterBase? DialogueSpeaker = null;
        private bool DialogueVisible = false;
        private bool GameMainLateStarted = false;
        private Canvas? interactionCanvas;
        private Transform? LeftHandOpen;
        private Transform? LeftHandRootBone;
        private float PlayerModelheight = 0;
        private Transform? RightHandOpen;
        private Transform? RightHandRootBone;
        private bool setUpLateStartHook = false;
        private bool updatedCameraCull = false;
        private static Vector3 opportunityOffset = new(-50, -55, 0);
        private static Vector3 radialInputStartPos = Vector3.zero;
        private static Vector3 radialInputStartRight = Vector3.zero;
        private static Vector3 radialInputStartUp = Vector3.zero;
        private static Vector3 radialInputStartForward = Vector3.zero;
        private static bool inRadialMovement = false;
        private static bool radialMovementWasUI = false;
        private static int lastOption = -1;
        private static int CutsceneShotCount = 0;
        private static float lastOpportunityInteract = 0;
        static HPVR()
        {
            //MelonLogger.Msg("Static init");
            AssemblyResolverYoinker.SetOurResolveHandlerAtFront();
            //foreach (var item in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            //{
            //    MelonLogger.Msg(item);
            //}
        }

        public HPVR()
        {
            Instance ??= this;
        }

        ~HPVR()
        {
            Enabled = false;
        }

        public static bool Enabled { get; internal set; } = true;
        public static HPVR? Instance { get; private set; }
        public static VRIK? Vrik { get => vrik; private set => vrik = value; }
        public static FullBodyBipedIK? Fbbik { get => fbbik; private set => fbbik = value; }
        public static bool PlayerInCutScene { get => playerInCutScene; private set => playerInCutScene = value; }
        private static MelonPreferences_Category settings = default!;
        public static MelonPreferences_Entry<float> lagCompensationFactor = default!;
        public static MelonPreferences_Entry<float> AAOpton = default!;
        private static GameObject debugger = null;

        //& "C:\Program Files (x86)\Steam\steam.exe" steam://rungameid/611790
        /////fix LOD distance

        /////todo (later) find out where that one odd collider is from??

        //todo (later) use headset movement in POV sex
        //todo (later) only do arm IK in POV sex
        //todo (later) use hand movement to masturbate
        //todo (later) move UI to hands instead of tied to head (dialogue ui to the left, text center top as overlay with slight grey background and responses on the bottom)
        //todo (later) add support for the tablet
        //todo (later) add support for the in game camera
        //todo (later) add support for madisons phone
        //todo (later) add support for shake light
        //todo (later) only move fingers until they touch the object when holding stuff so we have automatic grip poses
        //todo (later) only actually grip item when two fingers reach it, see above
        //todo (later) add teleportation, maybe steamvrs teleportation component (involved)
        //todo (later) add support for compubrah button

        public static void EarlyUpdate()
        {
            VRSystem.Update();
            UIManager.Update();
        }

        public override void OnInitializeMelon()
        {
            try
            {
                //also turns on the unityhooks
                VRSystem.StartVR();
            }
            catch (NotSupportedException ex)
            {
                MelonLogger.Msg(ex);
                this.Unregister("VR Headset was not connected before starting the game", false);
            }

            string HousePartyMainLocation = Directory.GetParent(Assembly.GetExecutingAssembly()?.Location!)!.Parent!.FullName;

            string folderPath = Path.Combine(HousePartyMainLocation, "HouseParty_Data", "StreamingAssets");
            Il2CppHelper.CreateAndSaveToPath(folderPath, "vrshaders.vrshaders", "", "vrshaders");
            Il2CppHelper.CreateAndSaveToPath(folderPath, "vrshaders.vrshaders", ".manifest", "vrshaders");
            Il2CppHelper.CreateAndSaveToPath(folderPath, "fsrshaders.fsrshaders", "", "fsrshaders");
            Il2CppHelper.CreateAndSaveToPath(folderPath, "fsrshaders.fsrshaders", ".manifest", "fsrshaders");
            folderPath = Path.Combine(Directory.GetParent(Assembly.GetExecutingAssembly()?.Location!)!.Parent!.FullName, "Mods", "HPVR_data");
            Il2CppHelper.CreateAndSaveToPath(folderPath, "LICENSE", ".txt");
            Il2CppHelper.CreateAndSaveToPath(folderPath, "license_steamvr", ".md");
            Il2CppHelper.CreateAndSaveToPath(folderPath, "LICENSE_steamxr_unity", ".md");

            UnityHooks.EarlyUpdate += EarlyUpdate;
            MelonLogger.Warning("###########################################");
            MelonLogger.Warning("If the game doesnt fully start, just restart it. It is normal to sometimes crash on startup with no log. That issue is not on this mod. It is normal for the game to need two starts after first installation.");
            MelonLogger.Warning("###########################################");
            settings = MelonPreferences.CreateCategory("HPVR");
            lagCompensationFactor = settings.HasEntry(nameof(lagCompensationFactor))
                ? (MelonPreferences_Entry<float>)settings.GetEntry(nameof(lagCompensationFactor))
                : settings.CreateEntry(nameof(lagCompensationFactor), SteamVR.Instance.hmdType == "frame_hmd" ? 2f : 1f);
            VRSystem.lagCompensationFactor = lagCompensationFactor.Value;
            AAOpton = settings.HasEntry(nameof(AAOpton))
                ? (MelonPreferences_Entry<float>)settings.GetEntry(nameof(AAOpton))
                : settings.CreateEntry(nameof(AAOpton), 2f);
            AA = (int)AAOpton.Value;
        }

        public override void OnLateUpdate()
        {
            if (inGameMain && GameMainLateStarted && PlayerCharacter.Player != null && Player.instance.leftHand != null && Player.instance.rightHand != null && createdPlayerHandTargets)
            {
                UpdatePlayerHandFingerRotation();
            }
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            MelonLogger.Msg("[HPVR] preparing scene " + sceneName);
            inGameMain = sceneName == "GameMain" || sceneName == "ForestEnvironment";
            inMainMenu = sceneName == "MainMenu";
            inLoadingScreen = sceneName == "LoadingScreen";
            inDisclaimer = sceneName == "Disclaimer";
            if (sceneName != "ForestEnvironment")
            {
                GameMainLateStarted = false;
            }
            else
            {
                //MelonLogger.Msg("[HPVR] fixing Forest");

                MelonLogger.Error("[HPVR] FOREST NOT SUPPORTED (Nocturnal Temptations DLC)");

                Object.DestroyImmediate(SteamVRCamera.instance);
            }

            QualitySettings.lodBias = 2000;
            //Camera.main.GetComponent<HDAdditionalCameraData>();
            //var x = new RenderPipelineSettings();
            //    x.lodBias

            VRSystem.Gravity = inMainMenu || inGameMain;
            VRSystem.SetUpSteamVRUnity();
            VRSystem.SyncPlayerAndHMD();

            //SteamVRFade.Start(Color.black, 0);
            UIManager.Initialize();

            updatedCameraCull = false;

            //MelonLogger.Msg("Available Layers:");
            //MelonLogger.Msg(LayerMask.LayerToName(0));
            //for (int i = 0; i < 32; i++)
            //{
            //    MelonLogger.Msg(i.ToString() + ": " + LayerMask.LayerToName(i));
            //}

            Camera.main.nearClipPlane = 0.01f;

            UIManager.UpdateUIPos = true;
            shownLoadingScreenInfo = false;
            //int counter = 0;

            if (inGameMain && sceneName != "ForestEnvironment")
            {
                if (!setUpLateStartHook)
                {
                    PlayerCharacter.add_OnPlayerLateStart(new Action(() => GameMainLateStart()));
                    setUpLateStartHook = true;
                }

                SetUpPostProcessing();
                playerChar = PlayerCharacter.Player.transform;

                Player.instance.transform.rotation = Quaternion.Euler(0, 180, 0);//Quaternion.AngleAxis(180, Vector3.up);
                Player.instance.transform.position = new(0.65f, 0, 3.55f);

                Player.instance.leftHand.useHoverSphere = true;
                Player.instance.leftHand.useControllerHoverComponent = false;
                Player.instance.leftHand.useFingerJointHover = false;
                Player.instance.leftHand.Hide();
                Player.instance.rightHand.useHoverSphere = true;
                Player.instance.rightHand.useControllerHoverComponent = false;
                Player.instance.rightHand.useFingerJointHover = false;
                Player.instance.rightHand.Hide();
                ScreenFade.Singleton?.FadeOut(); //fadeout = black, fadein = invisible

                //Laser.LeftLaser.SetLaserStartPosition(new(-0.0105f, -0.0927f, 0.3104f), new(70, 0, 0));
                //Laser.RightLaser.SetLaserStartPosition(new(0.0105f, -0.0927f, 0.3104f), new(70, 0, 0));
            }
            else if (inMainMenu)
            {
                UIManager.UpdateUIPos = false;
                SetUpGraphicsSettings();

                Player.instance.leftHand.useHoverSphere = false;
                Player.instance.leftHand.useControllerHoverComponent = false;
                Player.instance.leftHand.useFingerJointHover = false;
                Player.instance.rightHand.useHoverSphere = false;
                Player.instance.rightHand.useControllerHoverComponent = false;
                Player.instance.rightHand.useFingerJointHover = false;

                VRSystem.EnableLeftCollider();
                VRSystem.EnableRightCollider();

                Player.instance.transform.rotation = Quaternion.Euler(0, 0, 0);
                Player.instance.transform.position = new(0.55f, 0, -10f);

                //stop the camera from lerping towards the looktargets
                MainMenuCharacterCustomization.Singleton._cameraSpeedMultiplier = 0;

                CreateMainMenuBoundary();
            }

            else if (Player.instance != null && sceneName != "ForestEnvironment")
            {
                if (Player.instance.leftHand != null)
                {
                    Player.instance.leftHand.useHoverSphere = false;
                    Player.instance.leftHand.useControllerHoverComponent = false;
                    Player.instance.leftHand.useFingerJointHover = false;
                }
                if (Player.instance.rightHand != null)
                {
                    Player.instance.rightHand.useHoverSphere = false;
                    Player.instance.rightHand.useControllerHoverComponent = false;
                    Player.instance.rightHand.useFingerJointHover = true;
                }
                Player.instance.transform.rotation = Quaternion.Euler(0, 0, 0);

            }

            if (inLoadingScreen && Player.instance != null)
            {
                var cinemachineBrain = Object.FindObjectOfType<CinemachineBrain>();
                cinemachineBrain.enabled = false;
                cinemachineBrain.OnDisable();

                Player.instance.transform.position = new(0, 0, 3);
                Player.instance.transform.rotation = Quaternion.Euler(0, 180, 0);

                foreach (var obj in Object.FindObjectsOfTypeAll(Il2CppType.Of<Canvas>()))
                {
                    if (obj.name == "ScreenFade")
                    {
                        Object.DestroyImmediate(obj);
                        continue;
                    }
                    obj.Cast<Canvas>().gameObject.AddComponent<WorldSpaceOverlayUI>();
                }
            }
            if (!inGameMain)
            {
                createdPlayerHandTargets = false;
                UIManager.OnSceneChange();
            }

            Hand.UpdateScene();

            if (!inGameMain && Player.instance != null)
            {
                if (Laser.LeftLaser != null)
                {
                    Laser.LeftLaser.LaserMask = Laser.DefaultLaserMask;
                    //Laser.LeftLaser.ResetLaserStartPosition();
                }
                if (Laser.RightLaser != null)
                {
                    Laser.RightLaser.LaserMask = Laser.DefaultLaserMask;
                    //Laser.RightLaser.ResetLaserStartPosition();
                }
                //SteamVRFade.Start(Color.clear, 0.2f);
            }
            MelonLogger.Msg("[HPVR] scene preparation done for " + sceneName);
        }

        public override void OnUpdate()
        {
            if (SteamVRCamera.instance?.transform == null)
            {
                return;
            }
            if (Time.timeScale <= 0.01f)
            {
                //updates the colliders for the raycasts when we are paused, they are already set in earlyupdate
                Physics.SyncTransforms();
            }

            if (inGameMain)
            {
                if (GameManager.Singleton.IsGameOver)
                {
                    Camera.main.transform.parent = null;
                    Camera.main.gameObject.SetActive(true);
                    if (GameMenu.Singleton.IsShowing && GameOverManager.Singleton.IsShowing)
                    {
                        EnableLasers();
                        GameOverManager.Singleton.Toggle();
                    }
                }
                if (GameMainLateStarted)
                {
                    UpdateHPPlayerPositiion();
                }
                //update position during cutscene
                UpdatePositionDuringCutscene();
                if (!updatedCameraCull)
                {
                    UpdateCameraCulling();
                }

                if (GameMainLateStarted)
                {
                    UpdateInteractiveItems();
                    UpdateNPCs();
                }
                if (interactionCanvas != null)
                {
                    UpdateInteractionCanvas();
                }
                UpdateNarratorMessage();

                TryDisableMoveDuringDialogue();

                //if everythign we need for IK is enabled, go ahead and do that
                if (PlayerCharacter.Player != null && Player.instance.leftHand != null && Player.instance.rightHand != null && GameMainLateStarted)
                {
                    CheckAndBindPlayerHandsToVRHands();
                }

                OnCutsceneStart();

                UpdateQuestPopup();
                UpdateOpportunityWindow();
                UpdateRadialHandSelection();
            }
            else if (inLoadingScreen)
            {
                TryEndLoadingScreen();
                //MelonLogger.Msg($"{Player.instance.transform.position.x} {Player.instance.transform.position.y} {Player.instance.transform.position.z}");
                //MelonLogger.Msg($"{Player.instance.transform.eulerAngles.x} {Player.instance.transform.eulerAngles.y} {Player.instance.transform.eulerAngles.z}");
            }
            else if (inDisclaimer)
            {
                TryEndDisclaimerScreen();
            }
            else if (inMainMenu)
            {
                //MelonLogger.Msg($"Zigga hmd {VRSystem.VrCamPosition.x}|{VRSystem.VrCamPosition.y}|{VRSystem.VrCamPosition.z}  {VRSystem.VrCamRotation.x}|{VRSystem.VrCamRotation.y}|{VRSystem.VrCamRotation.z}");
            }
        }

        private static void UpdateRadialHandSelection()
        {
            float minDistance = 0.06f;
            if (UIRadialMenu.Singleton == null || RadialMenu.Singleton == null || (!UIRadialMenu.Singleton.IsShowing && !RadialMenu.Singleton.IsShowing))
            {
                inRadialMovement = false;
                radialInputStartPos = Vector3.zero;
                radialInputStartForward = Vector3.zero;
                radialInputStartRight = Vector3.zero;
                radialInputStartUp = Vector3.zero;
                return;
            }
            if (SteamVRActions.hpvr_UI_Radial.GetLastState(SteamVRInputSources.LeftHand))
            {
                if (UIRadialMenu.Singleton.IsShowing && !inRadialMovement)
                {
                    DisableLasers();
                    //MelonLogger.Msg("ui radial was opened left");
                    inRadialMovement = true;
                    radialMovementWasUI = true;
                    radialInputStartPos = Player.instance.leftHand.transform.position;
                    radialInputStartRight = SteamVRCamera.instance.transform.right;
                    radialInputStartUp = SteamVRCamera.instance.transform.up;
                    radialInputStartForward = SteamVRCamera.instance.transform.forward;
                }
                if (UIRadialMenu.Singleton.IsShowing & inRadialMovement)
                {
                    HandleUIRadial(Player.instance.leftHand);
                }
            }
            else if (SteamVRActions.hpvr_UI_Radial.GetLastState(SteamVRInputSources.RightHand))
            {
                if (UIRadialMenu.Singleton.IsShowing && !inRadialMovement)
                {
                    DisableLasers();
                    //MelonLogger.Msg("ui radial was opened right");
                    inRadialMovement = true;
                    radialMovementWasUI = true;
                    radialInputStartPos = Player.instance.rightHand.transform.position;
                    radialInputStartRight = SteamVRCamera.instance.transform.right;
                    radialInputStartUp = SteamVRCamera.instance.transform.up;
                    radialInputStartForward = SteamVRCamera.instance.transform.forward;
                }
                if (UIRadialMenu.Singleton.IsShowing & inRadialMovement)
                {
                    HandleUIRadial(Player.instance.rightHand);
                }
            }
            else if (SteamVRActions.hpvr_Self_Radial.GetLastState(SteamVRInputSources.LeftHand))
            {
                if (RadialMenu.Singleton.IsShowing && !inRadialMovement)
                {
                    DisableLasers();
                    //MelonLogger.Msg("radial was opened left");
                    inRadialMovement = true;
                    radialMovementWasUI = true;
                    radialInputStartPos = Player.instance.leftHand.transform.position;
                    radialInputStartRight = SteamVRCamera.instance.transform.right;
                    radialInputStartUp = SteamVRCamera.instance.transform.up;
                    radialInputStartForward = SteamVRCamera.instance.transform.forward;
                }
                else if (RadialMenu.Singleton.IsShowing & inRadialMovement)
                {
                    HandleRadial(Player.instance.leftHand);
                }
            }
            else if (SteamVRActions.hpvr_Self_Radial.GetLastState(SteamVRInputSources.RightHand))
            {
                if (RadialMenu.Singleton.IsShowing && !inRadialMovement)
                {
                    DisableLasers();
                    //MelonLogger.Msg("radial was opened right");
                    inRadialMovement = true;
                    radialMovementWasUI = true;
                    radialInputStartPos = Player.instance.rightHand.transform.position;
                    radialInputStartRight = SteamVRCamera.instance.transform.right;
                    radialInputStartUp = SteamVRCamera.instance.transform.up;
                    radialInputStartForward = SteamVRCamera.instance.transform.forward;
                }
                else if (RadialMenu.Singleton.IsShowing & inRadialMovement)
                {
                    HandleRadial(Player.instance.rightHand);
                }
            }
            else
            {
                EnableLasers();
                lastOption = -1;
                inRadialMovement = false;
                radialInputStartPos = Vector3.zero;
                radialInputStartRight = Vector3.zero;
                radialInputStartUp = Vector3.zero;
                radialInputStartForward = Vector3.zero;
            }

            void HandleUIRadial(Hand hand)
            {
                //debugger ??= GameObject.CreatePrimitive(PrimitiveType.Sphere);
                //debugger.transform.localScale = new(0.05f, 0.05f, 0.05f);
                //var diff = hand.transform.position - radialInputStartPos;
                //var newP = Vector3.ProjectOnPlane(diff, radialInputStartForward);
                //project point onto the plane orthogonal to the forward vector. this vector is the nromal vector of that plane.
                //we transform the hand position into a relative position by subtracting the start position.
                var pointOnPlane = Vector3.ProjectOnPlane(hand.transform.position /*- radialInputStartPos*/, radialInputStartForward) + Vector3.Dot(radialInputStartPos, radialInputStartForward) * radialInputStartForward;
                Vector3 v = pointOnPlane - radialInputStartPos;
                var newP = new Vector2(Vector3.Dot(-radialInputStartRight, v), Vector3.Dot(radialInputStartUp, v));
                //MelonLogger.Msg($"{radialInputStartForward}");
                if (newP.magnitude > minDistance)
                {
                    var count = UIRadialMenu.Singleton._currentOptions.Count;
                    var anglePerOption = 360 / count;
                    //MelonLogger.Msg($"{newP.x}|{newP.y}");
                    //debugger.transform.position = radialInputStartPos + newP;
                    var angle = -Mathf.Atan2(newP.y, newP.x) / (2 * Mathf.PI) * 360 + 90;

                    angle -= (anglePerOption / 2); //by adding here we obtain 0 as the left edge of the radian sector centered on the upermost option.
                    if (angle < 0)
                    {
                        angle += 360;
                    }
                    angle = 360 - angle;
                    // Debug.DrawRay(radialInputStartPos, radialInputStartForward.eulerAngles, Color.green);
                    //Debug.DrawLine(radialInputStartPos, hand.transform.position, Color.red);
                    var option = (int)Mathf.Floor(angle / anglePerOption);
                    if (option < 0)
                    {
                        option = 0;
                    }
                    //MelonLogger.Msg($"angle: {angle} -> {option} out of {count}");
                    Button selectedButton = UIRadialMenu.Singleton.buttons[option];
                    Button? lastselectedButton = null;
                    if (lastOption >= 0)
                    {
                        lastselectedButton = UIRadialMenu.Singleton.buttons[lastOption];
                    }
                    //player just let go, so we select that option
                    if (!SteamVRActions.hpvr_UI_Radial.GetState(hand.handType))
                    {
                        //MelonLogger.Msg("ui submitting option " + option);
                        //InputModule.Instance.Submit(selectedButton.gameObject);
                        selectedButton.onClick.Invoke();

                        EnableLasers();
                    }
                    else if (lastOption != option)//still holding, but chosen a new one
                    {
                        if (lastOption >= 0 && lastselectedButton != null)
                        {
                            InputModule.Instance.HoverEnd(lastselectedButton.gameObject);
                        }
                        lastOption = option;
                        //MelonLogger.Msg("ui hovering on new option " + option);
                        var screenHit = Laser.WorldToUISpace(UIRadialMenu.Singleton._canvas, selectedButton.transform.position);
                        InputModule.Instance.HoverBegin(selectedButton.gameObject, screenHit, true);
                    }
                    else
                    {
                        // MelonLogger.Msg("still on " + option);
                    }
                }
            }

            void HandleRadial(Hand hand)
            {
                //var diff = hand.transform.position - radialInputStartPos;
                //var newP = Vector3.ProjectOnPlane(diff, radialInputStartForward);
                var pointOnPlane = Vector3.ProjectOnPlane(hand.transform.position /*- radialInputStartPos*/, radialInputStartForward) + Vector3.Dot(radialInputStartPos, radialInputStartForward) * radialInputStartForward;
                Vector3 v = pointOnPlane - radialInputStartPos;
                var newP = new Vector2(Vector3.Dot(-radialInputStartRight, v), Vector3.Dot(radialInputStartUp, v));
                if (newP.magnitude > minDistance)
                {
                    var count = RadialMenu.Singleton._currentOptions.Count;
                    var anglePerOption = 360 / count;
                    var angle = -Mathf.Atan2(newP.y, newP.x) / (2 * Mathf.PI) * 360 + 90;
                    angle -= (anglePerOption / 2); //by adding here we obtain 0 as the left edge of the radian sector centered on the upermost option.
                    if (angle < 0)
                    {
                        angle += 360;
                    }
                    angle = 360 - angle;
                    //Debug.DrawRay(radialInputStartPos, radialInputStartForward.eulerAngles, Color.green);
                    //Debug.DrawLine(radialInputStartPos, hand.transform.position, Color.red);
                    var option = (int)Mathf.Floor(angle / anglePerOption);
                    if (option < 0)
                    {
                        option = 0;
                    }
                    //MelonLogger.Msg($"angle: {angle} -> {option} out of {count}");
                    Button selectedButton = RadialMenu.Singleton.buttons[option];
                    Button? lastselectedButton = null;
                    if (lastOption >= 0 && lastOption < count)
                    {
                        lastselectedButton = RadialMenu.Singleton.buttons[lastOption];
                    }
                    //player just let go, so we select that option
                    if (!SteamVRActions.hpvr_Self_Radial.GetState(hand.handType))
                    {
                        //MelonLogger.Msg("submitting option " + option);
                        //InputModule.Instance.Submit(selectedButton.gameObject);
                        selectedButton.onClick.Invoke();

                        EnableLasers();
                    }
                    else if (lastOption != option)//still holding
                    {
                        if (lastOption >= 0 && lastselectedButton != null)
                        {
                            InputModule.Instance.HoverEnd(lastselectedButton.gameObject);
                        }
                        lastOption = option;
                        //MelonLogger.Msg("hovering option on new " + option);
                        var screenHit = Laser.WorldToUISpace(RadialMenu.Singleton._canvas, selectedButton.transform.position);
                        InputModule.Instance.HoverBegin(selectedButton.gameObject, screenHit, true);
                    }
                    else
                    {
                        //MelonLogger.Msg("still on " + option);
                    }
                }
            }
        }

        private static void UpdateOpportunityWindow()
        {
            if (OpportunityWindowManager.Singleton?.IsShowing ?? false)
            {
                foreach (var opp in OpportunityWindowManager.Singleton._opportunitiesOnDisplay)
                {
                    //MelonLogger.Msg("Opportunity: " + opp.name + "/" + opp.transform.parent.name + "/" + opp.transform.parent.parent.name + "/" + opp.transform.parent.parent.parent.name);
                    /*
[20:25:28.158] [HPVR] Opportunity: OpportunityClone(Clone)/Content/Viewport/OpportunityScrollView
[20:25:28.159] [HPVR] Opportunity: DividerPrefab(Clone)/Content/Viewport/OpportunityScrollView
[20:25:28.159] [HPVR] Opportunity: OpportunityClone(Clone)/Content/Viewport/OpportunityScrollView
[20:25:28.173] [HPVR] Opportunity: OpportunityClone(Clone)/Content/Viewport/OpportunityScrollView
[20:25:28.174] [HPVR] Opportunity: DividerPrefab(Clone)/Content/Viewport/OpportunityScrollView
[20:25:28.174] [HPVR] Opportunity: OpportunityClone(Clone)/Content/Viewport/OpportunityScrollView
*/
                    if (opp.name.StartsWith("Opportunity"))
                    {
                        opp.transform.GetChild(0).localPosition = opportunityOffset;
                    }
                }
            }
        }

        private static void UpdateQuestPopup()
        {
            if (QuestHandler.Singleton == null)
            {
                return;
            }

            if (QuestHandler.Singleton.IsShowing)
            {
                QuestHandler.Singleton._canvas.GetComponent<WorldSpaceOverlayUI>().Start();
                QuestHandler.Singleton._canvas.sortingOrder = 1;
                int i = 0;
                foreach (var quest in QuestHandler.Singleton._displays)
                {
                    quest.RectTransform.transform.localPosition = new(-350, -100 * i++, 0);
                    quest.RectTransform.transform.localEulerAngles = new(0, -10, 0);
                    var title = quest.RectTransform.transform.GetChild(0);
                    title.localEulerAngles = new(0, 180, 0);
                    title.localPosition = new(80, 20, 0);
                    title.localScale = new(1.3f, 1.3f, 1.3f);
                }
            }
        }

        public void UpdateDialogueResponses()
        {
            if (Dialogue == null)
            {
                return;
            }

            foreach (var item in Dialogue.gameObject.GetComponentsInChildren<ResponseNavigationHandler>())
            {
                item.transform.localEulerAngles = new(0, 0, 0);
            }
        }

        private static void CreateHouseBoundaryFixes()
        {
            MelonLogger.Msg("Fixing sliding door floor");
            var sliderDoorFloor = new GameObject("floorFix");
            sliderDoorFloor.transform.parent = GameObject.Find("Door_slide").transform;
            sliderDoorFloor.layer = LayerMask.NameToLayer("Ground");
            sliderDoorFloor.AddComponent<BoxCollider>();
            sliderDoorFloor.transform.localPosition = new Vector3(0.4f, -0.47f, 0);

            MelonLogger.Msg("fixed floor with " + sliderDoorFloor.name);
        }

        private static void OnRadialButtonSubmit(Button button)
        {
            //MelonLogger.Msg($"{RadialMenu.Singleton.IsShowing} {InteractionManager.Singleton.CurrentFocusedItem?.name}");
            if (RadialMenu.Singleton.IsShowing && InteractionManager.Singleton.CurrentFocusedItem != null)
            {
                var option = RadialMenu.Singleton.buttons.IndexOf(button);
                if (option < 0 || option >= RadialMenu.Singleton._currentOptions.Count)
                {
                    return;
                }
                var text = RadialMenu.Singleton._currentOptions[option].Item1;
                if (RadialMenu.Singleton._currentOptions[option].Item2)
                {
                    //MelonLogger.Msg("choosing " + option);
                    var inter = InteractionManager.Singleton.CurrentFocusedItem.Cast<InteractiveItem>();
                    if (inter != null)
                    {
                        inter.OnChooseInteraction(text);
                        RadialMenu.Singleton.Toggle();
                    }
                    else
                    {
                        MelonLogger.Msg("distractablerigidbody was no interactiveItem");
                    }
                }
                else
                {
                    //MelonLogger.Msg("option " + option + " is greyed out");
                }
            }
        }

        private static void OnCutsceneStart()
        {
            var Director = CutSceneManager.CurrentPlayerScene?.TimeLine;
            if (Director != null && Director.state == PlayState.Playing && !justStarted)
            {
                //MelonLogger.Msg("cutscene: " + Director.name);
                justStarted = true;
                if (cinemachineBrain != null)
                {
                    cinemachineBrain.enabled = false;
                }
                DisableLasers();

                var tracks = Il2CppSystem.IO.MonoLinqHelper.ToArray(Director.playableAsset.outputs);
                //int i = 0;
                int j = 0;

                foreach (var track in tracks)
                {
                    //MelonLogger.Msg("track " + i++);
                    //MelonLogger.Msg("track name: " + track.streamName);
                    //doubles as a null check :D
                    if (track.sourceObject?.GetIl2CppType() == Il2CppType.Of<CinemachineTrack>())
                    {
                        //MelonLogger.Msg("cinemachine track:");
                        cutsceneCameras.Clear();
                        CinemachineTrack cinemachineTrack = track.sourceObject.Cast<CinemachineTrack>();
                        foreach (var clip in cinemachineTrack.clips)
                        {
                            //MelonLogger.Msg("clip " + j++);
                            //MelonLogger.Msg("clip name: " + clip);
                            //MelonLogger.Msg("c..." + clip.asset);
                            if (clip.asset.GetIl2CppType() == Il2CppType.Of<CinemachineShot>())
                            {
                                var shot = clip.asset.Cast<CinemachineShot>();
                                //MelonLogger.Msg("Shot playing at:" + clip.start + " for " + clip.duration + (clip.hasBlendIn ? "s and blend in: " + clip.blendInDuration : "") + (clip.hasBlendOut ? "s and out: " + clip.blendOutDuration : "") + "s");
                                var cam = Director.GetReferenceValue(shot.VirtualCamera.exposedName, out _).Cast<CinemachineVirtualCameraBase>();
                                //MelonLogger.Msg("O--- " + cam.name + " - " + cam.transform.position + " - " + cam.transform.eulerAngles);
                                cutsceneCameras.Add(new(clip.start, clip.end, cam.transform));
                                cinemachineTrack.RemoveClip(clip);
                                //this removing the animator worked
                                //var animator = cam.GetComponent<Animator>();
                                //if (animator != null)
                                //{
                                //    MelonLogger.Msg("got the cams animator");
                                //    animator.enabled = false;
                                //    //foreach (var anim in animator.get)
                                //    //{
                                //    //}
                                //}
                            }
                        }
                        //MelonLogger.Msg("Disabling track");
                        cinemachineTrack.muted = true;
                        cinemachineTrack.UpdateChildTrackCache();
                        PlayerInCutScene = true;
                        PlayerCutsceneStartedAt = Time.timeSinceLevelLoadAsDouble;
                        PlayerCutsceneStartedPos = Player.instance.transform.position;
                        PlayerCutsceneStartedRot = Player.instance.transform.eulerAngles;
                    }
                    else
                    {
                        //MelonLogger.Msg("not cinemachine track but: " + (track.sourceObject?.GetIl2CppType().Name ?? "null"));
                    }
                }
                //MelonLogger.Msg("Rebuilding cutscene");
                Director.RebindPlayableGraphOutputs();
                Director.RebuildGraph();
                MelonLogger.Msg("Cutscene " + CutSceneManager.CurrentPlayerScene!.name + " with player started");
                POVScene = CutSceneManager.CurrentPlayerScene!.name is ("Intro_F" or "Intro_M" or "F_MP3Reach" or "MP3Reach");
                //MelonLogger.Msg("scene is POV? " + POVScene);
                //MelonLogger.Msg("shot count " + cutsceneCameras.Count);
            }
            if (Director?.state == PlayState.Paused)
            {
                justStarted = false;
            }
        }

        public static void DisableLasers()
        {
            Laser.LeftLaser.enabled = false;
            Laser.RightLaser.enabled = false;
            Laser.LeftLaser.NoLasers();
            Laser.RightLaser.NoLasers();
            VRSystem.DisableLeftCollider();
            VRSystem.DisableRightCollider();
        }

        private static void SetUpPostProcessing()
        {
            var volume = GameMenu.Singleton._globalVolume.GetComponent<Volume>().profile;
            foreach (var vol in volume.components)
            {
                if (vol.GetIl2CppType() == Il2CppType.Of<ScreenSpaceAmbientOcclusion>())
                {
                    vol.active = false;
                }
                else
                    if (vol.GetIl2CppType() == Il2CppType.Of<ScreenSpaceReflection>())
                    {
                        vol.active = false;
                    }
                if (vol.GetIl2CppType() == Il2CppType.Of<Bloom>())
                {
                    vol.active = false;
                }
                if (vol.GetIl2CppType() == Il2CppType.Of<ChromaticAberration>())
                {
                    vol.active = false;
                }
                if (vol.GetIl2CppType() == Il2CppType.Of<FilmGrain>())
                {
                    vol.active = false;
                }
                if (vol.GetIl2CppType() == Il2CppType.Of<MotionBlur>())
                {
                    vol.active = false;
                }
                if (vol.GetIl2CppType() == Il2CppType.Of<LensDistortion>())
                {
                    vol.active = false;
                }
            }
        }

        private static void TryEndDisclaimerScreen()
        {
            var disclaimer = Object.FindObjectOfType<DisclaimerManager>();
            if (!disclaimer._shouldProcessSceneTransition && !disclaimer._loadedNextScene && VRSystem.HandInputActive)
            {
                disclaimer._shouldProcessSceneTransition = true;
            }
        }

        private static void TryEndLoadingScreen()
        {
            var loading = Object.FindObjectOfType<LoadingScreenManager>();
            if (loading == null)
            {
                return;
            }
            if (loading._gameLoader == null)
            {
                return;
            }
            if (!loading._gameLoader.allowSceneActivation && loading._loaded && loading._transitionLoader.progress >= 0.9f && loading._gameLoader.progress >= 0.9f)
            {
                if (!shownLoadingScreenInfo)
                {
                    shownLoadingScreenInfo = true;
                    MelonLogger.Msg("loading screen done!");
                }
                if (VRSystem.HandInputActive)
                {
                    MelonLogger.Msg("started loading new scene!");
                    loading._transitionLoader.allowSceneActivation = true;
                    loading._gameLoader.allowSceneActivation = true;
                }
            }
            else if (loading._gameLoader.allowSceneActivation)
            {
                if (VRSystem.HandInputActive)
                {
                    MelonLogger.Msg("started loading new scene! 2");
                    loading._transitionLoader.allowSceneActivation = true;
                    loading._gameLoader.allowSceneActivation = true;
                }
            }
        }

        private static void TrySkipDialogue()
        {
            if (!(DialogueUI.Singleton?.IsShowing ?? false))
            {
                return;
            }

            if (DialogueUI.Singleton.dialogueText.text.Length < DialogueUI.Singleton.textOnDisplay.Length)
            {
                DialogueUI.Singleton.dialogueText.text = DialogueUI.Singleton.textOnDisplay;
                DialogueUI.Singleton.currentCharacter = DialogueUI.Singleton.textOnDisplay.Length;
                DialogueUI.Singleton.DisplayResponses();
            }
        }

        private static void UpdateHPPlayerPositiion()
        {
            if (PlayerCharacter.Player == null)
            {
                return;
            }

            //move the other way round if we are suddenly moved/warped
            if ((PlayerCharacter.Player.transform.position - Player.instance.feetPositionGuess).magnitude > 2)
            {
                Player.instance.transform.position = PlayerCharacter.Player.transform.position;
            }
            else
            {
                PlayerCharacter.Player.transform.position = Player.instance.feetPositionGuess;
            }

            PlayerCharacter.Player.transform.position = Player.instance.feetPositionGuess;
            if (PlayerCharacter.Player.Controller != null)
            {
                PlayerCharacter.Player.Controller.enabled = false;
            }
            PlayerCharacter.Player._controlManager?.DeactivateMovement();

            //set player crouching state
            if (SteamVRCamera.instance.transform.position.y - Player.instance.transform.position.y < 0.8f)
            {
                PlayerCharacter.Player.IsCrouching = true;
            }
            else
            {
                PlayerCharacter.Player.IsCrouching = false;
            }
            //MelonLogger.Msg($"{PlayerCharacter.Player.transform.position.x} {PlayerCharacter.Player.transform.position.y} {PlayerCharacter.Player.transform.position.z}");
        }

        private static void UpdateNarratorMessage()
        {
            if (!NarratorManager.Singleton.IsShowing)
            {
                return;
            }
            else if (VRSystem.HandInputActive)
            {
                NarratorManager.Singleton.Toggle();
                VRSystem.ShowChar();
            }
        }

        private static void UpdatePositionDuringCutscene()
        {
            if (PlayerInCutScene)
            {
                double elapsed = Time.timeSinceLevelLoadAsDouble - PlayerCutsceneStartedAt;
                bool camActive = false;
                VRSystem.Gravity = false;
                VRSystem.MovementEnabled = false;
                if (!POVScene)
                {
                    Vrik!.enabled = false;
                    Vrik!.solver.plantFeet = false;
                    Fbbik!.enabled = true;
                    PlayerCharacter.Player.Mecanim.Animator.stabilizeFeet = false;
                }

                if (cinemachineBrain?.enabled ?? false)
                {
                    cinemachineBrain.enabled = false;
                }
                for (int i = 0; i < cutsceneCameras.Count; i++)
                {
                    var shot = cutsceneCameras[i];
                    if (elapsed >= shot.Item1 && elapsed < shot.Item2)
                    {
                        if (lastShot != i)
                        {
                            CutsceneShotCount++;
                            //works :)
                            lastShot = i;
                            //MelonLogger.Msg("new shot active -> " + i + " after " + elapsed + " seconds");
                            //MelonLogger.Msg("moving to " + shot.Item3.position);
                            //move player such that the head is where the cam would be, and the angle around the y axis is the same
                            Player.instance.transform.position = new(shot.Item3.position.x, shot.Item3.position.y - (SteamVRCamera.instance.transform.position.y - Player.instance.transform.position.y), shot.Item3.position.z);
                            //sync changes to camera
                            VRSystem.UpdateHMDPositions();
                            //not too sure if this works correctly, but seems fine?
                            VRSystem.RotatePlayerby(shot.Item3.eulerAngles.y - SteamVRCamera.instance.transform.eulerAngles.y);
                        }
                        camActive = true;
                        if (POVScene)
                        {
                            Player.instance.transform.position = new Vector3(shot.Item3.position.x, shot.Item3.position.y - (SteamVRCamera.instance.transform.position.y - Player.instance.transform.position.y), shot.Item3.position.z) + (SteamVRCamera.instance.transform.forward * 0.10f);
                        }
                        break;
                    }
                }
                //no cutscene active no more, restore control
                if (!camActive && CutsceneShotCount >= (cutsceneCameras.Count - 1))
                {
                    MelonLogger.Msg("scene ended, restoring player");
                    PlayerInCutScene = false;
                    VRSystem.Gravity = true;
                    VRSystem.MovementEnabled = true;
                    Player.instance.transform.position = PlayerCutsceneStartedPos;
                    VRSystem.UpdateHMDPositions();
                    VRSystem.RotatePlayerby(SteamVRCamera.instance.transform.eulerAngles.y - PlayerCutsceneStartedRot.y);
                    lastShot = -1;
                    CutsceneShotCount = -1;
                    if (!POVScene)
                    {
                        Fbbik!.enabled = false;
                        Vrik!.enabled = true;
                        Vrik!.solver.plantFeet = true;
                    }
                    PlayerCharacter.Player.Mecanim.Animator.stabilizeFeet = true;
                    EnableLasers();
                }
                else if ((!GameMenu.Singleton?.IsShowing ?? false) && (Laser.LeftLaser?.enabled ?? false))
                {
                    HPVR.DisableLasers();
                }
            }
        }

        public static void EnableLasers()
        {
            VRSystem.EnableLeftCollider();
            VRSystem.EnableRightCollider();
            Laser.LeftLaser.enabled = true;
            Laser.RightLaser.enabled = true;
        }

        private void CheckAndBindPlayerHandsToVRHands()
        {
            if (!createdPlayerHandTargets)
            {
                MelonLogger.Warning("Creating Player Hand IK Targets");
                CreatePlayerHandIKTargets();
                createdPlayerHandTargets = true;
                ScalePlayerToHMDHeight();
            }
        }

        private void CreateMainMenuBoundary()
        {
            colliders.Clear();
            GameObject floor = GameObject.Find("Floor");
            Material m = new(floor.GetComponent<MeshRenderer>().material);

            floor.layer = LayerMask.NameToLayer("Ground");
            floor.AddComponent<BoxCollider>().includeLayers = LayerMask.GetMask("Walls", "Ground", "Ragdolls", "InteractiveItems");

            //set up colliders around the menu area so we cannot fall off
            var border1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border1.layer = LayerMask.NameToLayer("Walls");
            border1.GetComponent<MeshRenderer>().material = m;
            border1.transform.position = new Vector3(5, 5.5f, -8);
            border1.transform.localScale = new Vector3(1, 12, 20);
            border1.name = "HPVR collider right";
            var border2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border2.layer = LayerMask.NameToLayer("Walls");
            border2.GetComponent<MeshRenderer>().material = m;
            border2.transform.position = new Vector3(-6, 5.5f, -8);
            border2.transform.localScale = new Vector3(1, 12, 20);
            border2.name = "HPVR collider left";
            var border3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border3.layer = LayerMask.NameToLayer("Walls");
            border3.GetComponent<MeshRenderer>().material = m;
            border3.transform.position = new Vector3(0, 5.5f, -14.5f);
            border3.transform.localScale = new Vector3(12, 12, 1);
            border3.name = "HPVR collider back";
            var border4 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border4.layer = LayerMask.NameToLayer("Walls");
            border4.GetComponent<MeshRenderer>().material = m;
            border4.transform.position = new Vector3(0, 5.5f, -1);
            border4.transform.localScale = new Vector3(12, 12, 1);
            border4.name = "HPVR collider front";
            var border5 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border5.layer = LayerMask.NameToLayer("Walls");
            border5.GetComponent<MeshRenderer>().material = m;
            border5.transform.position = new Vector3(-0.5f, 11, -8);
            border5.transform.localScale = new Vector3(14, 1, 20);
            border5.name = "HPVR collider top";
            var Container = new GameObject("HPVR Collider container");
            border1.transform.parent = Container.transform;
            border2.transform.parent = Container.transform;
            border3.transform.parent = Container.transform;
            border4.transform.parent = Container.transform;
            border5.transform.parent = Container.transform;
            colliders.Add(border1.GetComponent<BoxCollider>());
            colliders.Add(border2.GetComponent<BoxCollider>());
            colliders.Add(border3.GetComponent<BoxCollider>());
            colliders.Add(border4.GetComponent<BoxCollider>());
            foreach (var col in colliders)
            {
                col.includeLayers = LayerMask.GetMask("Walls", "Ground", "Ragdolls", "InteractiveItems");
            }
        }

        private void CreatePlayerHandIKTargets()
        {
            //final ik tutorial leaked here https://github.com/suweitao8/FinalIKTutorial/blob/main/Assets/Plugins/RootMotion/FinalIK

            //according to the tutorial:
            MelonLogger.Msg("Setting up VRIK Targets");
            var vriklHand = Object.Instantiate(PlayerCharacter.Player.lHand);
            if (Player.instance.leftHand != null)
            {
                vriklHand.parent = Player.instance.leftHand.GetComponent<HandPhysics>().handCollider.transform;
                vriklHand.localRotation = Quaternion.Euler(300f, 9.5654f, 69.3565f);
                vriklHand.localPosition = new(0.0138f, 0.0018f, 0.0131f);
            }

            var vrikrHand = Object.Instantiate(PlayerCharacter.Player.rHand);
            if (Player.instance.rightHand != null)
            {
                vrikrHand.parent = Player.instance.rightHand.GetComponent<HandPhysics>().handCollider.transform;
                vrikrHand.localRotation = Quaternion.Euler(300f, 345.7421f, 285.8604f);
                vrikrHand.localPosition = new(0.0007f, 0.0027f, 0.0031f);
            }

            var vrikneck = Object.Instantiate(PlayerCharacter.Player.Head);
            vrikneck.parent = Player.instance.hmdTransform;
            vrikneck.localRotation = Quaternion.Euler(0, 0, 0);
            vrikneck.localPosition = new(0, -0.05f, -0.12f);

            PlayerModelheight = PlayerCharacter.Player.Gender == Genders.Female ? 1.75f : 1.8f;
            if (vrikneck.childCount >= 7)
            {
                Object.DestroyImmediate(vrikneck.GetChild(6).gameObject);
            }

            if (vrikneck.childCount >= 6)
            {
                Object.DestroyImmediate(vrikneck.GetChild(5).gameObject);
            }

            if (vrikneck.childCount >= 5)
            {
                Object.DestroyImmediate(vrikneck.GetChild(4).gameObject);
            }

            if (vrikneck.childCount >= 4)
            {
                Object.DestroyImmediate(vrikneck.GetChild(3).gameObject);
            }

            if (vrikneck.childCount >= 3)
            {
                Object.DestroyImmediate(vrikneck.GetChild(2).gameObject);
            }

            if (vrikneck.childCount >= 2)
            {
                Object.DestroyImmediate(vrikneck.GetChild(1).gameObject);
            }

            if (vrikneck.childCount >= 1)
            {
                Object.DestroyImmediate(vrikneck.GetChild(0).gameObject);
            }

            Object.DestroyImmediate(Player.instance.hmdTransform.GetChild(5).gameObject);
            Object.DestroyImmediate(Player.instance.hmdTransform.GetChild(2).gameObject);
            Object.DestroyImmediate(Player.instance.hmdTransform.GetChild(1).gameObject);
            Object.DestroyImmediate(Player.instance.hmdTransform.GetChild(0).gameObject);

            MelonLogger.Msg("Setting up VRIK");
            PlayerCharacter.Player.FinalIK._enabled = false;
            PlayerCharacter.Player.FinalIK.BodyIK.enabled = false;

            var relaxer = PlayerCharacter.Player.lHand.parent.GetComponent<TwistRelaxer>();
            relaxer.enabled = true;
            relaxer = PlayerCharacter.Player.rHand.parent.GetComponent<TwistRelaxer>();
            relaxer.enabled = true;

            Fbbik = PlayerCharacter.Player.FinalIK.BodyIK;
            Vrik = PlayerCharacter.Player.gameObject.AddComponent<VRIK>();
            Vrik.enabled = false;
            Vrik.solver.plantFeet = true;
            Vrik.solver.locomotion.mode = IKSolverVR.Locomotion.Mode.Procedural;
            Vrik.solver.locomotion.footDistance = 0.2f;
            Vrik.solver.locomotion.angleThreshold = 30;
            Vrik.solver.spine.headTarget = vrikneck;
            if (Player.instance.leftHand != null)
            {
                Vrik.solver.leftArm.target = vriklHand;
            }
            if (Player.instance.rightHand != null)
            {
                Vrik.solver.rightArm.target = vrikrHand;
            }
            Vrik.AutoDetectReferences();
            //vrik.GuessHandOrientations();
            Vrik.enabled = true;
            Vrik.Start();
            MelonLogger.Msg("Done setting VRIK up");

            //Create interactionobject for finalik
            MelonLogger.Msg("creating left hand open copy");
            LeftHandOpen = new GameObject("lHand").transform;
            if (Player.instance.leftHand != null)
            {
                LeftHandOpen.parent = Player.instance.leftHand.transform;
            }
            LeftHandOpen.localRotation = Quaternion.Euler(290, 100, 330);
            LeftHandRootBone = PlayerCharacter.Player.lHand;
            var lCarpal1 = new GameObject("lCarpal1").transform;
            lCarpal1.parent = LeftHandOpen;
            lCarpal1.localRotation = Quaternion.Euler(0, 0, 0);
            lCarpal1.localPosition = new(-0.0159f, 0.0061f, 0.0227f);
            var lIndex1 = new GameObject("lIndex1").transform;
            lIndex1.parent = lCarpal1;
            lIndex1.localRotation = Quaternion.Euler(3.6095f, 1.1948f, 0.8308f);
            lIndex1.localPosition = new(-0.0408f, 0.0042f, 0.0384f);
            var lIndex2 = new GameObject("lIndex2").transform;
            lIndex2.parent = lIndex1;
            lIndex2.localRotation = Quaternion.Euler(8.4157f, 3.5968f, 7.6962f);
            lIndex2.localPosition = new(-0.0326f, -0.0005f, 0.0216f);
            var lIndex3 = new GameObject("lIndex3").transform;
            lIndex3.parent = lIndex2;
            lIndex3.localRotation = Quaternion.Euler(9.1338f, 3.9899f, 9.0933f);
            lIndex3.localPosition = new(-0.018f, -0.001f, 0.0105f);
            var lMid1 = new GameObject("lMid1").transform;
            lMid1.parent = lCarpal1;
            lMid1.localRotation = Quaternion.Euler(9.2008f, 3.3929f, 6.8076f);
            lMid1.localPosition = new(-0.0531f, 0.002f, 0.021f);
            var lMid2 = new GameObject("lMid2").transform;
            lMid2.parent = lMid1;
            lMid2.transform.localRotation = Quaternion.Euler(10.9773f, 4.8565f, 11.7279f);
            lMid2.transform.localPosition = new(-0.0382f, 0.0006f, 0.0201f);
            var lMid3 = new GameObject("lMid3").transform;
            lMid3.parent = lMid2;
            lMid3.localRotation = Quaternion.Euler(12.93f, 6.6297f, 16.2434f);
            lMid3.localPosition = new(-0.0218f, -0.0024f, 0.0124f);
            var lCarpal2 = new GameObject("lCarpal2").transform;
            lCarpal2.parent = LeftHandOpen;
            lCarpal2.localRotation = Quaternion.Euler(0, 0, 0);
            lCarpal2.localPosition = new(-0.0286f, -0.0003f, -0.0001f);
            var lPinky1 = new GameObject("lPinky1").transform;
            lPinky1.parent = lCarpal2;
            lPinky1.localRotation = Quaternion.Euler(9.8077f, 7.0431f, 11.084f);
            lPinky1.localPosition = new(-0.047f, -0.0065f, 0.0048f);
            var lPinky2 = new GameObject("lPinky2").transform;
            lPinky2.parent = lPinky1;
            lPinky2.localRotation = Quaternion.Euler(10.6143f, 5.7524f, 12.9547f);
            lPinky2.localPosition = new(-0.0263f, -0.0014f, 0.0087f);
            var lPinky3 = new GameObject("lPinky3").transform;
            lPinky3.parent = lPinky2;
            lPinky3.localRotation = Quaternion.Euler(11.6115f, 6.8335f, 16.9866f);
            lPinky3.localPosition = new(-0.0159f, -0.0008f, 0.0053f);
            var lRing1 = new GameObject("lRing1").transform;
            lRing1.parent = lCarpal2;
            lRing1.localRotation = Quaternion.Euler(10.9208f, 5.6854f, 11.8102f);
            lRing1.localPosition = new(-0.0439f, 0.0034f, 0.0245f);
            var lRing2 = new GameObject("lRing2").transform;
            lRing2.parent = lRing1;
            lRing2.localRotation = Quaternion.Euler(10.8787f, 5.5033f, 12.0991f);
            lRing2.localPosition = new(-0.037f, -0.0019f, 0.0149f);
            var lRing3 = new GameObject("lRing3").transform;
            lRing3.parent = lRing2;
            //maybe 6 not 66
            lRing3.localRotation = Quaternion.Euler(12.2844f, 6.7195f, 16.3946f);
            lRing3.localPosition = new(-0.0202f, -0.0013f, 0.0085f);
            var lThumb1 = new GameObject("lThumb1").transform;
            lThumb1.parent = LeftHandOpen;
            lThumb1.localRotation = Quaternion.Euler(22.8135f, 19.866f, 316.1444f);
            lThumb1.localPosition = new(0.0018f, -0.0013f, 0.0271f);
            var lThumb2 = new GameObject("lThumb2").transform;
            lThumb2.parent = lThumb1;
            lThumb2.localRotation = Quaternion.Euler(350.1626f, 0.616f, 0.7598f);
            lThumb2.localPosition = new(-0.0066f, -0f, 0.0405f);
            var lThumb3 = new GameObject("lThumb3").transform;
            lThumb3.parent = lThumb2;
            lThumb3.localRotation = Quaternion.Euler(358.9155f, 351.3624f, 2.0598f);
            lThumb3.localPosition = new(-0.0138f, -0.0061f, 0.0258f);

            MelonLogger.Msg("creating right hand open copy");
            RightHandOpen = new GameObject("rHand").transform;
            if (Player.instance.rightHand != null)
            {
                RightHandOpen.parent = Player.instance.rightHand.transform;
            }
            RightHandOpen.localRotation = Quaternion.Euler(290, 100, 330);
            RightHandRootBone = PlayerCharacter.Player.rHand;
            var rCarpal1 = new GameObject("rCarpal1").transform;
            rCarpal1.parent = RightHandOpen;
            rCarpal1.localRotation = Quaternion.Euler(0, 0, 0);
            rCarpal1.localPosition = new(0.0158f, 0.0056f, 0.0228f);
            var rIndex1 = new GameObject("rIndex1").transform;
            rIndex1.parent = rCarpal1;
            rIndex1.localRotation = Quaternion.Euler(5.7488f, 357.6187f, 356.1321f);
            rIndex1.localPosition = new(0.041f, 0.0048f, 0.0379f);
            var rIndex2 = new GameObject("rIndex2").transform;
            rIndex2.parent = rIndex1;
            rIndex2.localRotation = Quaternion.Euler(10.1488f, 355.3312f, 348.8887f);
            rIndex2.localPosition = new(0.0326f, -0.0005f, 0.0217f);
            var rIndex3 = new GameObject("rIndex3").transform;
            rIndex3.parent = rIndex2;
            rIndex3.localRotation = Quaternion.Euler(10.8349f, 354.8885f, 347.4843f);
            rIndex3.localPosition = new(0.018f, -0.001f, 0.0105f);
            var rMid1 = new GameObject("rMid1").transform;
            rMid1.parent = rCarpal1;
            rMid1.localRotation = Quaternion.Euler(7.5077f, 357.7875f, 356.568f);
            rMid1.localPosition = new(0.0533f, 0.0024f, 0.0205f);
            var rMid2 = new GameObject("rMid2").transform;
            rMid2.parent = rMid1;
            rMid2.localRotation = Quaternion.Euler(9.3358f, 356.0557f, 351.7078f);
            rMid2.localPosition = new(0.0381f, 0.0006f, 0.0202f);
            var rMid3 = new GameObject("rMid3").transform;
            rMid3.parent = rMid2;
            rMid3.transform.localRotation = Quaternion.Euler(11.3442f, 354.4087f, 347.3017f);
            rMid3.transform.localPosition = new(0.0218f, -0.0024f, 0.0125f);
            var rCarpal2 = new GameObject("rCarpal2").transform;
            rCarpal2.parent = RightHandOpen;
            rCarpal2.localRotation = Quaternion.Euler(0, 0, 0);
            rCarpal2.localPosition = new(0.0286f, 0.0003f, -0.0002f);
            var rPinky1 = new GameObject("rPinky1").transform;
            rPinky1.parent = rCarpal2;
            rPinky1.localRotation = Quaternion.Euler(9.173f, 354.1744f, 352.6472f);
            rPinky1.localPosition = new(0.0465f, -0.0071f, 0.006f);
            var rPinky2 = new GameObject("rPinky2").transform;
            rPinky2.parent = rPinky1;
            rPinky2.localRotation = Quaternion.Euler(9.7769f, 355.0669f, 350.8191f);
            rPinky2.localPosition = new(0.0263f, -0.0014f, 0.0088f);
            var rPinky3 = new GameObject("rPinky3").transform;
            rPinky3.parent = rPinky2;
            rPinky3.localRotation = Quaternion.Euler(10.8329f, 354.0421f, 346.839f);
            rPinky3.localPosition = new(0.0159f, -0.0008f, 0.0053f);
            var rRing1 = new GameObject("rRing1").transform;
            rRing1.parent = rCarpal2;
            rRing1.localRotation = Quaternion.Euler(10.0206f, 355.6122f, 351.8123f);
            rRing1.localPosition = new(0.0439f, 0.0028f, 0.0246f);
            var rRing2 = new GameObject("rRing2").transform;
            rRing2.parent = rRing1;
            rRing2.localRotation = Quaternion.Euler(34.3703f, 31.8016f, 10.1536f);
            rRing2.localPosition = new(0.037f, -0.0019f, 0.0149f);
            var rRing3 = new GameObject("rRing3").transform;
            rRing3.parent = rRing2;
            rRing3.localRotation = Quaternion.Euler(350.9023f, 31.7924f, 7.3403f);
            rRing3.localPosition = new(0.0201f, -0.0014f, 0.0085f);
            var rThumb1 = new GameObject("rThumb1").transform;
            rThumb1.parent = RightHandOpen;
            rThumb1.localRotation = Quaternion.Euler(22.9896f, 331.4776f, 28.7043f);
            rThumb1.localPosition = new(-0.0017f, -0.0012f, 0.0271f);
            var rThumb2 = new GameObject("rThumb2").transform;
            rThumb2.parent = rThumb1;
            rThumb2.localRotation = Quaternion.Euler(350.1758f, 359.5684f, 359.2524f);
            rThumb2.localPosition = new(0.0066f, 0.0002f, 0.0405f);
            var rThumb3 = new GameObject("rThumb3").transform;
            rThumb3.parent = rThumb2;
            rThumb3.localRotation = Quaternion.Euler(358.9277f, 8.5045f, 357.893f);
            rThumb3.localPosition = new(0.0138f, -0.006f, 0.0259f);

            LeftHandOpen.hideFlags = HideFlags.HideAndDontSave;
            RightHandOpen.hideFlags = HideFlags.HideAndDontSave;
            MelonLogger.Msg("Done with all VRIK setup");
        }

        private void GameMainLateStart()
        {
            ScreenFade.Singleton.enabled = true;
            ScreenFade.Singleton.FadeOut();
            MelonLogger.Msg("late start");
            GameMainLateStarted = true;
            Items.Clear();
            NPCs.Clear();
            //this one might crash so we do it last. not anymore
            MelonLogger.Msg("Setting um canvases");
            UIManager.OnSceneChange();
            SetUpInGameCanvas();

            CreateHouseBoundaryFixes();
            UpdateInteractiveItems();
            UpdateNPCs();

            var mask = LayerMask.GetMask("Default", "UI", "InteractiveItems", "InteractiveItemsHighlighted", "Ragdolls", "Ground", "Walls");
            if (Laser.LeftLaser != null)
            {
                Laser.LeftLaser.LaserMask = mask;
            }

            if (Laser.RightLaser != null)
            {
                Laser.RightLaser.LaserMask = mask;
            }

            PlayerCharacter.Player.Controller.enabled = false;
            PlayerCharacter.Player.Mecanim.Animator.stabilizeFeet = true;
            //PlayerCharacter.Player._controlManager.DeactivateMovement();
            //PlayerCharacter.Player.PuppetMaster.Puppet.gameObject.SetActive(false);

            MelonLogger.Msg("disabling Volumetric Fog");
            GameMenu.Singleton._fallbackFogGlobalVolume.SetActive(true);

            VRSystem.SyncPlayerAndHMD();

            if (VRSystem.SetUpInput)
            {
                SteamVRActions.hpvr_InteractUI.onStateUp += (state, source) => TrySkipDialogue();
                SteamVRActions.hpvr_InteractUI.onStateUp += (state, source) => UpdateDialogueResponses();
            }

            PlayerCharacter.Player.SetPlayerHeadAndEyesVisible(false);
            //PlayerCharacter.Player.HeadMesh.SetActive(false);
            //PlayerCharacter.Player.HeadMesh.SetActive(false);

            Player.instance.transform.rotation = PlayerCharacter.Player.transform.rotation;//Quaternion.AngleAxis(180, Vector3.up);
            Player.instance.transform.position = PlayerCharacter.Player.transform.position;
            MelonLogger.Msg($"Spawned player at {Player.instance.transform.position}");

            //MelonLogger.Msg("removing player colliders");
            foreach (var coll in PlayerCharacter.Player.GetColliders)
            {
                coll.gameObject.SetActive(false);
            }
            //MelonLogger.Msg("removing player colliders2");
            Transform lshldr = PlayerCharacter.Player.PlayerRootTransform.GetChild(1).FindDeepChild(PlayerCharacter.Player.Gender == Genders.Female ? "lShldrBend" : "lShldr");
            lshldr.GetChild(0).gameObject.SetActive(false);
            lshldr.GetChild(0).GetChild(0).gameObject.SetActive(false);
            Transform rshldr = PlayerCharacter.Player.PlayerRootTransform.GetChild(1).FindDeepChild(PlayerCharacter.Player.Gender == Genders.Female ? "rShldrBend" : "rShldr");
            rshldr.GetChild(0).gameObject.SetActive(false);
            rshldr.GetChild(0).GetChild(0).gameObject.SetActive(false);

            //MelonLogger.Msg("removing cinemachine");
            cinemachineBrain = Object.FindObjectOfType<CinemachineBrain>();
            //we can only disable it. if we destroy it, cutscenes arent executed correctly
            cinemachineBrain.enabled = false;
            //Object.DestroyImmediate(cinemachineBrain);

            //MelonLogger.Msg("adding height cal button");
            //add button to settings menu for height calibration
            var restart = GameObject.Instantiate(GameMenu.Singleton.Canvas.transform.GetChild(0).GetChild(0).GetChild(2).GetChild(1).gameObject);
            restart.transform.parent = GameMenu.Singleton.Canvas.transform.GetChild(0).GetChild(0).GetChild(2).transform;
            restart.transform.localScale = Vector3.one;
            restart.transform.localPosition = new(0, -320, 0);
            restart.GetComponentInChildren<Text>().text = "Recalibrate Height";
            Button button = restart.GetComponent<Button>();
            button ??= restart.GetComponentInChildren<Button>();
            button.onClick.m_PersistentCalls = new();
            button.onClick.m_Calls = new();
            button.onClick.AddListener(new Action(() =>
            {
                //MelonLogger.Msg("rescaling player height");
                if (GameMenu.Singleton?.IsShowing ?? false)
                {
                    GameMenu.Singleton?.Toggle();
                }

                HPVR.Instance?.ScalePlayerToHMDHeight();
            }));
            var background = GameMenu.Singleton.Canvas.GetComponent<RectTransform>();
            background.sizeDelta = new(700, 850);
            background.pivot = new(0.5f, 0.7f);

            RadialMenu.Singleton.add_OnBeforeThisCanvasOpens(new Action<CanvasBase>(b =>
            {
                //when we open radial from inventory we plant it where we are pointing with this
                if (InventoryUI.Singleton.IsShowing)
                {
                    RadialInteractable.SetRadialPos(Vector3.zero);
                }
            }));

            //check scene
            CutSceneManager.add_OnTryPlayCutscene(new Action<bool>((b) =>
            {
                OnCutsceneStart();
            }));

            //add listeners to the opportuinitywindow buttons (hide completed, hide missed)
            foreach (var item in OpportunityWindowManager.Singleton.Canvas.GetComponentsInChildren<Toggle>())
            {
                //MelonLogger.Msg("opp " + item.name);
                if (item.name is ("HideCompleted" or "HideFailed"))
                {
                    //MelonLogger.Msg("opp3 " + item.name);
                    item.onValueChanged.AddListener(new Action<bool>((state) =>
                    {
                        FixOpportunityWindow();
                    }));
                }
            }
            foreach (var item in OpportunityWindowManager.Singleton.Canvas.GetComponentsInChildren<Button>())
            {
                //MelonLogger.Msg("opp2 " + item.name);
                if (item.name is ("Opportunities" or "Memories"))
                {
                    //MelonLogger.Msg("opp5 " + item.name);
                    item.onClick.AddListener(new Action(() =>
                    {
                        lastOpportunityInteract = Time.timeSinceLevelLoad;
                        if (OpportunityWindowManager.Singleton._showingMemories) //toggle selection
                        {
                            OpportunityWindowManager.Singleton.ShowOpportunities();
                            FixOpportunityWindow();
                        }
                        else
                        {
                            OpportunityWindowManager.Singleton.Toggle();
                            OpportunityWindowManager.Singleton.Toggle();
                            OpportunityWindowManager.Singleton.ShowMemories();
                            var childs = OpportunityWindowManager.Singleton.Canvas.GetComponentsInChildren<UnityEngine.RectTransform>(true);
                            foreach (var child in childs)
                            {
                                child.transform.localEulerAngles = Vector3.zero;
                            }
                            UIManager.SetUpCanvas[OpportunityWindowManager.Singleton._canvas] = false;
                            //UIManager.UpdateOpportunityCanvas(OpportunityWindowManager.Singleton._canvas);
                            UIManager.Update();
                        }
                    }));
                }
            }

            //set up confirmationbox
            foreach (var element in GameMenu.Singleton.ConfirmationBox.GetComponentsInChildren<UIElement>())
            {
                //MelonLogger.Msg("making the " + element.name + " button bigger in z");
                element.depth *= 2.5f;
            }

            GameManager.add_OnGameOver(new Action(() =>
            {
                //MelonLogger.Msg("Game over");
                PlayerCharacter.Player.SetPlayerHeadAndEyesVisible(true);
                HPVR.DisableLasers();
                Vrik!.enabled = false;
                Vrik!.solver.plantFeet = false;
                Fbbik!.enabled = true;
                PlayerCharacter.Player.Mecanim.Animator.stabilizeFeet = false;
                //if (ScreenFade.Singleton != null)
                //{
                //    ScreenFade.Singleton.enabled = false;
                //}
                ScreenFade.Singleton.FadeIn();
            }));

            //foreach (var coll in Component.FindObjectsOfType<Collider>())
            //{
            //    MelonLogger.Msg($"{coll.name} - {coll.transform.position}");
            //}

            ScreenFade.Singleton?.FadeIn();
            //DebugUIPlacements();
            MelonLogger.Msg("Game started");

            static void FixOpportunityWindow()
            {
                var childs = OpportunityWindowManager.Singleton.Canvas.GetComponentsInChildren<UnityEngine.RectTransform>(true);
                foreach (var child in childs)
                {
                    child.transform.localEulerAngles = Vector3.zero;
                }
                //UIManager.SetUpCanvas[OpportunityWindowManager.Singleton._canvas] = false;
                ////UIManager.UpdateOpportunityCanvas(OpportunityWindowManager.Singleton._canvas);
                //UIManager.Update();
                Transform content = OpportunityWindowManager.Singleton._canvas.transform.GetChild(0).GetChild(1).GetChild(0).GetChild(0);
                content.parent.localPosition = new(content.parent.localPosition.x, content.parent.localPosition.y, 0);
                var count = content.GetChildCount();
                for (int i = 0; i < count; i++)
                {
                    var childRoot = content.GetChild(i);
                    if (!childRoot.name.StartsWith("Opportunity"))
                    {
                        continue;
                    }
                    childRoot.localPosition = new(childRoot.localPosition.x + 5, childRoot.localPosition.y + 5, 0);
                    //go through all quest descriptions
                    for (int j = 0; j < childRoot.GetChild(0).GetChildCount(); j++)
                    {
                        RectTransform? desc = childRoot.GetChild(0).GetChild(j).GetChild(1).GetComponent<RectTransform>();

                        desc.localScale = new(0.7f, 0.7f, 0.7f);
                        desc.parent.localScale = new(1.7f, 1.7f, 1.7f);
                        desc.parent.parent.localScale = new(0.95f, 0.95f, 0.95f);
                        desc.sizeDelta = new(390, 100);
                        desc.parent.parent.localPosition = new(-50, -55, 0); // holder
                        desc.parent.GetChild(0).localPosition = new(-210, 67, 0); //title
                        desc.parent.GetChild(2).localPosition = new(60, 67, 0); //Completed
                        desc.parent.GetChild(3).localPosition = new(60, 67, 0); //failed
                        desc.localPosition = new(-210, 45, 0); // description text
                        desc.parent.localPosition = new(215, -80 + (j * -80), 0);
                    }
                }
            }
        }

        private static void DebugUIPlacements()
        {
            foreach (var uiComponent in UIManager.UIElements)
            {
                var ui = uiComponent.gameObject.GetComponent<UIElement>();
                ui.SetDebugMesh("Floor02");
            }
        }

        private void ScalePlayerToHMDHeight()
        {
            if (Vrik == null)
            {
                return;
            }
            //float sizeF = (vrik.solver.spine.headTarget.position.y - vrik.references.root.position.y) / (vrik.references.head.position.y - vrik.references.root.position.y);
            //if (sizeF > 0.99f && sizeF < 1.01f)
            //{
            float sizeF = (Vrik.solver.spine.headTarget.position.y - Vrik.references.root.position.y) / ((Player.instance.transform.position.y + PlayerModelheight) - Vrik.references.root.position.y);
            //MelonLogger.Msg($"{Vrik.solver.spine.headTarget.position.y} {Vrik.references.root.position.y} {Player.instance.transform.position.y} {PlayerModelheight} {Vrik.references.root.position.y}");
            //MelonLogger.Msg("playermodel " + PlayerModelheight);
            //}
            PlayerCharacter.Player.SetDefaultScaleImmediately(sizeF);
            Player.instance.transform.position += new Vector3(0, 0.5f, 0);
        }

        private void SetUpDialogueCanvas()
        {
            if (Dialogue == null)
            {
                return;
            }

            if (!Dialogue.gameObject.activeInHierarchy)
            {
                return;
            }

            //MelonLogger.Msg("updating positions of dialogue UI");

            EnableLasers(); //when a dialogue triggers while theyre disabled...

            Dialogue.transform.FindDeepChild("MoveCameraReminder").gameObject.SetActive(false);
            Dialogue.transform.FindDeepChild("AvatarComponents").localPosition = new(-400, 400, 0);
            Dialogue.transform.FindDeepChild("Stats").localPosition = new(100, 400, 0);
            Dialogue.transform.FindDeepChild("NameContainer").localPosition = new(-50, 120, 0);
            Dialogue.transform.FindDeepChild("WhiteBorder").localPosition = new(0, 0, 0);

            var text = Dialogue.transform.FindDeepChild("DialogueText");
            text.localPosition = new(0, 200, 0);
            text.GetComponent<RectTransform>().sizeDelta = new(1000, 200);

            var responses = Dialogue.transform.FindDeepChild("Responses");
            responses.localPosition = new(0, 0, 0);
            responses.localEulerAngles = new(0, 0, 0);
            responses.localScale = new(1.2f, 1.2f, 0);
            responses.GetComponent<RectTransform>().sizeDelta = new(2000, 2000);

            var scrollView = Dialogue.transform.FindDeepChild("Scroll View");
            scrollView.localEulerAngles = new(0, 0, 0);
            scrollView.localScale = new(1, 1, 1);
            scrollView.localPosition = new(0, -700, 0);

            Dialogue.transform.GetChild(0).localPosition = new Vector3(0, -300, 0);
        }

        private void SetUpGraphicsSettings()
        {
            GraphicsController.Singleton.Toggle();
            GraphicsController.Singleton.AntiAliasing.Set(1);
            GraphicsController.Singleton.AmbientOcclusionQuality.Set(0);
            GraphicsController.Singleton.Bloom.Set(false);
            GraphicsController.Singleton.MotionBlur.Set(false);
            GraphicsController.Singleton.ScreenSpaceReflections.Set(false);
            GraphicsController.Singleton.VolumetricFogQuality.Set(0);
            GraphicsController.Singleton.ShadowQuality.Set(1);
            GraphicsController.Singleton.AntiAliasing.Set(AA);
            GraphicsController.Singleton.NVIDIADLSS.Set(0);
            GraphicsController.Singleton.FOVSlider.Set(75);

            GraphicsController.Singleton.ApplySettings(true);
            GraphicsController.Singleton.transform.FindDeepChild("Apply").GetComponent<Button>().onClick.Invoke();
            if (GraphicsController.Singleton.IsShowing)
            {
                GraphicsController.Singleton.Toggle();
            }
        }

        private void SetUpInGameCanvas()
        {
            foreach (var obj in Object.FindObjectsOfTypeAll(Il2CppType.Of<Canvas>()))
            {
                Canvas canvas = obj.Cast<Canvas>();
                MelonLogger.Msg("setting up " + canvas.gameObject.name);
                switch (canvas.gameObject.name)
                {
                    case "Relationship Notificatiops Canvas":
                        Transform holder = canvas.transform.GetChild(1);
                        holder.localPosition = new(-300, 220, 0);
                        holder.GetComponent<RectTransform>().sizeDelta = new(100, 100);
                        holder.GetComponent<RectTransform>().pivot = new(-2.8f, -1.7f);
                        holder.GetChild(0).localPosition = new(344, 220, 0); //text
                        holder.GetChild(1).localPosition = new(245, 220, 0); //image
                        canvas.GetComponent<RectTransform>().sizeDelta = new(1100, 1300);
                        canvas.GetComponent<RectTransform>().pivot = new(0.65f, 0.45f);
                        canvas.transform.GetChild(0).localPosition = new(-220, 290, 0); //shadow
                        goto case "GameOverCanvas";
                    case "BGCUICanvas":
                        canvas.GetComponent<RectTransform>().sizeDelta = new(900, 750);
                        var child = canvas.transform.GetChild(0);
                        child.localPosition = new(0, 450, 0);
                        child.localScale = new(1, 1, 1);
                        child.GetComponent<Image>().enabled = false;
                        child.GetChild(0).GetComponent<RectTransform>().sizeDelta = new(0, 250);
                        child.GetChild(0).GetComponent<Text>().verticalOverflow = VerticalWrapMode.Overflow;
                        child.localEulerAngles = new(-20, 0, 0);
                        goto case "GameOverCanvas";
                    case "NarrartorCanvas":
                        canvas.MoveContents(new Vector3(0, 250, 0));
                        canvas.GetComponent<RectTransform>().sizeDelta = new(1200, 1100);
                        goto case "GameOverCanvas";
                    case "OrgasmManager":
                        canvas.MoveContents(new Vector3(0, -200, 0));
                        canvas.GetComponent<RectTransform>().sizeDelta = new(1000, 1000);
                        goto case "GameOverCanvas";
                    case "CombatManager":
                        canvas.GetComponent<RectTransform>().sizeDelta = new(1200, 700);
                        goto case "GameOverCanvas";
                    case "MiniGameCanvas":
                    case "ScreenFadeCanvas":
                    case "GameOverCanvas":
                        canvas.gameObject.AddComponent<WorldSpaceOverlayUI>();
                        break;
                    default:
                        if (canvas.transform?.parent?.name is "ThrowMeter")
                        {
                            canvas.transform.localPosition = new(0, 0, 0);
                            canvas.transform.GetChild(0).localPosition = new(0, 0, 0);
                            canvas.gameObject.AddComponent<WorldSpaceOverlayUI>();
                        }
                        else if (canvas.transform?.parent?.name is "OpportunityWindow")
                        {
                            canvas.MoveContents(new Vector3(-350, 0, 0));
                            canvas.GetComponent<RectTransform>().sizeDelta *= 1.5f;
                            canvas.GetComponent<RectTransform>().localPosition = Vector3.zero;
                            canvas.GetComponent<RectTransform>().localScale = new(0.0015f, 0.0015f, 0.0015f);
                        }
                        else if (canvas.transform?.parent?.name is "InputManager2")
                        {
                            canvas.GetComponent<RectTransform>().sizeDelta *= 1.2f;
                        }
                        else if (canvas.transform?.parent?.name is "QuestPopup")
                        {
                            //canvas.transform.GetChild(0).localPosition = new Vector3(400 + 770, 500, 0);
                            //canvas.transform.GetChild(0).localScale = new(2, 2, 2);
                            //canvas.transform.GetChild(0).localEulerAngles = new(-15, 0, 0);
                            canvas.GetComponent<RectTransform>().localPosition = Vector3.zero;
                            canvas.GetComponent<RectTransform>().pivot = new(0.25f, 0.0f);
                            canvas.transform.localScale *= 1.5f;
                            QuestHandler.Singleton._displayPrefab.transform.localPosition = new Vector3(200 + 770, 500, 0);
                            QuestHandler.Singleton._displayPrefab.transform.localScale = new(3, 3, 3);
                            QuestHandler.Singleton._displayPrefab.transform.localEulerAngles = new(-15, 0, 0);
                            //QuestHandler.Singleton._displayPrefab.transform.GetChild(0).localPosition = new(0, 0, 0);
                            //QuestHandler.Singleton._displayPrefab.transform.GetChild(0).localEulerAngles = Vector3.zero;
                            var title = QuestHandler.Singleton._displayPrefab.transform.GetChild(0);
                            //MelonLogger.Msg(title.name); //is the tiles, so all good
                            title.localEulerAngles = new(0, 180, 0);
                            title.localPosition = new(80, 20, 0);
                            title.localScale = Vector3.one;
                            canvas.gameObject.AddComponent<WorldSpaceOverlayUI>();
                            canvas.sortingOrder = 1;
                        }
                        else if (canvas.transform?.parent?.name is "Messages")
                        {
                            //canvas.MoveContents(new Vector3(-260, 0, 0));
                            canvas.transform.localScale *= 1.6f;
                            canvas.GetComponent<RectTransform>().pivot = new(0.7f, 0.5f);
                            canvas.gameObject.AddComponent<WorldSpaceOverlayUI>();
                            canvas.sortingOrder = 1;
                        }
                        break;

                    //dont add to these
                    case "UIRadialMenuCanvas": //uiradial = messages, opportunity window open radial
                        UIManager.CanvasToIgnore.Add(canvas.name);
                        UIRadialMenu.Singleton.transform.FindDeepChild("Target")?.gameObject?.SetActive(false);
                        UIRadialMenu.Singleton.transform.FindDeepChild("Line")?.gameObject?.SetActive(false);
                        canvas.transform.localScale *= 1.7f;
                        goto case "UseSelectCanvas";
                    case "DebugCanvas": //debug log
                        canvas.transform.localScale *= 1.3f;
                        goto case "UseSelectCanvas";
                    case "GameMenuCanvas":
                    case "AudioSettingsCanvas":
                    case "GameplaySettingsCanvas":
                    case "GraphicsMenuCanvas":
                    case "ConsoleCanvas":
                    case "SaveCanvas":
                    case "LoadCanvas":
                    case "CameraView":
                    case "MadisonPhoneCanvas":
                        break;
                    case "DialogueCanvas":
                        Dialogue = canvas;
                        Dialogue.transform.localScale *= 1.5f;
                        //canvas.gameObject.AddComponent<WorldSpaceOverlayUI>();
                        break;
                    case "RadialMenuCanvas":
                        UIManager.CanvasToIgnore.Add(canvas.name);
                        //hook all canvas buttons
                        foreach (var button in canvas.GetComponentsInChildren<Button>())
                        {
                            button.GetComponent<UIElement>().OnSubmit += () =>
                            {
                                OnRadialButtonSubmit(button);
                            };
                        }
                        canvas.transform.localScale *= 1.5f;
                        RadialMenu.Singleton.transform.FindDeepChild("Target")?.gameObject?.SetActive(false);
                        RadialMenu.Singleton.transform.FindDeepChild("Line")?.gameObject?.SetActive(false);
                        break;
                    case "UseSelectCanvas":
                        canvas.transform.localScale *= 1.3f;
                        break;
                    case "InventoryCanvas":
                        UIManager.CanvasToIgnore.Add(canvas.name);
                        canvas.transform.localScale *= 1.3f;
                        break;
                    case "InteractionCanvas":
                        canvas.gameObject.AddComponent<WorldSpaceOverlayUI>();
                        UIManager.CanvasToIgnore.Add(canvas.name);
                        interactionCanvas = canvas;
                        break;
                }
            }
        }

        private void TryDisableMoveDuringDialogue()
        {
            if (!DialogueVisible && DialogueUI.Singleton.IsShowing)
            {
                if (DialogueSpeaker == null)
                {
                    DialogueSpeaker = DialogueUI.Singleton.CurrentSpeaker;
                    DialogueVisible = true;
                    //MelonLogger.Msg("set item and dialogue visible");
                }
                SetUpDialogueCanvas();
                VRSystem.RestrictionOrigin = DialogueSpeaker.gameObject.transform.position;
            }
            //disable movement only when far enough away
            else if (DialogueVisible && DialogueUI.Singleton.IsShowing)
            {
                if (DialogueSpeaker != null && VRSystem.MovementEnabled)
                {
                    if (DistanceEvaluator.EvaluateOne(DialogueSpeaker.gameObject, SteamVRCamera.instance.gameObject, 3f, GreaterThanLessThanEquations.GreaterThan))
                    {
                        //MelonLogger.Msg("more than 2.2f away");
                        VRSystem.MovementRestricted = true;
                    }
                }
            }
            else if (DialogueVisible && !DialogueUI.Singleton.IsShowing)
            {
                DialogueSpeaker = null;
                DialogueVisible = false;
                VRSystem.RestrictionOrigin = Vector3.zero;
                VRSystem.MovementRestricted = false;
                //MelonLogger.Msg("unset item and dialogue visibility");
            }
            else if (!DialogueVisible && !DialogueUI.Singleton.IsShowing && DialogueSpeaker != null)
            {
                DialogueSpeaker = null;
            }
        }

        private void UpdateCameraCulling()
        {
            SteamVRCamera.instance.camera.cullingMask &= ~LayerMask.GetMask("InvisibleToMainCamera");

            updatedCameraCull = true;
        }

        private void UpdateInteractionCanvas()
        {
            if (interactionCanvas == null)
            {
                return;
            }
            if (interactionCanvas.enabled)
            {
                interactionCanvas.enabled = false;
            }
        }

        private void UpdateInteractiveItems()
        {
            if (ItemManager.Singleton == null)
            {
                return;
            }

            if (ItemManager.Singleton.Items.Count == Items.Count)
            {
                return;
            }

            foreach (var item in ItemManager.Singleton.Items)
            {
                if (item == null || item.gameObject == null)
                {
                    continue;
                }
                if (!Items.Contains(item) && item.GetComponent<Interactable>() == null)
                {
                    //MelonLogger.Msg("iteminteractable checking: " + item.name + ":" + item.SpecialItemType.ToString());
                    Items.Add(item);
                    var inter = item.gameObject.AddComponent<Interactable>();
                    item.gameObject.AddComponent<RadialInteractable>();
                    inter.highlightOnHover = false;
                    inter.handFollowTransform = true;
                    inter.snapAttachEaseInTime = 0.15f;
                    inter.useHandObjectAttachmentPoint = true;
                    inter.hideHandOnAttach = false;

                    if (item.gameObject.layer == II || item.gameObject.layer == IIHighlighted)
                    {
                        //this seems to include most items for now
                        if (item.canBeGrabbed)
                        {
                            item.gameObject.AddComponent<GrabbableInteractable>();
                            //var velocity = item.gameObject.AddComponent<VelocityEstimator>();
                            //velocity.velocityAverageFrames = 5;
                            //velocity.angularVelocityAverageFrames = 11;
                            //velocity.estimateOnAwake = false;

                            //var throwable = item.gameObject.AddComponent<Throwable>();
                            //throwable.attachmentFlags = Hand.AttachmentFlags.SnapOnAttach | Hand.AttachmentFlags.DetachFromOtherHand | Hand.AttachmentFlags.ParentToHand | Hand.AttachmentFlags.TurnOnKinematic;
                            //throwable.catchingSpeedThreshold = -1;
                            //throwable.releaseVelocityStyle = ReleaseStyle.ShortEstimation;
                            //throwable.releaseVelocityTimeOffset = -0.011f;
                            //throwable.scaleReleaseVelocity = 1.1f;
                            //throwable.scaleReleaseVelocityThreshold = -1;
                            //throwable.scaleReleaseVelocityCurve = AnimationCurve.EaseInOut(0.0f, 0.1f, 1.0f, 1.0f);
                            //throwable.restoreOriginalParent = true;

                            var rigid = item.GetComponent<Rigidbody>();
                            rigid ??= item.GetComponentInChildren<Rigidbody>();
                            rigid ??= item.GetComponentInParent<Rigidbody>();
                            if (rigid != null)
                            {
                                rigid.useGravity = true;
                            }
                        }
                    }
                    if (item.GetIl2CppType() == Il2CppType.Of<Door>())
                    {
                        //MelonLogger.Msg("adding door to " + item.name);
                        item.gameObject.AddComponent<DoorPhysicsInteractable>();
                    }
                }
            }
        }

        private void UpdateNPCs()
        {
            if (CharacterManager.Singleton == null)
            {
                return;
            }

            var list = CharacterManager.GetNonPlayerCharacters();
            if (list.Count == NPCs.Count)
            {
                return;
            }

            foreach (var npc in list)
            {
                if (npc == null || npc.gameObject == null)
                {
                    continue;
                }
                if (!NPCs.Contains(npc))
                {
                    NPCs.Add(npc);
                    // MelonLogger.Msg("adding punchable to " + npc.name);
                    if (npc.gameObject.GetComponent<Interactable>() == null)
                    {
                        var inter = npc.gameObject.AddComponent<Interactable>();
                        inter.highlightOnHover = false;
                        inter.handFollowTransform = true;
                        inter.snapAttachEaseInTime = 0.15f;
                        inter.useHandObjectAttachmentPoint = true;
                        inter.hideHandOnAttach = false;
                    }
                    npc.gameObject.AddComponent<PunchableCharacter>();
                }
            }
        }

        private void UpdatePlayerHandFingerRotation()
        {
            if (LeftHandOpen == null || LeftHandRootBone == null)
            {
                return;
            }
            if (RightHandOpen == null || RightHandRootBone == null)
            {
                return;
            }

            if (GameManager.Singleton?.IsGameOver ?? false)
            {
                return;
            }

            /*player hand bone structure:
            lhand
            0-lCarpal1
              0-lindex1
                0-lindex2
                 0-lindex3
              1-lmid1
                0-lmid2
                  0-lmid3
            1-lCarpal2
              0-pinky1
                0-pinky2
                 0-pinky3
              1-ring1
                0-ring2
                  0-ring3
            2-lThumb1
              0-lThumb2
                0-lThumb3
            Player.instance.leftHand.skeleton.fingerCurls*/

            //rthumb1.rotation = default rot * Player.instance.leftHand.skeleton.thumbCurl;
            Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> leftCurls;
            try
            {
                if (Player.instance.leftHand.skeleton != null)
                {
                    leftCurls = Player.instance.leftHand.skeleton.fingerCurls;
                }
                else
                {
                    //MelonLogger.Msg("we have no skeleton for the left");
                    leftCurls = new(new float[] {
                    (SteamVRActions.hpvr_Move.delta != Vector2.zero || SteamVRActions.hpvr_GameMenu.GetState(SteamVRInputSources.LeftHand) || SteamVRActions.hpvr_Pee.state || SteamVRActions.hpvr_Masturbate.state ) ? 1 : 0,
                    SteamVRActions.hpvr_InteractUI.GetState(SteamVRInputSources.LeftHand) ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0 });
                }
            }
            catch
            {
                //MelonLogger.Msg("we have no skeleton for the left");
                leftCurls = new(new float[] {
                    (SteamVRActions.hpvr_Move.delta != Vector2.zero || SteamVRActions.hpvr_GameMenu.GetState(SteamVRInputSources.LeftHand) || SteamVRActions.hpvr_Pee.state || SteamVRActions.hpvr_Masturbate.state ) ? 1 : 0,
                    SteamVRActions.hpvr_InteractUI.GetState(SteamVRInputSources.LeftHand) ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0 });
            }
            LeftHandRootBone.GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(0).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[1]));
            LeftHandRootBone.GetChild(0).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(0).GetChild(0).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[1]));
            LeftHandRootBone.GetChild(0).GetChild(0).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(0).GetChild(0).GetChild(0).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[1]));
            LeftHandRootBone.GetChild(0).GetChild(1).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(0).GetChild(1).localEulerAngles + (leftHandFingerRotation * leftCurls[2]));
            LeftHandRootBone.GetChild(0).GetChild(1).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(0).GetChild(1).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[2]));
            LeftHandRootBone.GetChild(0).GetChild(1).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(0).GetChild(1).GetChild(0).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[2]));
            LeftHandRootBone.GetChild(1).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(1).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[4]));
            LeftHandRootBone.GetChild(1).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(1).GetChild(0).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[4]));
            LeftHandRootBone.GetChild(1).GetChild(0).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(1).GetChild(0).GetChild(0).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[4]));
            LeftHandRootBone.GetChild(1).GetChild(1).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(1).GetChild(1).localEulerAngles + (leftHandFingerRotation * leftCurls[3]));
            LeftHandRootBone.GetChild(1).GetChild(1).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(1).GetChild(1).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[3]));
            LeftHandRootBone.GetChild(1).GetChild(1).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(1).GetChild(1).GetChild(0).GetChild(0).localEulerAngles + (leftHandFingerRotation * leftCurls[3]));
            LeftHandRootBone.GetChild(2).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(2).localEulerAngles + (leftHandThumbRotation * leftCurls[0]));
            LeftHandRootBone.GetChild(2).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(2).GetChild(0).localEulerAngles + (leftHandThumbRotation * leftCurls[0]));
            LeftHandRootBone.GetChild(2).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(LeftHandOpen.GetChild(2).GetChild(0).GetChild(0).localEulerAngles + (leftHandThumbRotation * leftCurls[0]));

            Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> rightCurls;
            try
            {
                if (Player.instance.rightHand.skeleton != null)
                {
                    rightCurls = Player.instance.rightHand.skeleton.fingerCurls;
                }
                else
                {
                    //MelonLogger.Msg("we have no skeleton for the rgith");
                    rightCurls = new(new float[] {
                    (SteamVRActions.hpvr_Flash.state ||SteamVRActions.hpvr_SnapTurnLeft.state ||SteamVRActions.hpvr_SnapTurnRight.state ||SteamVRActions.hpvr_UI_Radial.state ||SteamVRActions.hpvr_Self_Radial.state ||
                    SteamVRActions.hpvr_GameMenu.GetState(SteamVRInputSources.RightHand) || SteamVRActions.hpvr_Combat.state || SteamVRActions.hpvr_Inventory.state ) ? 1 : 0,
                    SteamVRActions.hpvr_InteractUI.GetState(SteamVRInputSources.RightHand) ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0 });
                }
            }
            catch
            {
                rightCurls = new(new float[] {
                    (SteamVRActions.hpvr_Flash.state ||SteamVRActions.hpvr_SnapTurnLeft.state ||SteamVRActions.hpvr_SnapTurnRight.state ||SteamVRActions.hpvr_UI_Radial.state ||SteamVRActions.hpvr_Self_Radial.state ||
                    SteamVRActions.hpvr_GameMenu.GetState(SteamVRInputSources.RightHand) || SteamVRActions.hpvr_Combat.state || SteamVRActions.hpvr_Inventory.state ) ? 1 : 0,
                    SteamVRActions.hpvr_InteractUI.GetState(SteamVRInputSources.RightHand) ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0,
                    SteamVRActions.hpvr_Grab.state ? 1 : 0 });
            }
            RightHandRootBone.GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[1]));
            RightHandRootBone.GetChild(0).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[1]));
            RightHandRootBone.GetChild(0).GetChild(0).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(0).GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[1]));
            RightHandRootBone.GetChild(0).GetChild(1).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(1).localEulerAngles + (rightHandFingerRotation * rightCurls[2]));
            RightHandRootBone.GetChild(0).GetChild(1).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(1).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[2]));
            RightHandRootBone.GetChild(0).GetChild(1).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(1).GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[2]));
            RightHandRootBone.GetChild(1).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[4]));
            RightHandRootBone.GetChild(1).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[4]));
            RightHandRootBone.GetChild(1).GetChild(0).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(0).GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[4]));
            RightHandRootBone.GetChild(1).GetChild(1).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(1).localEulerAngles + (rightHandFingerRotation * rightCurls[3]));
            RightHandRootBone.GetChild(1).GetChild(1).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(1).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[3]));
            RightHandRootBone.GetChild(1).GetChild(1).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(0).GetChild(1).GetChild(0).GetChild(0).localEulerAngles + (rightHandFingerRotation * rightCurls[3]));
            RightHandRootBone.GetChild(2).localRotation = Quaternion.Euler(RightHandOpen.GetChild(2).localEulerAngles + (rightHandThumbRotation * rightCurls[0]));
            RightHandRootBone.GetChild(2).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(2).GetChild(0).localEulerAngles + (rightHandThumbRotation * rightCurls[0]));
            RightHandRootBone.GetChild(2).GetChild(0).GetChild(0).localRotation = Quaternion.Euler(RightHandOpen.GetChild(2).GetChild(0).GetChild(0).localEulerAngles + (rightHandThumbRotation * rightCurls[0]));
        }
    }
}