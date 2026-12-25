using System.Linq;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>The 3D model on Suit Tailor's own screen (no MoreCompany). It's a copy of the game's own player model,
    /// taken from the Masked enemy (the one network prefab that wears a player suit, and it's loaded on the main menu too),
    /// with its mask, scripts and colliders removed. It stands far below the map with its own camera and lights, and the
    /// camera draws into the screen's picture. Dragging the picture turns it.</summary>
    internal class PreviewModel : MonoBehaviour, IDragHandler
    {
        static readonly Vector3 Place = new Vector3(0f, -2400f, 0f);
        const float TurnPerPixel = 0.5f;   // degrees the model turns for each pixel dragged
        GameObject stage;
        Camera cam;
        RenderTexture rt;
        float turn = 20f;

        public Transform Model { get; private set; }
        public RenderTexture Texture => rt;

        public static PreviewModel Create(RawImage image, int w, int h)
        {
            var src = FindSource();
            if (src == null) { Plugin.Log.LogWarning("[ST] no player model found for the preview"); return null; }
            var p = image.gameObject.AddComponent<PreviewModel>();
            p.Setup(src, image, w, h);
            return p;
        }

        /// <summary>The Masked enemy's player model, from the network prefab list.</summary>
        static Transform FindSource()
        {
            var prefabs = NetworkManager.Singleton?.NetworkConfig?.Prefabs?.Prefabs;
            if (prefabs == null) return null;
            foreach (var np in prefabs)
            {
                var m = np?.Prefab != null ? np.Prefab.GetComponent<MaskedPlayerEnemy>() : null;
                if (m != null && m.rendererLOD0 != null) return m.rendererLOD0.transform.parent;
            }
            return null;
        }

        void Setup(Transform src, RawImage image, int w, int h)
        {
            stage = new GameObject("SuitTailorPreviewStage");
            DontDestroyOnLoad(stage);
            stage.transform.position = Place;
            var copy = Instantiate(src.gameObject, stage.transform);
            copy.name = "ScavengerModel";
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            copy.transform.localScale = Vector3.one;
            Strip(copy);
            Model = copy.transform;

            // camera in front, aimed at the middle of the body
            var bounds = new Bounds(copy.transform.position, Vector3.zero);
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(r.bounds);
            float height = Mathf.Max(1.5f, bounds.size.y);
            var mid = new Vector3(Place.x, bounds.center.y, Place.z);
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(stage.transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 28f;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 20f;
            float dist = height * 0.62f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            camGo.transform.position = mid + new Vector3(0f, 0.1f, dist);
            camGo.transform.LookAt(mid);
            var hdCam = camGo.GetComponent<HDAdditionalCameraData>() ?? camGo.AddComponent<HDAdditionalCameraData>();
            hdCam.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hdCam.backgroundColorHDR = Ui.PreviewBack;
            hdCam.volumeLayerMask = 0;   // no fog or exposure from the level
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "SuitTailorPreview", antiAliasing = 1 };
            cam.targetTexture = rt;
            image.texture = rt;

            // a key light from the front and a softer one from behind, like a fitting room
            Light(stage.transform, mid + new Vector3(0.6f, 1.2f, dist * 0.8f), mid, 1400f);
            Light(stage.transform, mid + new Vector3(-0.8f, 0.8f, -1.6f), mid, 500f);
            SetActive(false);
        }

        static void Light(Transform parent, Vector3 at, Vector3 lookAt, float lumen)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.LookAt(lookAt);
            var hd = go.AddHDLight(HDLightTypeAndShape.Point);
            hd.SetIntensity(lumen, LightUnit.Lumen);
            hd.SetRange(8f);
        }

        /// <summary>Only the body stays: no mask, scripts, colliders, sounds or physics.</summary>
        static void Strip(GameObject copy)
        {
            foreach (var t in copy.GetComponentsInChildren<Transform>(true).ToList())
                if (t != null && t != copy.transform && t.name.ToLowerInvariant().Contains("mask")) DestroyImmediate(t.gameObject);
            foreach (var c in copy.GetComponentsInChildren<Component>(true).ToList())
            {
                if (c == null || c is Transform || c is Renderer || c is MeshFilter || c is Animator || c is LODGroup) continue;
                if (c is Joint || c is Rigidbody) continue;   // removed below, after what depends on them
                DestroyImmediate(c);
            }
            foreach (var j in copy.GetComponentsInChildren<Joint>(true)) DestroyImmediate(j);
            foreach (var r in copy.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(r);
            var anim = copy.GetComponentInChildren<Animator>(true);
            if (anim != null) { anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) { r.enabled = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            copy.SetActive(true);
        }

        public void SetActive(bool on)
        {
            if (stage != null) stage.SetActive(on);
        }

        public void OnDrag(PointerEventData e)
        {
            turn -= e.delta.x * TurnPerPixel;
            if (Model != null) Model.localRotation = Quaternion.Euler(0f, turn, 0f);
        }

        void OnDestroy()
        {
            if (stage != null) Destroy(stage);
            if (rt != null) rt.Release();
        }
    }
}
