using HPVR.utils;
using HPVR.VR;
using Il2CppEekUI;
using Il2CppInterop.Runtime;
using Il2CppSimpleColorPicker.Scripts;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using Valve.VR;
using Valve.VR.InteractionSystem;
using Object = UnityEngine.Object;

namespace HPVR.UI
{
    internal static class UIManager
    {
        public static readonly HashSet<Canvas> canvasses = new();
        public static readonly HashSet<Dropdown> dropdowns = new();
        private static readonly Dictionary<Canvas, bool> SetUpCanvas = new();
        private static readonly Dictionary<Canvas, int> SetUpCanvasFrameCount = new();
        private static readonly Dictionary<Canvas, int> OldCanvasSortOrder = new();
        internal static readonly HashSet<MonoBehaviour> UIElements = new();
        public static bool UpdateUIPos = true;
        public static List<string> CanvasToIgnore = new();
        private static bool initialized = false;
        private static bool leftinitialized = false;
        private static bool setLasers = false;
        private static bool rightinitialized = false;
        internal static List<ScrollRect> scrollviews = new();

        static public void Initialize()
        {
            if (!initialized)
            {
                Player.instance.leftHand.OnHandInitialized += i =>
                {
                    Player.instance.leftHand.gameObject.AddComponent<Laser>();
                    leftinitialized = true;

                    SyncLasersToAnother();
                    MelonLogger.Msg("left hand initialized");
                };
                Player.instance.rightHand.OnHandInitialized += i =>
                {
                    Player.instance.rightHand.gameObject.AddComponent<Laser>();
                    rightinitialized = true;

                    SyncLasersToAnother();
                    MelonLogger.Msg("right hand initialized");
                };
                initialized = true;
            }
        }

        public static void Update()
        {
            UpdateUIPositions();
        }

        private static void SyncLasersToAnother()
        {
            if (!setLasers && leftinitialized && rightinitialized)
            {
                setLasers = true;
                Laser.LeftLaser.otherLaser = Laser.RightLaser;
                Laser.RightLaser.otherLaser = Laser.LeftLaser;
            }
        }

