using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ScienceEducation
{
    public class ScienceBasicsChapter : MonoBehaviour, IDragHandler
    {
        public Text cardHeading, cardBody, cardSource, cardCounter;
        public Button[] tabs;
        public Button previousTablet, nextTablet, resetView;
        public Text tabletCaption;
        public GameObject[] tabletPrefabs;
        public Shader previewShader;
        int tabletIndex;
        Transform[] previews;
        readonly System.Collections.Generic.List<Material> previewMaterials = new System.Collections.Generic.List<Material>();
        public RawImage tabletView;
        public int CurrentCard { get; private set; }
        GameObject displayRoot;
        Transform tablet;
        RenderTexture texture;
        Camera displayCamera;

        public static readonly string[] TabNames = { "认识片剂", "什么是崩解", "什么是溶出", "实验意义", "中药特点", "观察边界" };
        public static readonly string[] ReferenceUrls = {
            "https://digicollections.net/phint/en/d/Jb/6.2.1.8.html",
            "https://database.ich.org/sites/default/files/Q6A%20Guideline.pdf",
            "https://digicollections.net/phint/pdf/b/10.3.1.Dissolution-testing-of-tablets-and-capsules.pdf",
            "https://www.fda.gov/media/70936/download",
            "",
            "https://www.fda.gov/media/70936/download"
        };
        static readonly string[] Headings = { "一片药，不只有外观", "崩解：片剂结构发生变化", "溶出：关注成分进入介质", "为什么需要溶出实验？", "中药片剂要看什么？", "看见变化，还需检测依据" };
        static readonly string[] Bodies = {
            "片剂是将药物与适宜辅料制成的固体制剂。辅料可帮助成型，并影响片剂的性能。\n\n拖动左侧药片可旋转观察，点击“上一种”或“下一种”可切换品种。外形仅作示意，不能据此判断具体品种的处方、含量或质量。",
            "崩解关注片剂在规定条件下结构散开、形成较小颗粒等变化。\n\n颗粒变小，并不表示所关注成分已经全部溶解。崩解与溶出描述的是不同方面，两者可能同时发生。",
            "溶出关注药物成分从制剂进入溶出介质、形成溶液的过程。实验常在规定条件下，测定指定时间的溶出量。\n\n药片变小或肉眼看不见，不能单独作为完全溶出的判断依据。",
            "在规定条件下测定溶出情况，有助于了解制剂的释放特征，并用于质量评价及处方、工艺研究。\n\n比较结果时，应同时关注介质、温度、搅拌条件与检测方法。",
            "中药片剂可能包含多种成分，具体测定对象应依据该品种适用的质量标准或经过验证的方法确定。\n\n解释“溶出百分比”前，要先说明测的是什么、以什么作为计算依据。",
            "本章药片只用于观察形态，颜色、尺寸与比例均为示意，不代表实物规格。\n\n体外溶出结果需要结合适用方法解释，不能直接据此判断体内吸收或临床疗效。"
        };
        static readonly string[] Sources = {
            "参考：WHO《国际药典》· Tablets（片剂通则）",
            "参考：ICH Q6A · 3.3.2.1（崩解与溶出）",
            "参考：WHO《国际药典》· 溶出试验章节",
            "参考：FDA · 速释固体口服制剂溶出试验指南",
            "方法提示：具体品种应依据适用标准核实检测对象",
            "参考：FDA · 溶出试验指南（体内外关系）"
        };

        void OnEnable()
        {
            if (Application.isPlaying && displayRoot == null) CreateTablet();
            if (displayRoot != null) displayRoot.SetActive(true);
        }
        void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int card = i;
                tabs[i].onClick.AddListener(() => SelectCard(card));
            }
            previousTablet.onClick.AddListener(() => ShowTablet(tabletIndex - 1));
            nextTablet.onClick.AddListener(() => ShowTablet(tabletIndex + 1));
            resetView.onClick.AddListener(ResetTablet);
            SelectCard(0);
        }
        public void SelectCard(int index)
        {
            CurrentCard = Mathf.Clamp(index, 0, TabNames.Length - 1);
            cardHeading.text = Headings[CurrentCard];
            cardBody.text = Bodies[CurrentCard];
            cardSource.text = Sources[CurrentCard];
            cardCounter.text = (CurrentCard + 1).ToString("00") + " / 06";
            for (int i = 0; i < tabs.Length; i++)
            {
                bool selected = i == CurrentCard;
                ScienceModuleUI.StyleIndex(tabs[i].GetComponent<Image>(), tabs[i].GetComponentInChildren<Text>(), selected);
            }
        }
        public void OnDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || tablet == null ||
                data.pointerPressRaycast.gameObject != tabletView.gameObject) return;
            var cameraTransform = displayCamera.transform;
            float sensitivity = 180f / (tabletView.rectTransform.rect.height * tabletView.canvas.scaleFactor);
            tablet.Rotate(cameraTransform.up, -data.delta.x * sensitivity, Space.World);
            tablet.Rotate(cameraTransform.right, data.delta.y * sensitivity, Space.World);
        }

        void ShowTablet(int index)
        {
            if (tablet != null) tablet.gameObject.SetActive(false);
            tabletIndex = (index + previews.Length) % previews.Length;
            var prefab = tabletPrefabs[tabletIndex];
            if (!previews[tabletIndex]) previews[tabletIndex] = CreatePreview(prefab);
            tablet = previews[tabletIndex];
            tablet.gameObject.SetActive(true);
            ResetTablet();
            string title = prefab ? prefab.name.Substring(prefab.name.IndexOf('_') + 1) : "默认片剂";
            tabletCaption.text = $"图 {tabletIndex + 1:00}　{title}外形示意";
        }

        Transform CreatePreview(GameObject prefab)
        {
            var pivot = new GameObject("Tablet").transform;
            pivot.SetParent(displayRoot.transform, false);
            GameObject model;
            if (prefab) model = Instantiate(prefab, pivot, false);
            else
            {
                Debug.LogWarning("科普演示药片缺失，使用默认片形。");
                model = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                model.transform.SetParent(pivot, false);
                model.transform.localScale = new Vector3(1, .2f, 1);
                Destroy(model.GetComponent<Collider>());
            }
            // 合并片芯与包衣的边界，使旋转轴始终通过模型中心。
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.gameObject.layer = 30;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var source = renderer.sharedMaterial;
                var preview = new Material(previewShader) { color = source.color };
                if (source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap"))
                {
                    preview.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                    preview.SetFloat("_BumpScale", source.GetFloat("_BumpScale"));
                }
                if (source.mainTexture) preview.mainTexture = source.mainTexture;
                previewMaterials.Add(preview);
                renderer.sharedMaterial = preview;
            }
            model.transform.position += pivot.position - bounds.center;
            pivot.localScale = Vector3.one * (1.65f / Mathf.Max(bounds.size.x, bounds.size.z));
            return pivot;
        }
        public void ResetTablet() { if (tablet != null) tablet.rotation = Quaternion.Euler(-8, 0, -15); }
        void CreateTablet()
        {
            displayRoot = new GameObject("ScienceTabletDisplay");
            displayRoot.transform.position = new Vector3(5000,0,0);
            if (tabletPrefabs == null || tabletPrefabs.Length == 0) tabletPrefabs = new GameObject[1];
            previews = new Transform[tabletPrefabs.Length];
            ShowTablet(0);
            var cameraObject = new GameObject("TabletCamera",typeof(Camera));
            cameraObject.transform.SetParent(displayRoot.transform,false);
            cameraObject.transform.localPosition = new Vector3(0,2.5f,-4);
            cameraObject.transform.LookAt(tablet.position);
            displayCamera = cameraObject.GetComponent<Camera>();
            displayCamera.cullingMask = 1 << 30; displayCamera.clearFlags = CameraClearFlags.SolidColor;
            displayCamera.backgroundColor = new Color32(228,239,233,255);
            displayCamera.orthographic = true; displayCamera.orthographicSize = 1.03f;
            displayCamera.nearClipPlane = .1f; displayCamera.farClipPlane = 15;
            texture = new RenderTexture(640,480,24); texture.name = "ScienceTabletPreview";
            texture.Create(); displayCamera.targetTexture = texture; tabletView.texture = texture;
        }
        void OnDisable() { if (displayRoot != null) displayRoot.SetActive(false); }
        void OnDestroy()
        {
            if (displayCamera != null) displayCamera.targetTexture = null;
            if (texture != null) { texture.Release(); Destroy(texture); }
            foreach (var material in previewMaterials) Destroy(material);
            if (displayRoot != null) Destroy(displayRoot);
        }
    }
}
