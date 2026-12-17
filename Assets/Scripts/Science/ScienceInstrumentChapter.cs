using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ScienceEducation
{
    public class ScienceInstrumentChapter : MonoBehaviour
    {
        public GameObject instrumentPrefab;
        public ScienceModuleUI module;
        public RawImage instrumentView;
        public Button[] partButtons, hotspots;
        public RectTransform[] hotspotLeaders;
        public Button overviewButton;
        public Text statusLabel;
        public Text detailTitle, detailBody;
        public int CurrentPart { get; private set; } = -1;
        public Camera ViewCamera { get; private set; }
        public static readonly string[] Names = { "溶杯", "搅拌桨", "机头", "控制屏", "升降支柱" };
        static readonly string[] TargetNames = { "Tube016", "Cylinder021", "Box04", "MainScreen", "TelescopicLeg" };
        static readonly string[] Descriptions = {
            "容纳溶出介质与受试片剂，是观察溶出过程的实验容器。不同杯位可用于平行观察。介质种类与体积应按所选实验方法确定。",
            "转动时搅动介质，为实验提供规定的搅拌条件。实验需按方法控制转速与桨的位置。",
            "上部组件承载搅拌轴等部件，并与升降结构配合。装样或观察时可升起，运行前需确认位置。",
            "用于查看和设置仪器运行相关信息。在实操模块中，可由此打开参数面板。科普页只展示其位置与作用。",
            "支承并引导上部组件升降，帮助部件保持相对位置。实际结构与行程以仪器为准。"
        };
        GameObject displayRoot;
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Renderer>[] targets = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        RenderTexture texture;
        readonly List<Material> displayMaterials = new List<Material>();
        Bounds overviewBounds;
        Vector3 desiredCenter;
        float desiredSize;
        readonly Vector3 viewingDirection = new Vector3(1, .38f, -.55f).normalized;

        void Awake()
        {
            for (int i = 0; i < Names.Length; i++)
            {
                int part = i;
                partButtons[i].onClick.AddListener(() => SelectPart(part));
                hotspots[i].onClick.AddListener(() => SelectPart(part));
            }
            overviewButton.onClick.AddListener(ShowOverview);
        }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (displayRoot == null) CreateDisplay();
            displayRoot.SetActive(true);
            ShowOverview();
        }
        void CreateDisplay()
        {
            displayRoot = new GameObject("ScienceInstrumentDisplay");
            displayRoot.transform.position = new Vector3(6000, 0, 0);
            var instance = Instantiate(instrumentPrefab, displayRoot.transform, false);
            instance.name = "InstrumentModel";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 29;
            }
            renderers.AddRange(instance.GetComponentsInChildren<Renderer>());
            overviewBounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                var materials = r.sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    var source = materials[m];
                    if (source == null || source.name != "材质.004") continue;
                    var copy = new Material(source);
                    copy.SetColor("_BaseColor",new Color(.62f,.70f,.67f));
                    copy.SetColor("_EmissionColor",Color.black);
                    copy.SetFloat("_Smoothness",.25f); copy.SetFloat("_Metallic",.15f);
                    materials[m] = copy; displayMaterials.Add(copy);
                }
                r.sharedMaterials = materials;
                overviewBounds.Encapsulate(r.bounds);
                for (int i = 0; i < TargetNames.Length; i++) if (r.name == TargetNames[i]) targets[i].Add(r);
            }
            var cameraObject = new GameObject("InstrumentCamera", typeof(Camera));
            cameraObject.transform.SetParent(displayRoot.transform, false);
            ViewCamera = cameraObject.GetComponent<Camera>();
            ViewCamera.cullingMask = 1 << 29;
            ViewCamera.clearFlags = CameraClearFlags.SolidColor;
            ViewCamera.backgroundColor = new Color32(228,239,233,255);
            ViewCamera.orthographic = true; ViewCamera.nearClipPlane = .1f; ViewCamera.farClipPlane = 250;
            int height = Mathf.RoundToInt(1296f * instrumentView.rectTransform.rect.height / instrumentView.rectTransform.rect.width);
            texture = new RenderTexture(1296, height, 24); texture.name = "ScienceInstrumentPreview";
            texture.Create(); ViewCamera.targetTexture = texture; instrumentView.texture = texture;
            var lamp = new GameObject("InstrumentLight", typeof(Light));
            lamp.transform.SetParent(displayRoot.transform,false); lamp.transform.rotation = Quaternion.Euler(35,-60,0);
            var light = lamp.GetComponent<Light>(); light.type = LightType.Directional;
            light.cullingMask = 1 << 29; light.intensity = .65f; light.shadows = LightShadows.None;
        }
        Bounds GetPartBounds(int index)
        {
            var b = targets[index][0].bounds;
            foreach (var r in targets[index]) b.Encapsulate(r.bounds);
            return b;
        }
        public void SelectPart(int index)
        {
            if (displayRoot == null) return;
            CurrentPart = Mathf.Clamp(index,0,Names.Length-1);
            foreach (var r in renderers) r.SetPropertyBlock(null);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor",new Color(1,.65f,.16f,.95f));
            block.SetColor("_Color",new Color(1,.65f,.16f,.95f));
            foreach (var r in targets[CurrentPart]) r.SetPropertyBlock(block);
            var b = GetPartBounds(CurrentPart);
            desiredCenter = b.center;
            desiredSize = Mathf.Max(3.5f,b.extents.magnitude * 1.15f);
            ShowDetail((CurrentPart + 1) + "　" + Names[CurrentPart], Descriptions[CurrentPart]);
            statusLabel.text = "图 02　溶出仪  /  " + Names[CurrentPart];
            UpdateSelection();
        }
        public void ShowOverview()
        {
            if (displayRoot == null) return;
            CurrentPart = -1;
            foreach (var r in renderers) r.SetPropertyBlock(null);
            desiredCenter = overviewBounds.center;
            desiredSize = overviewBounds.extents.magnitude * .85f;
            ViewCamera.transform.position = desiredCenter + viewingDirection * 80;
            ViewCamera.transform.LookAt(desiredCenter); ViewCamera.orthographicSize = desiredSize;
            ShowDetail("观察提示", "点击仪器上的编号或部件名称，查看金色高亮的位置。点击“仪器全景”返回整体视图。");
            statusLabel.text = "图 02　溶出仪全景";
            UpdateSelection();
        }
        void ShowDetail(string title, string body)
        {
            (detailTitle != null ? detailTitle : module.objective).text = title;
            (detailBody != null ? detailBody : module.description).text = body;
        }
        void UpdateSelection()
        {
            for(int i=0;i<Names.Length;i++)
            {
                bool selected = CurrentPart == i;
                var background = partButtons[i].GetComponent<Image>();
                ScienceModuleUI.StyleIndex(background, partButtons[i].GetComponentInChildren<Text>(), selected);
                if (selected) background.color = new Color32(228,239,233,255);
                hotspots[i].GetComponent<Image>().color = selected ? new Color32(174,116,30,255) : new Color32(39,102,94,255);
            }
        }
        void LateUpdate()
        {
            if (ViewCamera == null) return;
            float blend = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 8);
            ViewCamera.transform.position = Vector3.Lerp(ViewCamera.transform.position,desiredCenter + viewingDirection * 80,blend);
            ViewCamera.transform.rotation = Quaternion.Slerp(ViewCamera.transform.rotation,Quaternion.LookRotation(-viewingDirection),blend);
            ViewCamera.orthographicSize = Mathf.Lerp(ViewCamera.orthographicSize,desiredSize,blend);
            var rect = instrumentView.rectTransform;
            var size = rect.rect.size;
            var placed = new List<Vector2>();
            for(int i=0;i<hotspots.Length;i++)
            {
                var v = ViewCamera.WorldToViewportPoint(GetPartBounds(i).center);
                bool visible = v.z > 0 && v.x > .02f && v.x < .98f && v.y > .02f && v.y < .98f;
                hotspots[i].gameObject.SetActive(visible);
                hotspotLeaders[i].gameObject.SetActive(visible);
                var badge = (RectTransform)hotspots[i].transform;
                var point = new Vector2(v.x*size.x,v.y*size.y);
                var position = point;
                if(i == 2) position += new Vector2(-38,24);
                if(i == 3) position += new Vector2(32,4);
                if(i == 4) position += new Vector2(-32,-8);
                foreach(var previous in placed) if(Vector2.Distance(position,previous)<44) position.x += 48;
                position = new Vector2(Mathf.Clamp(position.x,20,size.x-20),Mathf.Clamp(position.y,20,size.y-20));
                badge.anchoredPosition = position;
                if(visible) placed.Add(position);
                var delta = position - point;
                hotspotLeaders[i].anchoredPosition=point;
                hotspotLeaders[i].sizeDelta=new Vector2(delta.magnitude,2);
                hotspotLeaders[i].localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            }
        }
        void OnDisable() { if(displayRoot!=null) { displayRoot.SetActive(false); } }
        void OnDestroy()
        {
            if(ViewCamera!=null) ViewCamera.targetTexture=null;
            if(texture!=null) { texture.Release(); Destroy(texture); }
            foreach(var material in displayMaterials) if(material!=null) Destroy(material);
            if(displayRoot!=null) Destroy(displayRoot);
        }
    }
}