        private static void UpdateUIPositions()
        {
            if (!UpdateUIPos)
            {
                //basically everything but game main
                foreach (var canvas in canvasses)
                {
                    canvas.transform.position = new(1, 1.4f, -8.3f - (OldCanvasSortOrder[canvas] * 0.0001f));
                }
                //if (HPVR.Instance?.inMainMenu ?? false && SteamVRActions.hpvr_InteractUI.lastStateUp)
                //{
                //    CheckAndAddNewCanvasses();
                //}
            }
            else
            {
                foreach (var canvas in canvasses)
                {
                    try
                    {
                        if (canvas == null || canvas?.gameObject == null || !(canvas.gameObject?.activeInHierarchy ?? false))
                        {
                            SetUpCanvas[canvas!] = false;
                            SetUpCanvasFrameCount[canvas!] = 0;
                            continue;
                        }

                        if (!canvas.enabled || CanvasToIgnore.Contains(canvas.name))
                        {
                            SetUpCanvas[canvas] = false;
                            SetUpCanvasFrameCount[canvas] = 0;
                            continue;
                        }
                        if (canvas.sortingOrder != 0)
                        {
                            OldCanvasSortOrder[canvas] = canvas.sortingOrder;
                            canvas.sortingOrder = 0;
                        }

                        //MelonLogger.Msg("canvas " + canvas.name + " sort order: " + OldCanvasSortOrder[canvas]);
                        //move back or forth depending on canvas sort order. max is about 32k
                        int sortorder = (OldCanvasSortOrder[canvas] / 350000);
                        canvas.transform.position = SteamVRCamera.instance.transform.position + (SteamVRCamera.instance.transform.rotation * Vector3.forward * (1.6f + sortorder));
                        canvas.transform.rotation = SteamVRCamera.instance.transform.rotation;

                        //update if we got a new child after setting the first one up
                        //if (canvas.transform.parent.name == "QuestPopup")
                        //{
                        //    var content = canvas.transform.GetChild(0);
                        //    //only run when we have more than 1 child
                        //    for (int i = 1; i < content.childCount; i++)
                        //    {
                        //        MelonLogger.Msg(content.parent.parent.name + "/" + content.parent.name + "/" + content.name + "/" + content.GetChild(i).name);
                        //        content.GetChild(i).localPosition = new Vector3(200 + 700, 300 + (i * 200), 0);
                        //        content.GetChild(i).localScale = new(5, 5, 5);
                        //        content.GetChild(i).localEulerAngles = new(-20, 0, 0);
                        //        content.GetChild(i).GetChild(0).localEulerAngles = new(0, 180, 0); //title
                        //        content.GetChild(i).GetChild(0).localPosition = new(0, 0, 0); //title
                        //    }
                        //    canvas.GetComponent<RectTransform>().localPosition = Vector3.zero;
                        //}

                        if (!SetUpCanvas[canvas])
                        {
                            //if (SetUpCanvasFrameCount[canvas] < 1)
                            //{
                            //    SetUpCanvasFrameCount[canvas]++;
                            //}
                            //else
                            {
                                SetUpCanvas[canvas] = true;
                                //canvas has been active for more than x frames so we can set up all childs
                                var childs = canvas.transform.GetComponentsInChildren<RectTransform>();
                                foreach (var child in childs)
                                {
                                    child.transform.localEulerAngles = Vector3.zero;
                                }
                                if (canvas.transform.parent.name == "QuestPopup")
                                {
                                    //var content = canvas.transform.GetChild(0);
                                    //for (int i = 1; i < canvas.transform.childCount; i++)
                                    //{
                                    //    MelonLogger.Msg(canvas.transform.parent.parent.name + "/" + canvas.transform.parent.name + "/" + canvas.transform.name + "/" + canvas.transform.GetChild(i).name);
                                    //    canvas.transform.GetChild(i).localPosition = new Vector3(200 + 700, 300 + (i * 200), 0);
                                    //    canvas.transform.GetChild(i).localScale = new(5, 5, 5);
                                    //    canvas.transform.GetChild(i).localEulerAngles = new(-20, 0, 0);
                                    //    canvas.transform.GetChild(i).GetChild(0).localEulerAngles = new(0, 180, 0); //title
                                    //    canvas.transform.GetChild(i).GetChild(0).localPosition = new(0, 0, 0); //title
                                    //}
                                    //canvas.GetComponent<RectTransform>().localPosition = Vector3.zero;
                                }
                                else if (canvas.transform.parent.name == "OpportunityWindow")
                                {
                                    //get the actual content holder rect
                                    Transform content = canvas.transform.GetChild(0).GetChild(1).GetChild(0).GetChild(0);
                                    var count = content.GetChildCount();
                                    for (int i = 0; i < count; i++)
                                    {
                                        var childRoot = content.GetChild(i);
                                        if (!childRoot.name.StartsWith("Opportunity"))
                                        {
                                            continue;
                                        }
                                        //go through all quest descriptions
                                        for (int j = 0; j < childRoot.GetChild(0).GetChildCount(); j++)
                                        {
                                            RectTransform? desc = childRoot.GetChild(0).GetChild(j).GetChild(1).GetComponent<RectTransform>();

                                            desc.sizeDelta = new(390, 100);
                                            desc.transform.localScale = new(0.7f, 0.7f, 0.7f);
                                            desc.transform.parent.localScale = new(1.7f, 1.7f, 1.7f);
                                            //desc.transform.parent.parent.localPosition = new(-180, -55, 0);
                                            desc.transform.parent.GetChild(0).localPosition = new(0, 67, 0);
                                            desc.transform.parent.localPosition = new(0, -80 + (j * -80), 0);
                                            desc.transform.localPosition = new(0, -40, 0);
                                            desc.transform.parent.parent.localPosition = new(-50, -55, 0);
                                            desc.transform.parent.parent.localScale = new(0.95f, 0.95f, 0.95f);
                                            //desc.pivot
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        MelonLogger.Msg("caught exception trying to fix " + canvas?.name);
                        MelonLogger.Error(e);
                        continue;
                    }
                }
            }
        }

        public static void OnSceneChange()
        {
            canvasses.Clear();
            UIElements.Clear();
            SetUpCanvas.Clear();
            dropdowns.Clear();
            scrollviews.Clear();
            SetUpCanvasFrameCount.Clear();
            //only move ui which is notr already world space
            //set scale to 0.001 for all axis
            //set about 1.7 units in front of the vr cam
            CheckAndAddNewCanvasses();
            UpdateUIPositions();

            //see simplecolorpicker 
            SetUpUIObjectsOfType<ScrollRect>();
            SetUpUIObjectsOfType<Dropdown.DropdownItem>();
            SetUpUIObjectsOfType<TMP_Dropdown.DropdownItem>();
            SetUpUIObjectsOfType<Selectable>();
            SetUpUIObjectsOfType<PaletteGradient>();

            //just save the references to the scrollrects for later
            foreach (var obj in Object.FindObjectsOfTypeAll(Il2CppType.Of<ScrollRect>()))
            {
                scrollviews.Add(obj.Cast<ScrollRect>());
            }
            foreach (var obj in Object.FindObjectsOfTypeAll(Il2CppType.Of<Dropdown>()))
            {
                dropdowns.Add(obj.Cast<Dropdown>());
            }
        }

        private static void CheckAndAddNewCanvasses()
        {
            foreach (var gameObject in GameObject.FindObjectsOfTypeAll(Il2CppType.Of<Canvas>()))
            {
                var canvas = gameObject.TryCast<Canvas>();
                if (canvas == null || gameObject.hideFlags != HideFlags.None)
                {
                    //MelonLogger.Msg(gameObject.name + " " + ((int)gameObject.hideFlags));
                    continue;
                }

                if (canvasses.Contains(canvas))
                {
                    continue;
                }

                //MelonLogger.Msg(canvas.name + " original Position and scale" + canvas.transform.position.ToString() + " - " + canvas.transform.localScale.ToString());

                if (canvas.transform.localScale == Vector3.zero)
                {
                    canvas.transform.localScale = Vector3.one;
                }

                switch (canvas.renderMode)
                {
                    case RenderMode.WorldSpace:
                        continue;
                    case RenderMode.ScreenSpaceCamera:
                        canvas.transform.localScale *= 0.02f;
                        break;
                    default:
                        if (canvas.name == "ScreenFadeCanvas")
                        {
                            canvas.transform.localScale *= 0.01f;
                            canvas.transform.position = new(0.65f, 0, 3.45f);
                        }
                        else
                        {
                            canvas.transform.localScale *= 0.001f;
                        }
                        break;
                }

                canvas.renderMode = RenderMode.WorldSpace;
                //MelonLogger.Msg("canvas " + canvas.name + " sort order " + canvas.sortingOrder);
                OldCanvasSortOrder.Add(canvas, canvas.sortingOrder);
                canvas.sortingOrder = 0;
                if (!CanvasToIgnore.Contains(canvas.name))
                {
                    canvasses.Add(canvas);
                    SetUpCanvas[canvas] = false;
                    SetUpCanvasFrameCount[canvas] = 0;
                }
            }
        }

        private static void SetUpUIObjectsOfType<T>() where T : MonoBehaviour
        {
            foreach (var obj in Object.FindObjectsOfTypeAll(Il2CppType.Of<T>()))
            {
                var uiComponent = obj.TryCast<T>();
                if (uiComponent?.gameObject?.hideFlags != HideFlags.None)
                { continue; }

                if (UIElements.Contains(uiComponent))
                { continue; }

                UIElements.Add(uiComponent);

                var inter = uiComponent.gameObject.AddComponent<Interactable>();
                inter.highlightOnHover = false;
                inter.handFollowTransform = false;
                inter.snapAttachEaseInTime = 0.15f;
                inter.useHandObjectAttachmentPoint = false;

                var ui = uiComponent.gameObject.AddComponent<UIElement>();
                //if (HPVR.Instance?.inMainMenu ?? false)
                //{
                //    ui.SetDebugMesh("Floor");
                //}
                //else if (HPVR.Instance?.inGameMain ?? false)
                //{
                //    //var ui = uiComponent.gameObject.AddComponent<UIElement>();
                //    //ui.SetDebugMesh("Floor02");
                //}
            }
        }

        //void SimpleColorPicker.Scripts.PaletteGradient$$OnPointerDown
        //                (SimpleColorPicker_Scripts_PaletteGradient_o* __this,
        //                UnityEngine_EventSystems_PointerEventData_o* eventData, MethodInfo* method)
        //{
        //    code* pcVar1;
        //    UnityEngine_Vector2_Fields screenPoint;
        //    bool isInRectangle;
        //    int32_t canvasrenderMode;
        //    UnityEngine_RectTransform_o* rect;
        //    UnityEngine_Camera_o* cam;
        //    UnityEngine_Vector2_Fields position;
        //    UnityEngine_Canvas_o* canvas;
        //    SimpleColorPicker_Scripts_ColorJoystick_o* colorJoystick;

        //    position.x = 0.0;
        //    position.y = 0.0;
        //    rect = UnityEngine.Component.GetComponent<RectTransform>());
        //    if (eventData != null)
        //    {
        //        canvas = (__this->fields).Canvas;
        //        screenPoint = (eventData->fields)._position_k__BackingField.fields;
        //        if (canvas != null)
        //        {
        //            canvasrenderMode = UnityEngine.Canvas$$get_renderMode(canvas, (MethodInfo*)0x0);
        //            if (canvasrenderMode == 1)
        //            {
        //                cam = UnityEngine.Camera$$get_main((MethodInfo*)0x0);
        //            }
        //            else
        //            {
        //                cam = (UnityEngine_Camera_o*)0x0;
        //            }
        //            
        //            isInRectangle =
        //                    UnityEngine.RectTransformUtility$$ScreenPointToLocalPointInRectangle
        //                            (rect, (UnityEngine_Vector2_o)screenPoint, cam, (UnityEngine_Vector2_o*)&position
        //                            , (MethodInfo*)0x0);
        //            if (isInRectangle)
        //            {
        //                colorJoystick = (__this->fields).ColorJoystick;
        //                if (colorJoystick == null)
        //                    goto LAB_1806cc252;
        //                SimpleColorPicker.Scripts.ColorJoystick$$OnDrag(colorJoystick, eventData, (MethodInfo*)0x0);
        //            }
        //            return;
        //        }
        //    }
        //LAB_1806cc252:
        //    FUN_180396d50();
        //    pcVar1 = (code*)swi(3);
        //    (*pcVar1)();
        //    return;
        //}

        //void SimpleColorPicker.Scripts.PaletteGradient$$OnDrag
        //                (SimpleColorPicker_Scripts_PaletteGradient_o* __this,
        //                UnityEngine_EventSystems_PointerEventData_o* eventData, MethodInfo* method)
        //{
        //    code* pcVar1;
        //    SimpleColorPicker_Scripts_ColorJoystick_o* colorJoystick;

        //    colorJoystick = (__this->fields).ColorJoystick;
        //    if (colorJoystick != null)
        //    {
        //        SimpleColorPicker.Scripts.ColorJoystick$$OnDrag(colorJoystick, eventData, (MethodInfo*)0x0);
        //        return;
        //    }
        //    FUN_180396d50();
        //    pcVar1 = (code*)swi(3);
        //    (*pcVar1)();
        //    return;
        //}

        //void SimpleColorPicker.Scripts.ColorJoystick$$OnDrag

        //                (SimpleColorPicker_Scripts_ColorJoystick_o* __this,
        //                UnityEngine_EventSystems_PointerEventData_o* eventData, MethodInfo* method)

        //{
        //    code* pcVar1;
        //    UnityEngine_Vector2_Fields screenPoint;
        //    undefined8 uVar2;
        //    undefined8 uVar3;
        //    bool inRectPlane;
        //    int32_t canvasRenderMode;
        //    int iVar4;
        //    int iVar5;
        //    int iVar6;
        //    int iVar7;
        //    UnityEngine_Camera_o* cam;
        //    UnityEngine_Rect_o* Rect;
        //    UnityEngine_Transform_o* transform;
        //    UnityEngine_Color_o* color;
        //    float H;
        //    float SumMin;
        //    UnityEngine_Vector2_o eventPosition;
        //    UnityEngine_Rect_o Newrect[6];
        //    UnityEngine_Canvas_o* Canvas;
        //    SimpleColorPicker_Scripts_ColorPicker_o* ColorPickerScript;
        //    SimpleColorPicker_Scripts_ColorSlider_o* ColorSliderScript;
        //    UnityEngine_UI_Slider_o* ColorSliderSlider;
        //    UnityEngine_Texture2D_o* Tex2D;
        //    float eventX;
        //    float floatVal;
        //    UnityEngine_RectTransform_o* rectTransform;
        //    float rectheight;

        //    if (DAT_183a97ecd == '\0')
        //    {
        //        thunk_FUN_1803888b0(&UnityEngine.RectTransformUtility_TypeInfo);
        //        DAT_183a97ecd = '\x01';
        //    }
        //    rectTransform = (__this->fields).RectTransform;
        //    eventPosition.fields.x = 0.0;
        //    eventPosition.fields.y = 0.0;
        //    if (eventData != (UnityEngine_EventSystems_PointerEventData_o*)0x0)
        //    {
        //        Canvas = (__this->fields).Canvas;
        //        screenPoint = (eventData->fields)._position_k__BackingField.fields;
        //        if (Canvas != (UnityEngine_Canvas_o*)0x0)
        //        {
        //            canvasRenderMode = UnityEngine.Canvas$$get_renderMode(Canvas, (MethodInfo*)0x0);
        //            if (canvasRenderMode == 1)
        //            {
        //                cam = UnityEngine.Camera$$get_main((MethodInfo*)0x0);
        //            }
        //            else
        //            {
        //                cam = (UnityEngine_Camera_o*)0x0;
        //            }
        //            if ((UnityEngine.RectTransformUtility_TypeInfo->_2).cctor_finished == 0)
        //            {
        //                il2cpp_runtime_class_init();
        //            }
        //            inRectPlane = UnityEngine.RectTransformUtility$$ScreenPointToLocalPointInRectangle
        //                                    (rectTransform, (UnityEngine_Vector2_o)screenPoint, cam, &eventPosition,
        //                                        (MethodInfo*)0x0);
        //            floatVal = eventPosition.fields.x;
        //            if (!inRectPlane)
        //            {
        //                return;
        //            }
        //            rectTransform = (__this->fields).RectTransform;
        //            if (rectTransform != (UnityEngine_RectTransform_o*)0x0)
        //            {
        //                Rect = UnityEngine.RectTransform$$get_rect(Newrect, rectTransform, (MethodInfo*)0x0);
        //                SumMin = eventPosition.fields.y;
        //                eventX = (Rect->fields).m_XMin;
        //                eventPosition.fields.x = floatVal;
        //                if (floatVal <= eventX)
        //                {
        //                    eventPosition.fields.x = eventX;
        //                }
        //                rectTransform = (__this->fields).RectTransform;
        //                if (rectTransform != (UnityEngine_RectTransform_o*)0x0)
        //                {
        //                    Rect = UnityEngine.RectTransform$$get_rect(Newrect, rectTransform, (MethodInfo*)0x0);
        //                    eventX = eventPosition.fields.x;
        //                    floatVal = (Rect->fields).m_YMin;
        //                    eventPosition.fields.y = SumMin;
        //                    if (SumMin <= floatVal)
        //                    {
        //                        eventPosition.fields.y = floatVal;
        //                    }
        //                    rectTransform = (__this->fields).RectTransform;
        //                    if (rectTransform != (UnityEngine_RectTransform_o*)0x0)
        //                    {
        //                        Rect = UnityEngine.RectTransform$$get_rect(Newrect, rectTransform, (MethodInfo*)0x0);
        //                        floatVal = eventPosition.fields.y;
        //                        SumMin = (Rect->fields).m_Width + (Rect->fields).m_XMin;
        //                        eventPosition.fields.x = eventX;
        //                        if (SumMin <= eventX)
        //                        {
        //                            eventPosition.fields.x = SumMin;
        //                        }
        //                        rectTransform = (__this->fields).RectTransform;
        //                        if (rectTransform != (UnityEngine_RectTransform_o*)0x0)
        //                        {
        //                            Rect = UnityEngine.RectTransform$$get_rect(Newrect, rectTransform, (MethodInfo*)0x0);
        //                            eventX = (Rect->fields).m_Height + (Rect->fields).m_YMin;
        //                            eventPosition.fields.y = floatVal;
        //                            if (eventX <= floatVal)
        //                            {
        //                                eventPosition.fields.y = eventX;
        //                            }
        //                            transform = UnityEngine.Component$$get_transform
        //                                                    ((UnityEngine_Component_o*)__this, (MethodInfo*)0x0);
        //                            if (transform != (UnityEngine_Transform_o*)0x0)
        //                            {
        //                                Newrect[0].fields.m_YMin = eventPosition.fields.y;
        //                                Newrect[0].fields.m_XMin = eventPosition.fields.x;
        //                                Newrect[0].fields.m_Width = 0.0;
        //                                UnityEngine.Transform$$set_localPosition
        //                                            (transform, (UnityEngine_Vector3_o*)Newrect, (MethodInfo*)0x0);
        //                                floatVal = eventPosition.fields.x;
        //                                ColorPickerScript = (__this->fields).ColorPicker;
        //                                if (ColorPickerScript != (SimpleColorPicker_Scripts_ColorPicker_o*)0x0)
        //                                {
        //                                    rectTransform = (__this->fields).RectTransform;
        //                                    Tex2D = (ColorPickerScript->fields).Texture;
        //                                    if (rectTransform != (UnityEngine_RectTransform_o*)0x0)
        //                                    {
        //                                        Rect = UnityEngine.RectTransform$$get_rect
        //                                                            (Newrect, rectTransform, (MethodInfo*)0x0);
        //                                        eventX = (Rect->fields).m_Width;
        //                                        if (Tex2D != (UnityEngine_Texture2D_o*)0x0)
        //                                        {
        //                                            iVar4 = (*(Tex2D->klass->vtable)._5_get_width.methodPtr)
        //                                                                (Tex2D, (Tex2D->klass->vtable)._5_get_width.method);
        //                                            SumMin = eventPosition.fields.y;
        //                                            rectTransform = (__this->fields).RectTransform;
        //                                            if (rectTransform != (UnityEngine_RectTransform_o*)0x0)
        //                                            {
        //                                                Rect = UnityEngine.RectTransform$$get_rect
        //                                                                    (Newrect, rectTransform, (MethodInfo*)0x0);
        //                                                rectheight = (Rect->fields).m_Height;
        //                                                iVar5 = (*(Tex2D->klass->vtable)._7_get_height.methodPtr)
        //                                                                    (Tex2D, (Tex2D->klass->vtable)._7_get_height.method);
        //                                                ColorPickerScript = (__this->fields).ColorPicker;
        //                                                if (((ColorPickerScript != (SimpleColorPicker_Scripts_ColorPicker_o*)0x0)
        //                                                    && (ColorSliderScript = (ColorPickerScript->fields).H,
        //                                                        ColorSliderScript != (SimpleColorPicker_Scripts_ColorSlider_o*)0x0))
        //                                                    && (ColorSliderSlider = (ColorSliderScript->fields).Slider,
        //                                                        ColorSliderSlider != (UnityEngine_UI_Slider_o*)0x0))
        //                                                {
        //                                                    H = (float)(*(ColorSliderSlider->klass->vtable)._46_get_value.methodPtr)
        //                                                                            (ColorSliderSlider,
        //                                                                            (ColorSliderSlider->klass->vtable)._46_get_value.
        //                                                                            method);
        //                                                    iVar6 = (*(Tex2D->klass->vtable)._5_get_width.methodPtr)
        //                                                                        (Tex2D, (Tex2D->klass->vtable)._5_get_width.method);
        //                                                    iVar7 = (*(Tex2D->klass->vtable)._7_get_height.methodPtr)
        //                                                                        (Tex2D, (Tex2D->klass->vtable)._7_get_height.method);
        //                                                    color = UnityEngine.Color$$HSVToRGB
        //                                                                        ((UnityEngine_Color_o*)Newrect, H,
        //                                                                        ((floatVal / eventX) * (float)iVar4) / (float)iVar6,
        //                                                                        ((SumMin / rectheight) * (float)iVar5) / (float)iVar7,
        //                                                                        true, (MethodInfo*)0x0);
        //                                                    uVar3._0_4_ = (color->fields).r;
        //                                                    uVar3._4_4_ = (color->fields).g;
        //                                                    uVar2._0_4_ = (color->fields).r;
        //                                                    uVar2._4_4_ = (color->fields).g;
        //                                                    floatVal = (color->fields).b;
        //                                                    ColorPickerScript = (__this->fields).ColorPicker;
        //                                                    if (((ColorPickerScript != (SimpleColorPicker_Scripts_ColorPicker_o*)0x0)
        //                                                        && (ColorSliderScript = (ColorPickerScript->fields).A,
        //                                                            ColorSliderScript != (SimpleColorPicker_Scripts_ColorSlider_o*)0x0
        //                                                            )) && (ColorSliderSlider = (ColorSliderScript->fields).Slider,
        //                                                                    ColorSliderSlider != (UnityEngine_UI_Slider_o*)0x0))
        //                                                    {
        //                                                        Newrect[0].fields.m_Height =
        //                                                                (float)(*(ColorSliderSlider->klass->vtable)._46_get_value.methodPtr
        //                                                                    )(ColorSliderSlider,
        //                                                                        (ColorSliderSlider->klass->vtable)._46_get_value.method);
        //                                                        ColorPickerScript = (__this->fields).ColorPicker;
        //                                                        Newrect[0].fields._0_8_ = uVar2;
        //                                                        Newrect[0].fields.m_Width = floatVal;
        //                                                        if (ColorPickerScript != (SimpleColorPicker_Scripts_ColorPicker_o*)0x0)
        //                                                        {
        //                                                            Newrect[0].fields._0_8_ = uVar3;
        //                                                            SimpleColorPicker.Scripts.ColorPicker$$SetColor
        //                                                                        (ColorPickerScript, (UnityEngine_Color_o*)Newrect, false, true
        //                                                                        , true, true, (MethodInfo*)0x0);
        //                                                            return;
        //                                                        }
        //                                                    }
        //                                                }
        //                                            }
        //                                        }
        //                                    }
        //                                }
        //                            }
        //                        }
        //                    }
        //                }
        //            }
        //        }
        //    }
        //    FUN_180396d50();
        //    pcVar1 = (code*)swi(3);
        //    (*pcVar1)();
        //    return;
        //}

        //todo for the color picker it seems we just want to call the colorjoysticks ondrag ourselfs
        //if the position is right it should be fine, seems we send the wrong coordinates
        //we already have to translate the hit coords into the local points for the object beforehand

    }
}
