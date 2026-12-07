using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 아이콘을 누르면 그 위에 뜨는 작은 말풍선 (이름 · 설명). 아무 데나 누르면 닫힌다. (2026-12-05)
    /// 씬마다 SafeArea 맨 아래(= 맨 앞)에 하나 둔다: InfoTip(화면 전체, 투명 Blocker 버튼) → Bubble(Title · Body).
    /// 말풍선 높이는 글 길이에 맞춰 코드가 정한다. 위에 자리가 없으면 아이콘 아래에 뜬다.
    /// </summary>
    public class InfoTip : MonoBehaviour
    {
        public class Content
        {
            public string title;
            public Color titleColor = Color.white;
            public string body;
        }

        [SerializeField] Button blocker;
        [SerializeField] RectTransform bubble;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [Tooltip("말풍선 안쪽 여백")]
        [SerializeField, Min(0)] float padding = 8f;
        [Tooltip("제목과 설명 사이")]
        [SerializeField, Min(0)] float gap = 3f;
        [Tooltip("아이콘과 말풍선 사이")]
        [SerializeField, Min(0)] float offset = 4f;
        [Tooltip("화면 끝에서 띄우는 거리")]
        [SerializeField, Min(0)] float margin = 4f;

        static InfoTip _instance;
        RectTransform _rt;

        void Awake()
        {
            _instance = this;
            _rt = (RectTransform)transform;
            if (blocker != null) blocker.onClick.AddListener(Hide);
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static void Hide()
        {
            if (_instance != null) _instance.gameObject.SetActive(false);
        }

        public static void Show(RectTransform anchor, Content c)
        {
            var t = _instance;
            if (t == null || anchor == null || c == null || t.bubble == null) return;
            t.gameObject.SetActive(true);
            t.transform.SetAsLastSibling();
            t.Layout(anchor, c);
        }

        /// <summary>
        /// 이 오브젝트를 누르면 말풍선이 뜨게 한다 (버튼이 없으면 붙인다). 여러 번 불러도 내용 함수만 바뀐다.
        /// get이 null을 돌려주면 띄우지 않는다.
        /// </summary>
        public static void Bind(GameObject go, Func<Content> get)
        {
            if (go == null) return;
            var target = go.GetComponent<InfoTipTarget>();
            if (target == null) target = go.AddComponent<InfoTipTarget>();
            target.get = get;
            if (target.bound) return;
            target.bound = true;
            var g = go.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = true;
            var b = go.GetComponent<Button>();
            if (b == null)
            {
                b = go.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.targetGraphic = g;
            }
            b.onClick.AddListener(() =>
            {
                var c = target.get?.Invoke();
                if (c != null) Show((RectTransform)go.transform, c);
            });
        }

        void Layout(RectTransform anchor, Content c)
        {
            float w = bubble.rect.width;
            float inner = Mathf.Max(10f, w - padding * 2f);
            titleText.text = c.title ?? "";
            titleText.color = c.titleColor;
            bool hasBody = !string.IsNullOrEmpty(c.body);
            bodyText.gameObject.SetActive(hasBody);
            bodyText.text = c.body ?? "";
            float th = titleText.GetPreferredValues(titleText.text, inner, 0f).y;
            float bh = hasBody ? bodyText.GetPreferredValues(bodyText.text, inner, 0f).y : 0f;
            float h = padding * 2f + th + (hasBody ? gap + bh : 0f);

            Place(titleText.rectTransform, padding, th, inner);
            if (hasBody) Place(bodyText.rectTransform, padding + th + gap, bh, inner);
            bubble.pivot = new Vector2(0.5f, 0f);
            bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
            bubble.sizeDelta = new Vector2(w, h);

            // 아이콘의 위 · 아래 가운데를 이 화면 좌표로
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector2 lo = _rt.InverseTransformPoint((corners[0] + corners[3]) * 0.5f);
            Vector2 hi = _rt.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
            Rect area = _rt.rect;
            float y = hi.y + offset;
            if (y + h > area.yMax - margin) y = lo.y - offset - h; // 위에 자리가 없으면 아래로
            y = Mathf.Clamp(y, area.yMin + margin, area.yMax - margin - h);
            float x = Mathf.Clamp(hi.x, area.xMin + margin + w * 0.5f, area.xMax - margin - w * 0.5f);
            bubble.anchoredPosition = new Vector2(x - area.center.x, y - area.center.y);
        }

        // 말풍선 위에서부터 top 만큼 내려온 자리에 높이 h로
        static void Place(RectTransform r, float top, float h, float width)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, -top);
            r.sizeDelta = new Vector2(width, h);
        }
    }

    /// <summary>InfoTip.Bind가 붙이는 표시 (말풍선 내용 함수)</summary>
    public class InfoTipTarget : MonoBehaviour
    {
        public Func<InfoTip.Content> get;
        [NonSerialized] public bool bound;
    }
}
