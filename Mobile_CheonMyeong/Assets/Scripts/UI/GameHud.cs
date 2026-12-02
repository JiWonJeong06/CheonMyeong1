using TMPro;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 게임 화면 위쪽 정보: 웨이브·남은 시간, 체력 바, 레벨·경험치 바, 원한.
    /// 바는 채움 Image의 오른쪽 앵커(anchorMax.x)를 0~1로 바꿔서 표시한다.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        [SerializeField] TMP_Text waveText;
        [SerializeField] TMP_Text timeText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text grudgeText;
        [SerializeField] RectTransform healthFill;
        [SerializeField] RectTransform expFill;

        public void Refresh(GameManager gm)
        {
            if (waveText != null)
            {
                switch (gm.CurrentPhase)
                {
                    case GameManager.Phase.Preparation: waveText.text = "준비"; break;
                    case GameManager.Phase.Intermission: waveText.text = "정비"; break;
                    default: waveText.text = $"{Mathf.Max(1, gm.WaveNumber)} / {gm.WaveCount} 웨이브"; break;
                }
            }
            if (timeText != null)
            {
                int t = Mathf.Max(0, Mathf.CeilToInt(gm.PhaseTimeLeft));
                timeText.text = $"{t / 60}:{t % 60:00}";
            }
            if (levelText != null)
                levelText.text = $"Lv.{gm.Level}";
            if (grudgeText != null)
                grudgeText.text = $"원한 {gm.Grudge}";

            var p = Player.Instance;
            if (p != null)
                SetFill(healthFill, p.Health / Mathf.Max(1f, p.MaxHealth));
            SetFill(expFill, (float)gm.Exp / Mathf.Max(1, gm.ExpToNext));
        }

        static void SetFill(RectTransform fill, float ratio)
        {
            if (fill == null)
                return;
            Vector2 max = fill.anchorMax;
            max.x = Mathf.Clamp01(ratio);
            fill.anchorMax = max;
        }
    }
}
