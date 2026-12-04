using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 배경음·효과음 음량 슬라이더 (0~100%). 끄는 동안 바로 소리에 반영하고, 손을 떼면 save.json에 쓴다.
    /// Slider와 같은 오브젝트에 붙인다.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public class VolumeSlider : MonoBehaviour, IPointerUpHandler
    {
        public enum Kind { Bgm, Sfx }

        [SerializeField] Kind kind;
        [Tooltip("70% 처럼 보여 줄 글 (비워도 됨)")]
        [SerializeField] TMP_Text percentText;

        Slider _slider;
        bool _setting;

        void Awake()
        {
            _slider = GetComponent<Slider>();
            _slider.minValue = 0f;
            _slider.maxValue = 1f;
            _slider.onValueChanged.AddListener(v =>
            {
                if (_setting) return;
                Apply(v, false);
                ShowPercent(v);
            });
        }

        void OnEnable() => Refresh();

        void OnDisable()
        {
            // 끄는 도중 창이 닫혀도 저장되게
            if (_slider != null) Apply(_slider.value, true);
        }

        public void Refresh()
        {
            if (_slider == null) _slider = GetComponent<Slider>();
            var s = SaveData.Current;
            float v = kind == Kind.Bgm ? s.bgmVolume : s.sfxVolume;
            _setting = true;
            _slider.value = v;
            _setting = false;
            ShowPercent(v);
        }

        public void OnPointerUp(PointerEventData e) => Apply(_slider.value, true);

        void Apply(float v, bool save)
        {
            var s = SaveData.Current;
            if (kind == Kind.Bgm) s.SetBgmVolume(v, save);
            else s.SetSfxVolume(v, save);
        }

        void ShowPercent(float v)
        {
            if (percentText != null) percentText.text = $"{Mathf.RoundToInt(v * 100f)}%";
        }
    }
}
