using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 장비 칸 하나 (영웅 화면 장착 칸 · 장비 가방 칸 · 합성 재료 칸).
    /// 바탕 = 등급 색(어둡게), 테두리 = 등급 색, 가운데 아이콘, 오른쪽 아래 +강화, 왼쪽 위 표시(장착 · 잠금).
    /// </summary>
    public class EquipCellView : MonoBehaviour
    {
        [SerializeField] Button button;
        [Tooltip("칸 바탕")]
        [SerializeField] Image background;
        [Tooltip("등급 색 테두리 (바탕 뒤에 조금 크게)")]
        [SerializeField] Image border;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text enhanceText;
        [Tooltip("장착 · 잠금 표시")]
        [SerializeField] TMP_Text markText;
        [Tooltip("빈 칸일 때 글 (칸 이름)")]
        [SerializeField] TMP_Text emptyText;

        [SerializeField] Color emptyBackground = new Color(0.173f, 0.173f, 0.22f, 1f);
        [SerializeField] Color emptyBorder = new Color(0.3f, 0.3f, 0.36f, 1f);
        [Tooltip("바탕 = 등급 색 × 이 값")]
        [SerializeField, Range(0, 1)] float backgroundDarken = 0.35f;
        [SerializeField] Color selectedBorder = new Color(1f, 0.85f, 0.4f, 1f);
        [Tooltip("고를 수 없는 칸에 곱하는 색")]
        [SerializeField] Color disabledTint = new Color(0.45f, 0.45f, 0.5f, 1f);

        public EquipItem Item { get; private set; }
        public event Action<EquipCellView> Clicked;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(() => Clicked?.Invoke(this));
        }

        /// <param name="mark">왼쪽 위 작은 글 (장착 · 잠금 등, 빈 글이면 숨김)</param>
        public void Set(EquipmentConfig cfg, EquipItem item, bool selected = false, bool enabled = true, string mark = null)
        {
            Item = item;
            if (item == null || cfg == null)
            {
                SetEmpty(null, selected);
                return;
            }
            Color gc = cfg.GradeColor(item.grade);
            Color tint = enabled ? Color.white : disabledTint;
            if (background != null) background.color = new Color(gc.r * backgroundDarken, gc.g * backgroundDarken, gc.b * backgroundDarken, 1f) * tint;
            if (border != null) border.color = (selected ? selectedBorder : gc) * tint;
            var s = cfg.SlotOf(item.slot);
            if (icon != null)
            {
                icon.sprite = s != null ? s.icon : null;
                icon.enabled = icon.sprite != null;
                icon.color = tint;
            }
            if (enhanceText != null) enhanceText.text = item.enhance > 0 ? $"+{item.enhance}" : "";
            if (markText != null) markText.text = mark ?? "";
            if (emptyText != null) emptyText.text = icon != null && icon.enabled ? "" : (s != null ? s.itemName : "");
            if (button != null) button.interactable = true;
        }

        /// <summary>
        /// 가방 · 후보 목록용: 씬에 둔 칸 하나(template, 꺼 둠)를 필요한 수만큼 복제해 pool에 모은다. 남는 칸은 끈다.
        /// </summary>
        public static void Ensure(EquipCellView template, System.Collections.Generic.List<EquipCellView> pool, int count, Action<EquipCellView> onClick)
        {
            if (template == null) return;
            template.gameObject.SetActive(false);
            while (pool.Count < count)
            {
                var c = Instantiate(template, template.transform.parent);
                c.name = template.name + "_" + pool.Count;
                c.Clicked += v => { Sound.Play(Sfx.UiClick); onClick?.Invoke(v); };
                pool.Add(c);
            }
            for (int i = 0; i < pool.Count; i++)
                pool[i].gameObject.SetActive(i < count);
        }

        /// <summary>빈 칸 (label = 칸 이름 · 무구 이름 등)</summary>
        public void SetEmpty(string label, bool selected = false)
        {
            Item = null;
            if (background != null) background.color = emptyBackground;
            if (border != null) border.color = selected ? selectedBorder : emptyBorder;
            if (icon != null) icon.enabled = false;
            if (enhanceText != null) enhanceText.text = "";
            if (markText != null) markText.text = "";
            if (emptyText != null) emptyText.text = label ?? "";
        }
    }
}
