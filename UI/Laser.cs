using Il2CppEekUI;
using Il2CppInterop.Runtime.Injection;
using Il2CppRootMotion.Dynamics;
using MelonLoader;
using System.Diagnostics.Metrics;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Valve.VR;
using Valve.VR.InteractionSystem;

namespace HPVR.UI
{
    [RegisterTypeInIl2Cpp]
    internal class Laser : MonoBehaviour
    {
#nullable disable
        Hand hand;
        public Transform LaserBeam;
        public Interactable pointingAt;
        Transform hitPoint;
        public Transform LaserRoot;
        public static Laser LeftLaser { get; private set; }
        public static Laser RightLaser { get; private set; }
#nullable restore
        int sign;
        public RaycastHit LastHit;
        bool justEntered = false;
        public int LaserMask = LayerMask.GetMask("Default", "UI", "InteractiveItems", "InteractiveItemsHighlighted", "Ragdolls", "Ground", "Walls");
        public static readonly int DefaultLaserMask = LayerMask.GetMask("Default", "UI", "Ragdolls", "InteractiveItems", "InteractiveItemsHighlighted");
        internal Laser? otherLaser;

        public static Interactable? PointingAt => LeftLaser?.pointingAt ?? RightLaser?.pointingAt ?? null;

        protected void Awake()
        {
            hand = this.GetComponent<Hand>();
            if (hand == null)
            {
                return;
            }
            sign = hand.handType == SteamVRInputSources.LeftHand ? -1 : 1;
            if (hand.handType == SteamVRInputSources.LeftHand)
            {
                LeftLaser = this;
            }
            else if (hand.handType == SteamVRInputSources.RightHand)
            {
                RightLaser = this;
            }

            //rootgo is attached to hand root, rootgo.forward is forward out of the fingers. more or less
            var laserRootGO = new GameObject("LaserRoot");
            laserRootGO.transform.parent = hand.skeleton.GetBone((int)SteamVRSkeletonJointIndexEnum.root).parent;
            LaserRoot = laserRootGO.transform;
            ResetLaserStartPosition();

            var laserBeamGO = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DontDestroyOnLoad(laserBeamGO);
            laserBeamGO.transform.parent = laserRootGO.transform;
            laserBeamGO.transform.localScale = new(0.004f, 2, 0.004f);
            laserBeamGO.transform.localPosition = new(0, 0, 2);
            laserBeamGO.transform.localEulerAngles = new(90, 0, 0);
            laserBeamGO.name = name + " LaserPointer";

            var hitGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DontDestroyOnLoad(hitGO);
            hitGO.name = name + " LaserHit";
            hitGO.transform.parent = LaserRoot;
            hitPoint = hitGO.transform;
            hitPoint.localScale = new(0.01f, 0.01f, 0.01f);

            var renderer = laserBeamGO.GetComponent<MeshRenderer>();
            renderer.material.shader = Shader.Find("HDRP/Lit");
            var beammaterial = new Material(renderer.material)
            {
                color = new Color(1, 0, 0.6666f, 0.1490f)
            };
            beammaterial.SetInt("_EnableBlendModePreserveSpecularLighting", 1);
            beammaterial.SetInt("_EnableFogOnTransparent", 1);
            beammaterial.SetFloat("_Smoothness", 0.85f);
            HDMaterial.SetSurfaceType(beammaterial, true);
            HDMaterial.SetUseEmissiveIntensity(beammaterial, true);
            HDMaterial.SetEmissiveColor(beammaterial, new Color(1, 0, 0.6666f));
            HDMaterial.SetEmissiveIntensity(beammaterial, 200, EmissiveIntensityUnit.Nits);
            HDMaterial.SetRenderingPass(beammaterial, HDMaterial.RenderingPass.Default);
            beammaterial.shader = beammaterial.shader;
            HDMaterial.ValidateMaterial(beammaterial);
            renderer.material = beammaterial;

            var hitRenderer = hitPoint.GetComponent<MeshRenderer>();
            hitRenderer.material.shader = Shader.Find("HDRP/Lit");
            var hitMaterial = new Material(hitRenderer.material)
            {
                color = new Color(1, 0, 0.6666f, 0.1490f)
            };
            hitMaterial.SetInt("_EnableBlendModePreserveSpecularLighting", 1);
            hitMaterial.SetInt("_EnableFogOnTransparent", 1);
            hitMaterial.SetFloat("_Smoothness", 0.85f);
            HDMaterial.SetSurfaceType(hitMaterial, true);
            HDMaterial.SetUseEmissiveIntensity(hitMaterial, true);
            HDMaterial.SetEmissiveColor(hitMaterial, new Color(1, 0, 0.6666f));
            HDMaterial.SetEmissiveIntensity(hitMaterial, 200, EmissiveIntensityUnit.Nits);
            HDMaterial.SetRenderingPass(hitMaterial, HDMaterial.RenderingPass.Default);
            hitMaterial.shader = hitMaterial.shader;
            HDMaterial.ValidateMaterial(hitMaterial);
            hitRenderer.material = hitMaterial;

            DestroyImmediate(laserBeamGO.GetComponent<CapsuleCollider>());
            DestroyImmediate(hitPoint.GetComponent<SphereCollider>());

            laserBeamGO.SetActive(false);
            hitPoint.gameObject.SetActive(false);
            LaserBeam = laserBeamGO.transform;
        }

