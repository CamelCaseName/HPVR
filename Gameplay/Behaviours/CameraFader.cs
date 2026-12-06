using Il2CppEekCharacterEngine.Interface;
using Il2CppInterop.Runtime.Injection;
using MelonLoader;
using UnityEngine;
using Valve.VR;

namespace HPVR.Gameplay.Behaviours
{
    [RegisterTypeInIl2Cpp()]
    public class CameraFader : MonoBehaviour
    {
        private readonly List<Collider> colliders = new();
        private readonly List<Collision> collisions = new();
        private bool inFade = false;

        protected void OnCollisionEnter(Collision other)
        {
            MelonLogger.Msg(other.transform.name + " " + other.transform.gameObject.layer);
            collisions.Add(other);
        }

        protected void OnCollisionExit(Collision other)
        {
            collisions.Remove(other);
        }

        protected void OnUpdate()
        {
            if (colliders.Count > 0 || collisions.Count > 0)
            {
                if (!inFade)
                {
                    //todo add fade back in, use HP fade as it works :D
                    MelonLogger.Msg("start fade");
                    inFade = true;
                    ScreenFade.Singleton?.FadeIn();
                    //SteamVRFade.View(Color.black, 0.2f);
                }
            }
            else if (colliders.Count == 0 && collisions.Count == 0)
            {
                if (inFade)
                {
                    MelonLogger.Msg("end fade");
                    inFade = false;
                    ScreenFade.Singleton?.FadeOut();
                    //SteamVRFade.View(Color.clear, 0.2f);
                }
            }
        }
    }
}
