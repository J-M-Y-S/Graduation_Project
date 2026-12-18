using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class ReturnToStartMenu : MonoBehaviour
{
    Text label;
    bool practice;
    bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= AddButton;
        SceneManager.sceneLoaded += AddButton;
    }

    static void AddButton(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "MainScene" && scene.name != "Scene1" && scene.name != "Scene2")
            return;

        var root = new GameObject("ReturnToStartMenu", typeof(RectTransform), typeof(CanvasRenderer), typeof(HomeBadge));
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<ReturnToStartMenu>().Setup(scene);
    }

    void Setup(Scene scene)
    {
        var rect = (RectTransform)transform;
        practice = scene.name == "MainScene";
        if (scene.name == "Scene1")
        {
            // 与上一章对齐，页码移到返回入口左侧。
            var module = FindObjectOfType<ScienceEducation.ScienceModuleUI>();
            var previous = (RectTransform)module.previousButton.transform;
            var pos = previous.anchoredPosition;
            Place(rect, previous.parent, pos.x - 182, pos.y - 4, 150, 46);
            var counter = module.pageCounter.rectTransform;
            counter.anchoredPosition = new Vector2(pos.x - 355, counter.anchoredPosition.y);
        }
        else if (scene.name == "Scene2")
        {
            var divider = GameObject.Find("Quiz Canvas").transform.GetComponentsInChildren<RectTransform>();
            var line = System.Array.Find(divider, item => item.name == "Divider");
            Place(rect, line.parent, 1030, 0, 150, 40);
        }
        else
        {
            var hud = new GameObject("Return Navigation", typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(hud, scene);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;
            Place(rect, hud.transform, -252, -22, 228, 48);
            rect.anchorMin = rect.anchorMax = Vector2.one;
        }

        var badge = GetComponent<HomeBadge>();
        badge.raycastTarget = !practice;
        if (!practice)
        {
            var button = gameObject.AddComponent<Button>();
            button.targetGraphic = badge;
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = new Color32(215, 246, 226, 255);
            colors.pressedColor = new Color32(175, 221, 196, 255);
            button.colors = colors;
            button.onClick.AddListener(ReturnHome);
        }
        label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        // 补偿中文字体基线偏低，保持文本区域的宽高和水平位置不变。
        const float textLift = 4f;
        label.rectTransform.offsetMin = new Vector2(30, textLift);
        label.rectTransform.offsetMax = new Vector2(-4, textLift);
        label.color = new Color32(23, 89, 65, 255);
        label.raycastTarget = false;
        label.alignment = TextAnchor.MiddleCenter;
        label.font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 20);
        label.fontSize = 20;
        label.text = practice ? "按ESC返回首页" : "返回首页";
    }

    static void Place(RectTransform rect, Transform parent, float x, float y, float w, float h)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }

    void Update()
    {
        if (practice && Input.GetKeyDown(KeyCode.Escape)) ReturnHome();
    }

    void ReturnHome()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded("StartMenu"))
        {
            Debug.LogError("未找到开始场景 StartMenu");
            return;
        }
        loading = true;
        label.text = "返回中…";
        SceneManager.LoadSceneAsync("StartMenu");
    }
}
