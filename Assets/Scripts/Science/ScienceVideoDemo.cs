using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ScienceEducation
{
    [RequireComponent(typeof(VideoPlayer))]
    public sealed class ScienceVideoDemo : MonoBehaviour
    {
        public RawImage screen;
        public Slider timeline, volume;
        public Button play, volumeButton;
        public ScienceVideoIcon playIcon;
        public RectTransform controls;
        public Text clock, message;
        VideoPlayer player;
        RenderTexture target;
        bool playing, ended, ready;
        double pendingTime = -1;
        float seekAfter;

        void Awake()
        {
            player = GetComponent<VideoPlayer>();
            player.prepareCompleted += Prepared;
            player.loopPointReached += Finished;
            player.errorReceived += Failed;
            play.onClick.AddListener(() => SetPlaying(!playing));
            timeline.onValueChanged.AddListener(Seek);
            volume.onValueChanged.AddListener(v => ApplyAudio());
        }

        void OnEnable()
        {
            playing = true;
            ended = ready = false;
            pendingTime = -1;
            timeline.SetValueWithoutNotify(0);
            clock.text = "00:00 / --:--";
            message.text = "正在加载视频…";
            controls.gameObject.SetActive(false);
            play.interactable = timeline.interactable = volumeButton.interactable = volume.interactable = false;
            if (!player.clip) { Failed(player, "缺少视频资源"); return; }
            target = new RenderTexture((int)player.clip.width, (int)player.clip.height, 0);
            target.Create();
            player.targetTexture = target;
            player.Prepare();
        }

        void Prepared(VideoPlayer source)
        {
            if (!isActiveAndEnabled) return;
            ready = true;
            screen.texture = target;
            timeline.maxValue = (float)source.length;
            timeline.interactable = source.canSetTime;
            play.interactable = true;
            message.text = source.canSetTime ? "" : "当前设备不支持拖动定位";
            ApplyAudio();
            SetPlaying(playing);
        }

        void ApplyAudio()
        {
            bool available = ready && player.audioTrackCount > 0;
            volume.interactable = volumeButton.interactable = available;
            if (!available) return;
            player.SetDirectAudioVolume(0, volume.value);
        }

        public void Pause()
        {
            if (isActiveAndEnabled) SetPlaying(false);
        }

        void SetPlaying(bool value)
        {
            playing = value;
            if (!ready) return;
            if (playing && ended) Seek(0);
            if (playing) player.Play(); else player.Pause();
            playIcon.Show(playing ? ScienceVideoIcon.Shape.Square : ScienceVideoIcon.Shape.Triangle);
        }

        void Seek(float seconds)
        {
            if (!ready || !player.canSetTime) return;
            ended = false;
            // 合并连续拖动产生的定位请求，避免每帧都重新解码。
            pendingTime = seconds;
            seekAfter = Time.unscaledTime + .08f;
            timeline.SetValueWithoutNotify(seconds);
        }

        static string Stamp(double seconds)
        {
            int t = Mathf.Max(0, (int)seconds);
            return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        }

        void Update()
        {
            if (!ready) return;
            UpdateControls(Input.mousePosition, Input.GetMouseButton(0));
            double time = ended ? player.length : player.time;
            if (pendingTime >= 0)
            {
                time = pendingTime;
                if (Time.unscaledTime >= seekAfter)
                {
                    player.time = System.Math.Min(time, (player.frameCount - 1d) / player.frameRate);
                    pendingTime = -1;
                }
            }
            timeline.SetValueWithoutNotify((float)time);
            clock.text = Stamp(time) + " / " + Stamp(player.length);
        }

        void UpdateControls(Vector2 pointer, bool held)
        {
            // 从画面移向控制条或拖动滑块时，保留当前操作区域。
            bool shown = controls.gameObject.activeSelf;
            bool visible = RectTransformUtility.RectangleContainsScreenPoint(screen.rectTransform, pointer)
                || (shown && (held || RectTransformUtility.RectangleContainsScreenPoint(controls, pointer)));
            if (visible == shown) return;
            controls.gameObject.SetActive(visible);
        }

        void Finished(VideoPlayer source)
        {
            if (pendingTime >= 0) return;
            ended = true;
            SetPlaying(false);
        }

        void Failed(VideoPlayer source, string reason)
        {
            ready = playing = false;
            controls.gameObject.SetActive(false);
            play.interactable = timeline.interactable = false;
            message.text = "视频无法播放，请切换步骤后重试。";
            Debug.LogWarning(reason, this);
        }

        void OnDisable()
        {
            ready = playing = false;
            player.Stop();
            player.targetTexture = null;
            screen.texture = null;
            if (target) { target.Release(); Destroy(target); }
        }
    }
}
