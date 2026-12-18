using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public sealed class StartMenu : MonoBehaviour
{
    public Button[] modules;
    public Text hint;
    public Button exitButton;
    static readonly string[] Scenes = { "Scene1", "MainScene", "Scene2" };
    bool loading;

    void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        exitButton.onClick.AddListener(Quit);
        for (int i = 0; i < modules.Length; i++)
        {
            int index = i;
            modules[i].onClick.AddListener(() => Open(index));
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Open(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) Open(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) Open(2);
    }

    void Open(int index)
    {
        if (loading) return;
        string scene = Scenes[index];
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            hint.text = "无法进入，请检查场景配置：" + scene;
            return;
        }

        loading = true;
        hint.text = "正在加载，请稍候…";
        if (SceneManager.LoadSceneAsync(scene) == null)
        {
            loading = false;
            hint.text = "场景加载失败，请重试";
        }
    }

    void Quit()
    {
        if (loading) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        hint.text = "请关闭浏览器标签页退出系统";
#else
        Application.Quit();
#endif
    }
}
