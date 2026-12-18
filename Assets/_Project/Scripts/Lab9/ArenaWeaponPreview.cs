using UnityEngine;
using UnityEngine.Rendering;

namespace ArenaSurvival.Lab9
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.RawImage))]
    public sealed class ArenaWeaponPreview : MonoBehaviour
    {
        private static readonly Vector3 StageOrigin = new(-4096f, -4096f, -4096f);
        private UnityEngine.UI.RawImage image;
        private Camera previewCamera;
        private RenderTexture target;
        private Transform stage;
        private Transform turntable;
        private Transform currentSource;
        private bool hasModel;

        private void Awake()
        {
            image = GetComponent<UnityEngine.UI.RawImage>();
            image.enabled = false;
        }

        public void Show(Transform source, Sprite fallback)
        {
            if (source == currentSource && image.texture != null) return;
            currentSource = source;
            hasModel = false;
            if (turntable != null)
            {
                turntable.gameObject.SetActive(false);
                Destroy(turntable.gameObject);
                turntable = null;
            }

            int layer = LayerMask.NameToLayer("WeaponPreview");
            if (source != null && layer >= 0 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                if (stage == null) CreateStage(layer);
                turntable = new GameObject(source.parent.name).transform;
                turntable.SetParent(stage, false);
                Transform copy = CopyGeometry(source, turntable, layer);
                copy.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

                MeshRenderer[] renderers = copy.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    foreach (MeshRenderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    float scale = 0.94f / Mathf.Max(0.001f, bounds.extents.magnitude);
                    turntable.localScale = Vector3.one * scale;
                    copy.localPosition = stage.position - bounds.center;
                    turntable.localRotation = Quaternion.Euler(0f, 65f, 0f);
                    hasModel = true;
                }
            }

            image.texture = hasModel ? target : fallback != null ? fallback.texture : null;
            image.enabled = image.texture != null;
            if (previewCamera != null) previewCamera.enabled = hasModel && isActiveAndEnabled;
        }

        private void Update()
        {
            if (hasModel) turntable.Rotate(0f, 34f * Time.deltaTime, 0f);
        }

        private void OnEnable() { if (previewCamera != null) previewCamera.enabled = hasModel; }
        private void OnDisable() { if (previewCamera != null) previewCamera.enabled = false; }

        private void OnDestroy()
        {
            if (stage != null) Destroy(stage.gameObject);
            if (target != null) Destroy(target);
        }

        private void CreateStage(int layer)
        {
            stage = new GameObject("HUD Weapon Preview Stage").transform;
            stage.position = StageOrigin;
            target = new RenderTexture(256, 152, 24, RenderTextureFormat.ARGB32)
            {
                name = "HUD Weapon Preview",
                filterMode = FilterMode.Bilinear
            };

            previewCamera = new GameObject("HUD Weapon Preview Camera").AddComponent<Camera>();
            previewCamera.enabled = false;
            previewCamera.transform.SetParent(stage, false);
            var offset = new Vector3(0f, 1f, -5f);
            previewCamera.transform.SetLocalPositionAndRotation(offset, Quaternion.LookRotation(-offset));
            previewCamera.cullingMask = 1 << layer;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Color.clear;
            previewCamera.depth = -10;
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = 0.64f;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 9f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.targetTexture = target;

            AddLight(layer, new Vector3(-2f, 2f, -2f), 14f);
            AddLight(layer, new Vector3(2f, 0.8f, 2f), 10f);
        }

        private void AddLight(int layer, Vector3 position, float intensity)
        {
            var light = new GameObject("Preview Light").AddComponent<Light>();
            light.transform.SetParent(stage, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.range = 8f;
            light.intensity = intensity;
            light.cullingMask = 1 << layer;
        }

        private static Transform CopyGeometry(Transform source, Transform parent, int layer)
        {
            // Copy only drawables, so the preview never runs weapon gameplay or animation.
            var copy = new GameObject(source.name) { layer = layer };
            copy.transform.SetParent(parent, false);
            copy.transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
            copy.transform.localScale = source.localScale;
            if (source.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null &&
                source.TryGetComponent(out MeshRenderer renderer) && renderer.enabled)
            {
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var surface = copy.AddComponent<MeshRenderer>();
                surface.sharedMaterials = renderer.sharedMaterials;
                surface.shadowCastingMode = ShadowCastingMode.Off;
                surface.receiveShadows = false;
                surface.lightProbeUsage = LightProbeUsage.Off;
                surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            foreach (Transform child in source)
                if (child.gameObject.activeSelf) CopyGeometry(child, copy.transform, layer);
            return copy.transform;
        }
    }
}
