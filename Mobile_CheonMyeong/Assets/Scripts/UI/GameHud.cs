using TMPro;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 게임 화면 위쪽 정보: 웨이브·남은 시간, 체력 바, 레벨·경험치 바, 원한(단계), 엽전, 보스 체력 바.
    /// 바는 채움 Image의 오른쪽 앵커(anchorMax.x)를 0~1로 바꿔서 표시한다.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        [SerializeField] TMP_Text waveText;
        [SerializeField] TMP_Text timeText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text grudgeText;
        [SerializeField] TMP_Text coinText;
        [SerializeField] RectTransform healthFill;
        [SerializeField] RectTransform expFill;

        [Header("보스 체력 바")]
        [SerializeField] GameObject bossBar;
        [SerializeField] TMP_Text bossNameText;
        [SerializeField] RectTransform bossFill;
        [Tooltip("칸 나눔 선 (억쇠 3칸이면 2개 사용)")]
        [SerializeField] RectTransform[] bossDividers;

        public void Refresh(GameManager gm)
        {
            if (waveText != null)
            {
                switch (gm.CurrentPhase)
                {
                    case GameManager.Phase.Preparation: waveText.text = "준비"; break;
                    case GameManager.Phase.Intermission: waveText.text = "정비"; break;
                    case GameManager.Phase.BossIntro: waveText.text = "보스가 온다"; break;
                    case GameManager.Phase.MidBoss: waveText.text = $"{gm.WaveNumber} / {gm.WaveCount} 웨이브 · 중간 보스"; break;
                    case GameManager.Phase.FinalBattle: waveText.text = "최종전"; break;
                    default:
                        waveText.text = gm.IsFinalBattle ? "최종전" : $"{Mathf.Max(1, gm.WaveNumber)} / {gm.WaveCount} 웨이브";
                        break;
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
                grudgeText.text = $"원한 {gm.Grudge} · {gm.GrudgeStageName}";
            if (coinText != null)
                coinText.text = $"엽전 {gm.RunCoins}";

            var p = Player.Instance;
            if (p != null)
                SetFill(healthFill, p.Health / Mathf.Max(1f, p.MaxHealth));
            SetFill(expFill, (float)gm.Exp / Mathf.Max(1, gm.ExpToNext));

            Boss boss = gm.CurrentBoss;
            if (bossBar != null)
            {
                bool show = boss != null;
                if (bossBar.activeSelf != show) bossBar.SetActive(show);
                if (show)
                {
                    if (bossNameText != null) bossNameText.text = boss.DisplayName;
                    SetFill(bossFill, boss.Health / Mathf.Max(1f, boss.MaxHealth));
                    for (int i = 0; bossDividers != null && i < bossDividers.Length; i++)
                    {
                        if (bossDividers[i] == null) continue;
                        bool on = i < boss.Bars - 1;
                        bossDividers[i].gameObject.SetActive(on);
                        if (on)
                        {
                            float x = (i + 1f) / boss.Bars;
                            bossDividers[i].anchorMin = new Vector2(x, 0f);
                            bossDividers[i].anchorMax = new Vector2(x, 1f);
                        }
                    }
                }
            }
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
