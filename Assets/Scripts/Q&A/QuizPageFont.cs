using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class QuizPageFont : MonoBehaviour
{
    private static Font chineseFont;

    private void OnEnable()
    {
        if (chineseFont == null)
        {
            chineseFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 32);
        }

        foreach (Text label in GetComponentsInChildren<Text>(true))
            label.font = chineseFont;
    }
}
