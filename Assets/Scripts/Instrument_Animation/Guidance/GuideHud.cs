using UnityEngine;
using UnityEngine.UI;

namespace InstrumentAnimation.Guidance
{
    // Separate overlay with no raycaster: cup clicks and the reticle stay usable.
    internal sealed class GuideHud
    {
        readonly RectTransform canvas, card, fill, marker;
        readonly Text stage, number, task, detail, footer, pointer;
        readonly Font font;
        readonly Vector3[] cardCorners = new Vector3[4];
        static readonly Color Mint = new Color32(123, 240, 188, 255);
        static readonly Color Soft = new Color32(207, 228, 225, 255);

        public GuideHud(GameObject owner)
        {
            canvas = (RectTransform)owner.transform;
            var overlay = owner.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 90;
            var scaler = owner.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            owner.AddComponent<LocalizationIgnore>();
            font = Font.CreateDynamicFontFromOSFont(new[] {"Microsoft YaHei", "SimHei", "Arial Unicode MS"}, 22);
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            card = Block(canvas, "Guide", 24, 24, 398, 215, new Color32(13, 42, 45, 237));
            card.anchorMin = card.anchorMax = new Vector2(0, .67f);
            card.pivot = new Vector2(0, .5f);
            card.anchoredPosition = new Vector2(24, 0);
            card.localScale = Vector3.one * 1.15f;
            stage = Label(card, "Stage", 20, 9, 276, 34, 19, Mint);
            number = Label(card, "Progress", 290, 9, 88, 34, 18, Soft);
            number.alignment = TextAnchor.MiddleRight;
            var rail = Block(card, "Track", 20, 49, 358, 4, new Color32(54, 83, 83, 255));
            fill = Block(rail, "Progress", 0, 0, 0, 4, Mint);
            task = Label(card, "Task", 20, 60, 358, 67, 22, Color.white);
            detail = Label(card, "Status", 20, 127, 358, 40, 17, Mint);
            footer = Label(card, "Controls", 20, 174, 358, 30, 16, Soft);
            marker = Block(canvas, "Direction", 0, 0, 126, 34, new Color32(10, 58, 54, 229));
            marker.localScale = Vector3.one * 1.1f;
            pointer = Label(marker, "Target", 2, 0, 122, 34, 18, Mint);
            pointer.alignment = TextAnchor.MiddleCenter;
            marker.gameObject.SetActive(false);
        }

        static RectTransform Rect(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        static RectTransform Block(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            var r = Rect(parent, name, x, y, w, h);
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return r;
        }

        Text Label(RectTransform parent, string name, float x, float y, float w, float h, int size, Color color)
        {
            var t = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = size;
            t.alignment = TextAnchor.MiddleLeft;
            t.color = color;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        public void Draw(int step, string title, string instruction, string status, string controls)
        {
            stage.text = title;
            number.text = $"{Mathf.Min(step, 18):00} / 18";
            fill.sizeDelta = new Vector2(358f * (step - 1) / 18f, 4);
            task.text = instruction;
            detail.text = status;
            footer.text = controls;
            bool multiline = controls.Contains("\n");
            card.sizeDelta = new Vector2(398, multiline ? 245 : 215);
            footer.rectTransform.sizeDelta = new Vector2(358, multiline ? 60 : 30);
        }

        public void Locate(Camera camera, Transform target, string name)
        {
            bool show = camera && target;
            if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) return;
            var view = camera.WorldToViewportPoint(target.position);
            float w = canvas.rect.width, h = canvas.rect.height;
            float x = (view.x - .5f) * w, y = (view.y - .5f) * h;
            string arrow = "↓";
            if (view.z <= 0)
            {
                bool right = camera.transform.InverseTransformPoint(target.position).x >= 0;
                x = right ? w : -w;
                y = 0;
            }
            if (Mathf.Abs(x) > w/2 - 86) arrow = x > 0 ? "→" : "←";
            else if (y > h/2 - 78) arrow = "↑";
            float markerWidth = marker.rect.width * marker.localScale.x;
            float markerHeight = marker.rect.height * marker.localScale.y;
            float left = Mathf.Clamp(w/2 + x - markerWidth/2, 20, w - markerWidth - 20);
            float top = Mathf.Clamp(h/2 - y - 68, 20, h - markerHeight - 20);
            // 按卡片的实际位置与缩放避让，兼容总结页增高和不同宽高比。
            card.GetWorldCorners(cardCorners);
            var cardMin = canvas.InverseTransformPoint(cardCorners[0]);
            var cardMax = canvas.InverseTransformPoint(cardCorners[2]);
            float cardLeft = cardMin.x - canvas.rect.xMin;
            float cardRight = cardMax.x - canvas.rect.xMin;
            float cardTop = canvas.rect.yMax - cardMax.y;
            float cardBottom = canvas.rect.yMax - cardMin.y;
            if (left < cardRight + 12 && left + markerWidth > cardLeft - 12 &&
                top < cardBottom + 12 && top + markerHeight > cardTop - 12)
                top = cardBottom + markerHeight + 32 <= h ? cardBottom + 12 : Mathf.Max(20, cardTop - markerHeight - 12);
            marker.anchoredPosition = new Vector2(left, -top);
            string caption = arrow + "  " + name;
            if (pointer.text != caption) pointer.text = caption;
        }
    }
}
