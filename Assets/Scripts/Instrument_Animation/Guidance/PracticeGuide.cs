using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InstrumentAnimation.Guidance
{
    public sealed class PracticeGuide : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        static void Attach(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainScene") return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<PracticeGuide>(true)) return;
            var go = new GameObject("Practice Guide", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<PracticeGuide>();
        }

        readonly GuideState state = new GuideState();
        readonly List<float> schedule = new List<float>();
        GuideHud hud;
        Canvas overlay;
        Camera eye;
        MainScreenClicker screen;
        DissolutionTesterController tester;
        MedicineDrawer[] drawers;
        MedicineDrawer drawer;
        Transform target, curve;
        Vector3 origin;
        string caption, report;
        float nextCheck, changedAt, lastTemp;
        int dry, empty, wet, completed;
        bool english, hidden, heating, countdown, wasRunning, loadingQuiz;
        GuideStep step;

        void Start()
        {
            overlay = GetComponent<Canvas>();
            hud = new GuideHud(gameObject);
            eye = Camera.main;
            if (eye) origin = eye.transform.position;
            screen = FindObjectOfType<MainScreenClicker>();
            tester = FindObjectOfType<DissolutionTesterController>();
            drawers = FindObjectsOfType<MedicineDrawer>(true);
            curve = GameObject.Find("CurveScreen")?.transform;
        }

        string T(string zh, string en) => english ? en : zh;
        string CupName(int i) => T("溶杯 ", "Cup ") + (char)('A' + i);

        void Update()
        {
            var exp = DissolutionExperiment.Instance;
            var cfg = ExperimentConfig.Instance;
            if (!exp || !cfg) { overlay.enabled = false; return; }
            if (Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.H))
            {
                var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
                var field = selected ? selected.GetComponentInParent<InputField>() : null;
                if (!field || !field.isFocused)
                {
                    if (!hidden && step == GuideStep.Summary && Input.GetKeyDown(KeyCode.H) && !loadingQuiz)
                    {
                        if (Application.CanStreamedLevelBeLoaded("Scene2"))
                        {
                            loadingQuiz = true;
                            Cursor.lockState = CursorLockMode.None;
                            Cursor.visible = true;
                            if (SceneManager.LoadSceneAsync("Scene2") != null) return;
                            loadingQuiz = false;
                        }
                        Debug.LogWarning("问答模块加载失败，请检查 Scene2 场景配置。");
                    }
                    if (Input.GetKeyDown(KeyCode.G)) hidden = !hidden;
                    if (!hidden && Input.GetKeyDown(KeyCode.N) && step == GuideStep.Summary) state.ResetReview();
                    nextCheck = 0;
                }
            }
            overlay.enabled = !hidden;
            // Never miss a short run, including a run with zero sampling points.
            if (exp.IsRunning != wasRunning || countdown != (exp.CountdownSeconds > 0) ||
                Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + .2f;
                Read(exp, cfg);
                var next = state.Next();
                if (next != step) changedAt = Time.unscaledTime;
                step = next;
                if (!hidden) Render(exp, cfg);
            }
        }

        void LateUpdate()
        {
            if (!hidden && hud != null) hud.Locate(eye, target, caption);
        }

        void Read(DissolutionExperiment exp, ExperimentConfig cfg)
        {
            english = LocalizationManager.Instance && LocalizationManager.Instance.IsEnglish;
            state.Panel = screen && screen.parameterPanel && screen.parameterPanel.activeInHierarchy;
            state.ScreenOpened |= state.Panel;
            state.Down = !tester || tester.IsHeadDown();
            state.Raised = !tester || !tester.headGroup ||
                Mathf.Abs(tester.headGroup.localPosition.y - tester.headUpY) < .05f;
            state.Holding = TabletInventory.Instance && TabletInventory.Instance.IsHolding;
            if (eye && screen)
            {
                Vector3 pos = eye.transform.position;
                state.Moved |= (pos - origin).sqrMagnitude > .025f;
                state.Near |= Vector3.ProjectOnPlane(pos - screen.transform.position, Vector3.up).sqrMagnitude < 4f || state.Panel;
            }
            else state.Near = true;

            dry = empty = wet = -1;
            state.Filled = state.Loaded = 0;
            state.MissingSchedule = -1;
            for (int i = 3; i >= 0; --i)
            {
                var cup = exp.cups[i];
                if (cup.hasWater) { state.Filled++; wet = i; } else dry = i;
                if (cup.HasTablet) state.Loaded++; else empty = i;
                var times = cfg.GetSampleTimes(i);
                if (times == null || !System.Array.Exists(times, t => t > 0) ||
                    !ParameterValidator.ValidateSampleTimes(times, false)) state.MissingSchedule = i;
            }
            state.SpeedValid = ParameterValidator.ValidateSpeed(cfg.initialSpeedAB, false) &&
                ParameterValidator.ValidateSpeed(cfg.initialSpeedCD, false) &&
                ParameterValidator.ValidateSpeed(cfg.endSpeedAB, false) &&
                ParameterValidator.ValidateSpeed(cfg.endSpeedCD, false);
            state.TargetValid = ParameterValidator.ValidateTemperature(cfg.targetTemperature, false);
            heating = Mathf.Abs(lastTemp - cfg.currentTemperature) > .001f && exp.heatingProgress > 0;
            lastTemp = cfg.currentTemperature;
            state.Warm = ParameterValidator.ValidateTemperature(lastTemp, false) &&
                Mathf.Abs(lastTemp - cfg.targetTemperature) < .02f;
            drawer = null;
            float best = float.MaxValue;
            foreach (var d in drawers)
            {
                if (!d || !d.isActiveAndEnabled || !d.storedTablet || d.storedTablet.definition == null) continue;
                float distance = eye ? (eye.transform.position - d.transform.position).sqrMagnitude : 0;
                if (drawer && drawer.IsOpen && !d.IsOpen) continue;
                if (drawer && drawer.IsOpen == d.IsOpen && distance >= best) continue;
                drawer = d;
                best = distance;
            }
            state.DrawerOpen = drawer && drawer.IsOpen && !drawer.IsMoving;
            state.Running = exp.IsRunning;
            state.SamplesDone = exp.AllSamplesDone;
            state.TrackRun();
            // Match DissolutionExperiment.GetMasterSchedule: the first nonempty cup.
            if (state.Running && !wasRunning)
            {
                completed = 0;
                schedule.Clear();
                foreach (var cup in exp.cups)
                {
                    schedule.AddRange(cup.GetValidSampleTimes());
                    if (schedule.Count > 0) break;
                }
                schedule.Sort();
            }
            if (countdown && exp.CountdownSeconds <= 0 && completed < schedule.Count) completed++;
            countdown = exp.CountdownSeconds > 0;
            if (state.Running && state.SamplesDone) completed = schedule.Count;
            if (state.Running || wasRunning)
                report = $"{exp.RunTimeMinutes:0.#} min   ·   {lastTemp:F1} °C   ·   AB/CD {exp.CurrentSpeedAB}/{exp.CurrentSpeedCD} rpm   ·   {completed}/{schedule.Count}";
            wasRunning = state.Running;
        }

        void Render(DissolutionExperiment exp, ExperimentConfig cfg)
        {
            int n = (int)step;
            string title = n <= 3 ? T("准备与检查","Preparation") : n <= 6 ? T("介质与温度","Medium & heat") :
                n <= 10 ? T("参数与取样","Parameters") : n <= 14 ? T("投片与定位","Tablet placement") :
                n <= 16 ? T("运行与观察","Observation") : n == 19 ? T("实验总结","Summary") : T("结果与整理","Results");
            string action, status = $"{lastTemp:F1} / {cfg.targetTemperature:F1} °C   ·   AB/CD {cfg.initialSpeedAB}/{cfg.initialSpeedCD} rpm";
            string controls = step == GuideStep.Summary ? T("N  新一轮引导      G  自由探索\n按 H 键进入问答模块","N  New guide     G  Free mode\nPress H to enter the quiz") :
                T("G  隐藏引导 / 恢复引导","G  Hide / show guide");
            bool water = DissolutionExperiment.IsWaterUIOpen();
            target = screen ? screen.transform : null;
            caption = T("主屏幕","Screen");
            string menu = state.Panel ? "" : T("点击主屏幕，","Click screen. ");
            switch (step)
            {
                case GuideStep.Move:
                    action = T("用 WASD 移动，鼠标转向。\n靠近溶出仪的主屏幕。","Move with WASD and look with the mouse. Approach the tester screen.");
                    status = T("跟随方向标记找到仪器","Follow the screen marker");
                    break;
                case GuideStep.Approach:
                    action = T("靠近溶出仪，点击主屏幕打开参数面板。","Approach the tester and click its screen to open the parameter panel.");
                    status = T("打开主屏幕后进入下一步","Open the screen to continue");
                    break;
                case GuideStep.Raise:
                case GuideStep.Lower:
                    action = menu + (step == GuideStep.Raise ? T("选择「机头上升」，等待升到顶端。","Raise the head fully.") :
                        T("选择「机头下降」，等待机头到位。","Lower the head into position."));
                    break;
                case GuideStep.Fill:
                case GuideStep.Place:
                case GuideStep.Clean:
                    bool clean = step == GuideStep.Clean;
                    if (clean && !state.Raised)
                    {
                        action = menu + T("查看曲线或打印结果，然后升起机头。","Review or print results, then raise the head.");
                        status = report;
                        break;
                    }
                    bool fill = step == GuideStep.Fill;
                    int i = clean ? wet : fill ? dry : empty;
                    caption = CupName(i);
                    target = exp.cupTransforms[i];
                    string verb = clean ? T("倒水","Pour Water") : fill ? T("加水","Add Water") : T("投片","Add Tablet");
                    action = state.Panel ? T("关闭参数面板，返回溶杯。","Close the panel to access the cups.") :
                        T($"点击{caption}，选择「{verb}」。",$"Click {caption} and choose {verb}.");
                    status = clean ? T("待清理","Remaining") + $"   {state.Filled} / 4" :
                        fill ? T("已加水","Filled") + $"   {state.Filled} / 4" : T("已投片","Loaded") + $"   {state.Loaded} / 4";
                    if (water) action = T($"确认是{caption}后选择「{verb}」，否则取消。",$"Choose {verb} for {caption}, otherwise cancel.");
                    break;
                case GuideStep.SetTemperature:
                    action = menu + T("打开「温度」，将目标设在 36.5–37.5 °C。","Set Temperature to 36.5–37.5 °C.");
                    break;
                case GuideStep.Heat:
                    action = heating ? T("正在调温，可先设置转速和取样点。","Heating. You can set speeds and sampling times now.") :
                        menu + T("进入「加热」，点击「开始加热」。","Open Heat and select Start Heating.");
                    break;
                case GuideStep.OpenScreen:
                case GuideStep.Speed:
                case GuideStep.Schedule:
                    action = menu + (!state.SpeedValid ? T("将两组初始和末端转速调至 25–200 rpm。","Set both initial and final speeds to 25–200 rpm.") :
                        T($"进入「取样点」，为{CupName(state.MissingSchedule)}按升序填写正数分钟。",$"Open Sampling Points. Enter positive minutes in order for {CupName(state.MissingSchedule)}."));
                    status = T("核对 AB / CD 转速","Check AB / CD") + $"   {cfg.initialSpeedAB} / {cfg.initialSpeedCD} rpm";
                    break;
                case GuideStep.Review:
                    action = T("核对转速和四杯取样时间，关闭面板后投片。","Check speeds and times for all cups, then close the panel.");
                    break;
                case GuideStep.Drawer:
                case GuideStep.Take:
                    bool take = step == GuideStep.Take;
                    caption = take ? T("药片","Tablet") : T("药柜","Drawer");
                    target = drawer ? (take ? drawer.storedTablet.transform : drawer.transform) : null;
                    action = take ? T("对准抽屉里的药片，按 E 拿取。","Aim at the tablet and press E.") :
                        T("靠近药柜，对准有药的抽屉，按 E 拉开。","Aim at a stocked drawer and press E to open it.");
                    status = T("已投片","Loaded") + $"   {state.Loaded} / 4";
                    break;
                case GuideStep.Start:
                    action = menu + T("进入「运行」，点击「开始」。","Open Run and click Start.");
                    break;
                case GuideStep.Observe:
                    target = curve;
                    caption = T("曲线屏","Chart");
                    action = countdown ? T($"取样提示倒计时  {Mathf.CeilToInt(exp.CountdownSeconds)} 秒",$"Sampling countdown  {Mathf.CeilToInt(exp.CountdownSeconds)} s") :
                        T("观察药片变化和曲线，等待取样提示。","Watch the tablet and chart for sampling prompts.");
                    status = report;
                    if (completed < schedule.Count) controls = T("当前取样点","Sampling point") + $"  {schedule[completed]:0.##} min      G  " + T("隐藏","Hide");
                    break;
                case GuideStep.Stop:
                    action = (schedule.Count == 0 ? T("未设置取样点。","No samples set. ") : T("取样提示已结束。","Sampling complete. ")) +
                        menu + T("在「运行」中点击「停止」。","Select Run > Stop.");
                    status = report;
                    break;
                default:
                    target = null;
                    action = schedule.Count == 0 ? T("本轮未设置取样点。下次请先填写取样时间。","No sampling points. Set times before the next run.") :
                        T("整理完成。对照转速与曲线变化，模拟结果仅供教学。","Compare speed and curve changes. Results are simulated.");
                    status = report;
                    break;
            }
            if (state.Panel || water) target = null;
            if (water && step != GuideStep.Fill && step != GuideStep.Place && (step != GuideStep.Clean || !state.Raised))
                action = T("请先关闭溶杯操作窗口。","Close the cup dialog first.");
            if (Time.unscaledTime - changedAt > 15 && target && !state.Running)
                controls = T("跟随箭头，准星对准目标    G  隐藏","Follow the marker and aim    G  Hide");
            hud.Draw(n, T("实操  /  ","Lab  /  ") + title, action, status, controls);
        }
    }
}
