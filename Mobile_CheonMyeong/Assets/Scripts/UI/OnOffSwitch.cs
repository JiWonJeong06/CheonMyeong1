using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 켜기·끄기 스위치 (설정 창·일시정지 창). 누르면 Toggled(새 값)을 알린다.
    /// 그림 없이 단색 막대 + 손잡이로 그린다 (나중에 그림으로 바꿔 끼울 수 있음).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class OnOffSwitch : MonoBehaviour
    {
        [SerializeField] Image track;
        [SerializeField] RectTransform knob;
        [SerializeField] TMP_Text stateText;
        [SerializeField] Color onColor = new Color(0.71f, 0.17f, 0.23f, 1f);
        [SerializeField] Color offColor = new Color(0.23f, 0.23f, 0.28f, 1f);
        [Tooltip("손잡이 가로 위치 (켜짐 / 꺼짐)")]
        [SerializeField] float knobOnX = 12f;
        [SerializeField] float knobOffX = -12f;

        bool _on;

        public event Action<bool> Toggled;
        public bool IsOn => _on;

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() =>
            {
                Set(!_on);
                Toggled?.Invoke(_on);
            });
        }

        public void Set(bool on)
        {
            _on = on;
            if (track != null) track.color = on ? onColor : offColor;
            if (knob != null)
            {
                var p = knob.anchoredPosition;
                p.x = on ? knobOnX : knobOffX;
                knob.anchoredPosition = p;
            }
            if (stateText != null) stateText.text = on ? "켜짐" : "꺼짐";
        }
    }
}
