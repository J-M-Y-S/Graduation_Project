using UnityEngine;
using UnityEngine.UI;

namespace ScienceEducation
{
    public class SciencePracticeGuide : MonoBehaviour
    {
        public ScienceModuleUI module;
        public Button[] stepButtons;
        [UnityEngine.Serialization.FormerlySerializedAs("summaryButton")]
        public Button videoButton;
        public ScienceVideoDemo videoDemo;
        public Text detailHeading, detailBody, statusLabel;
        public int CurrentStep { get; private set; }
        public static readonly string[] StepNames={"准备与检查","介质与温度","参数与取样","投片与定位","运行与观察","结果与整理"};
        static readonly string[] Instructions={
            "进入实验室后，先找到溶出仪、药片存放处与曲线屏。\n\n了解当前实验任务，确认杯位与仪器状态。需要观察杯内或投放片剂时，先确认机头位置适合操作。",
            "向目标溶杯加入液体，并查看当前温度与目标温度。\n\n现有系统提供加水、倒水和加热交互；实际实验的介质种类、体积与温度，应依据所选方法确定。",
            "打开仪器参数面板，查看AB／CD杯转速，并设置各杯取样时间点。\n\n输入后复核单位和先后顺序。取样时间、取样体积和取样空间位置是不同的概念。",
            "从存放处选择药片，按系统提示投入目标溶杯，再确认机头处于运行所需位置。\n\n留意手持药片提示与杯位，避免重复投放。具体投片、定位与启动顺序，应服从选定的教学流程。",
            "启动运行，观察搅拌、计时、取样提示及曲线变化。\n\n现有系统会按设置的时间点给出提示；这些提示与模拟曲线不代表已完成真实的取样和化学检测。",
            "按系统允许的流程停止运行，查看曲线与参数打印信息，并整理杯内状态。\n\n现有实操在取样点全部结束前限制停止。记录本次设置与观察结果，区分教学数据和真实实验数据。"
        };
        static readonly string[] Purposes={"明确任务与操作对象，减少误操作。","确认介质和温度条件，为后续观察建立一致的起点。","明确本次运行条件与观察时点。","确认药片、杯位与运行位置对应正确。","联系操作状态、时间提示与模拟结果。","保留条件与结果记录，为复盘提供依据。"};
        static readonly string[] Observations={"观察目标：仪器位置、溶杯状态、药片来源。","观察目标：杯内是否有液体，当前温度是否达到教学要求。","观察目标：转速单位为rpm，时间单位为min；检查各杯配置。","观察目标：手中拿的是什么、投到哪一杯、机头是否定位。","观察目标：曲线对应哪一杯、当前时间、下一个取样提示。","观察目标：参数与曲线是否对应；打印信息中的数值属于模拟结果。"};

        void Awake()
        {
            for(int i=0;i<stepButtons.Length;i++){int step=i;stepButtons[i].onClick.AddListener(()=>SelectStep(step));}
            videoButton.onClick.AddListener(ShowVideo);
        }
        void OnEnable(){if(Application.isPlaying)SelectStep(0);}
        public void SelectStep(int step)
        {
            SetVideoVisible(false);
            CurrentStep=Mathf.Clamp(step,0,5);
            detailHeading.text=(CurrentStep+1).ToString("00")+"  "+StepNames[CurrentStep];
            detailBody.text=Instructions[CurrentStep];
            module.objective.text=Purposes[CurrentStep];module.objective.fontSize=21;
            module.description.text=Observations[CurrentStep].Replace("观察目标：", "");
            module.description.fontSize=19;
            SetNoteHeadings("操作目的", "观察重点");
            statusLabel.text="系统操作导览 · 实际实验按适用方法执行";
            StyleSelection();
        }
        void SetVideoVisible(bool visible)
        {
            if (videoDemo != null) videoDemo.gameObject.SetActive(visible);
            detailHeading.gameObject.SetActive(!visible);
            detailBody.gameObject.SetActive(!visible);
            module.objective.transform.parent.gameObject.SetActive(!visible);
        }
        public void ShowVideo()
        {
            if (!videoDemo) { statusLabel.text="视频未配置"; return; }
            CurrentStep=stepButtons.Length;
            statusLabel.text="鼠标移至视频上方，可控制播放进度和音量。";
            SetVideoVisible(true);
            StyleSelection();
        }
        void OnDisable()
        {
            if (videoDemo) videoDemo.gameObject.SetActive(false);
        }
        void SetNoteHeadings(string purpose, string observation)
        {
            var panel = module.objective.transform.parent;
            panel.Find("ObjectiveHeading").GetComponent<Text>().text = purpose;
            panel.Find("PreviewHeading").GetComponent<Text>().text = observation;
        }
        void StyleSelection()
        {
            for(int i=0;i<=stepButtons.Length;i++)
            {
                var button = i == stepButtons.Length ? videoButton : stepButtons[i];
                bool selected=i==CurrentStep;
                var background = button.GetComponent<Image>();
                ScienceModuleUI.StyleIndex(background, button.GetComponentInChildren<Text>(), selected);
                if (selected) background.color = new Color32(228,239,233,255);
            }
        }
    }
}