        public void ResetLaserStartPosition()
        {
            if (LaserRoot != null && !LaserRoot.WasCollected && hand?.skeleton != null)
            {
                LaserRoot.localPosition = new Vector3(sign * 0.04f, -0.043f, 0);
                LaserRoot.localEulerAngles = new Vector3(50, sign * -5, 0);
            }
        }

        //public void SetLaserStartPosition(Vector3 pos, Vector3 rot)
        //{
        //    if (LaserRoot != null && !LaserRoot.WasCollected && hand?.skeleton != null)
        //    {
        //        LaserRoot.localPosition = pos;
        //        LaserRoot.localEulerAngles = rot;
        //    }
        //}

        protected void Update()
        {
            if (hand == null)
            {
                Awake();
                return;
            }
            if (!enabled || LaserRoot == null || otherLaser == null || LaserBeam == null || hitPoint == null)
            {
                return;
            }

            if (hand?.hoverLocked ?? false)
            {
                NoLasers();
                return;
            }
            if (otherLaser.pointingAt != null)
            {
                NoHit();
                return;
            }

            try
            {
                if (Physics.Raycast(LaserRoot.position, LaserRoot.forward, out var hit, 3f, LaserMask))
                {
                    var interact = hit.transform?.GetComponent<Interactable>();
                    interact ??= hit.transform?.GetComponentInParent<Interactable>();
                    interact ??= hit.transform?.GetComponentInChildren<Interactable>();

                    //MelonLogger.Msg("hit " + hit.transform?.name);

                    //may be a character
                    if (interact == null && hit.transform?.GetComponentInParent<PuppetMaster>() != null)
                    {
                        var trans = hit.transform;
                        int i = 0;
                        while (trans.parent != null && i++ < 10)
                        {
                            trans = trans.parent;
                        }
                        interact = trans.GetComponentInChildren<Interactable>();
                    }

                    if (interact == null)
                    {
                        NoHit();

                        CheckRadialShouldShow();
                        return;
                    }

                    //we do hit the buttons at this point...
                    //MelonLogger.Msg("getting maybe ui");
                    if (hand?.hoveringInteractable != interact && hand != null)
                    {
                        justEntered = true;
                        interact.WasSetByHand = false;
                        hand.hoveringInteractable = interact;
                    }
                    pointingAt = interact;

                    hitPoint.position = hit.point;
                    LastHit = hit;
                    if (hand?.ObjectIsAttached(interact.gameObject) ?? false)
                    {
                        //MelonLogger.Msg("deactivate because attached");
                        NoLasers();
                    }
                    else
                    {
                        //MelonLogger.Msg("set laser");
                        LaserBeam.localScale = new(0.005f, hit.distance / 2, 0.005f);
                        LaserBeam.localPosition = new(0, 0, (hit.distance / 2));
                        LaserBeam.gameObject.SetActive(true);
                        hitPoint.gameObject.SetActive(true);
                    }

                    var ui = pointingAt?.GetComponent<UIElement>();
                    if (ui != null)
                    {
                        if (hand?.otherHand?.hoveringInteractable == null)
                        {
                            var screenHit = WorldToUISpace(ui.canvas, hit.point);
                            //var coll = hit.transform.GetComponent<Collider>();
                            //MelonLogger.Msg(screenHit.ToString() + " " + hit.point.ToString() + " " + coll.bounds.center + " " + coll.bounds.min + " " + coll.bounds.max);
                            if (justEntered)
                            {
                                justEntered = false;
                                //if (ui.dropdown != null)
                                //{
                                //    var canvas = ui.GetComponentInChildren<Canvas>();
                                //    if (canvas != null)
                                //    {
                                //        canvas.sortingOrder = 0;
                                //    }
                                //}
                                hand?.hoveringInteractable.OnHandHoverBeginInternal(hand, screenHit, true);
                            }
                            hand?.hoveringInteractable.HandHoverUpdateInternal(hand, screenHit, true);
                        }
                    }
                }
                else
                {
                    NoHit();
                    CheckRadialShouldShow();
                }
            }
            catch { }
        }

        public void NoLasers()
        {
            if (hand.skeleton != null)
            {
                LaserBeam?.gameObject?.SetActive(false);
                hitPoint?.gameObject?.SetActive(false);
            }
        }

        private void NoHit()
        {
            if (hand == null)
            {
                return;
            }
            if (!hand.IsHoveredByHand)
            {
                hand.hoveringInteractable = null;
            }
            pointingAt = null;
            LastHit = new();
            NoLasers();
        }

        private void CheckRadialShouldShow()
        {
            if (((hand.uiInteractAction != null && hand.uiInteractAction.GetStateDown(hand.handType)) ||
                (hand.otherHand?.uiInteractAction != null && hand.otherHand.uiInteractAction.GetStateDown(hand.otherHand.handType)))
                && otherLaser?.pointingAt == null)
            {
                if ((HPVR.Instance?.inGameMain ?? false)
                    && (RadialMenu.Singleton?.IsShowing ?? false))
                {
                    //MelonLogger.Msg("make radial go away");
                    RadialMenu.Singleton?.Toggle();
                }
                else if (HPVR.Instance?.inMainMenu ?? false)
                {
                    foreach (var dropdo in UIManager.dropdowns)
                    {
                        dropdo?.Hide();
                    }
                }
            }
        }

        public static Vector3 WorldToUISpace(Canvas parentCanvas, Vector3 worldPos) => parentCanvas?.transform?.InverseTransformPoint(worldPos) ?? Vector3.zero;
    }
}
