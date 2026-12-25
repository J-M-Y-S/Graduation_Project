using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace InstrumentAnimation
{
    /// <summary>四杯正视实时画面。只读取杯位和片剂状态，不参与实验计算。</summary>
    public sealed class CupLiveMonitor : MonoBehaviour
    {
        public DissolutionExperiment experiment;
        public Transform displayAnchor;
        [Range(5, 30)] public int framesPerSecond = 15;
        readonly Camera[] cameras = new Camera[4];
        readonly RenderTexture[] textures = new RenderTexture[4];
        readonly Text[] captions = new Text[4];
        GameObject feeds, display;
        Font font;
        Camera viewer;
        float nextFrame;

        void Start() { Initialize(); }

        public void Initialize()
        {
            if (feeds || !displayAnchor) return;
            if (!experiment) experiment = FindObjectOfType<DissolutionExperiment>();
            viewer = Camera.main;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            feeds = new GameObject("Cup front-view cameras");
            feeds.transform.SetParent(transform, false);
            display = new GameObject("Four cup live display", typeof(RectTransform), typeof(Canvas));
            display.layer = 2;
            display.transform.SetParent(displayAnchor, false);
            var canvas = display.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)display.transform;
            rect.sizeDelta = new Vector2(1000, 600);
            rect.localScale = Vector3.one * .00067f;
            Block("Background", rect, 0, 0, 1000, 600, Color.white);
            var title = Label("Title", rect, 20, 10, 960, 45, "溶杯实时画面", 27);
            title.alignment = TextAnchor.MiddleCenter;
            for (int i = 0; i < 4; i++)
            {
                float x = 12 + i * 246;
                var panel = Block("Cup " + (char)('A' + i), rect, x, 62, 238, 526, new Color32(238, 241, 243, 255));
                var raw = new GameObject("Live image", typeof(RectTransform), typeof(RawImage));
                raw.layer = 2;
                var imageRect = (RectTransform)raw.transform;
                imageRect.SetParent(panel, false);
                imageRect.anchorMin = imageRect.anchorMax = imageRect.pivot = Vector2.up;
                imageRect.anchoredPosition = new Vector2(3, -45);
                imageRect.sizeDelta = new Vector2(232, 475);
                var image = raw.GetComponent<RawImage>();
                image.raycastTarget = false;
                captions[i] = Label("Status", panel, 6, 2, 226, 40, "", 23);
                captions[i].alignment = TextAnchor.MiddleCenter;
                textures[i] = new RenderTexture(320, 656, 24, RenderTextureFormat.ARGB32)
                { name = "Cup " + (char)('A' + i) + " live", antiAliasing = 1 };
                textures[i].Create();
                image.texture = textures[i];
                var cameraObject = new GameObject("Cup " + (char)('A' + i) + " front camera", typeof(Camera));
                cameraObject.transform.SetParent(feeds.transform, false);
                var camera = cameraObject.GetComponent<Camera>();
                cameras[i] = camera;
                camera.enabled = false;
                camera.targetTexture = textures[i];
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.88f, .91f, .93f);
                camera.orthographic = true;
                camera.nearClipPlane = .001f;
                camera.farClipPlane = .20f;
                // 排除屏幕和 UI，避免画中画反馈；不改动真实物体的 Layer。
                camera.cullingMask = ~((1 << 2) | (1 << 5));
                camera.allowHDR = false;
                camera.allowMSAA = false;
                var extra = camera.GetUniversalAdditionalCameraData();
                extra.renderPostProcessing = false;
                extra.renderShadows = false;
                extra.requiresColorOption = CameraOverrideOption.Off;
                extra.requiresDepthOption = CameraOverrideOption.Off;
            }
            RefreshFrames();
        }

        void LateUpdate()
        {
            if (!feeds || Time.unscaledTime < nextFrame) return;
            nextFrame = Time.unscaledTime + 1f / Mathf.Max(1, framesPerSecond);
            if (!viewer) viewer = Camera.main;
            if (viewer && ((viewer.transform.position - displayAnchor.position).sqrMagnitude > 25f ||
                Vector3.Dot(viewer.transform.forward, displayAnchor.position - viewer.transform.position) <= 0)) return;
            RefreshFrames();
        }

        public void RefreshFrames()
        {
            if (!experiment) return;
            for (int i = 0; i < 4; i++)
            {
                var cup = experiment.cupTransforms != null && i < experiment.cupTransforms.Length ? experiment.cupTransforms[i] : null;
                captions[i].text = (char)('A' + i) + " 杯  ·  " + (!cup ? "杯位未配置" : "等待投片");
                if (!cup) continue;
                var renderer = cup.GetComponent<Renderer>();
                var bounds = renderer ? renderer.bounds : new Bounds(cup.position, Vector3.one * .2f);
                var target = bounds.center;
                bool hasTablet = experiment.cups != null && i < experiment.cups.Length && experiment.cups[i] != null && experiment.cups[i].HasTablet;
                if (hasTablet)
                    captions[i].text = (char)('A' + i) + " 杯  ·  " + (experiment.cups[i].dissolutionProgress >= .999f ? "完成" : "已投片");
                var camera = cameras[i];
                // 固定水平正视杯体，镜头不随片剂位置移动，完整保留杯体范围。
                camera.transform.position = target + Vector3.left * Mathf.Max(.28f, bounds.size.x * 2.5f);
                camera.transform.LookAt(target);
                camera.orthographicSize = Mathf.Max(bounds.extents.y * 1.20f, bounds.extents.x / camera.aspect * 1.15f);
                camera.farClipPlane = Mathf.Max(.7f, bounds.size.x * 6f);
                camera.Render();
            }
        }

        static RectTransform Block(string name, RectTransform parent, float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = 2;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        Text Label(string name, RectTransform parent, float x, float y, float w, float h, string text, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = 2;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            var label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = new Color32(48, 54, 59, 255);
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            return label;
        }

        void OnDestroy()
        {
            for (int i = 0; i < textures.Length; i++)
            {
                if (cameras[i]) cameras[i].targetTexture = null;
                if (textures[i]) { textures[i].Release(); Dispose(textures[i]); }
            }
            if (font && !font.name.Contains("LegacyRuntime")) Dispose(font);
        }

        static void Dispose(Object resource)
        {
            if (Application.isPlaying) Destroy(resource);
            else DestroyImmediate(resource);
        }
    }
}
