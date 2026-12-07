using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 게임 화면 위쪽 정보 (PC 천명 HUD 구성을 세로로): 경험치 바·레벨, 초상화 + 체력 바, 웨이브·시간·엽전, 원한 4칸, 보스 바.
    /// 바 그림(Bar-Sheet)은 틀(아래) + 채움 + 테두리(위) 세 겹이고, 채움은 틀 그림의 빈 칸(구멍) 안에서만 늘어난다.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        /// <summary>채움 Image 하나와 그 그림 틀 안의 빈 칸 가로 범위 (부모 기준 0~1)</summary>
        [Serializable]
        public class Fill
        {
            public RectTransform rect;
            [Range(0, 1)] public float xMin;
            [Range(0, 1)] public float xMax = 1f;

            public void Set(float ratio)
            {
                if (rect == null) return;
                Vector2 a = rect.anchorMin, b = rect.anchorMax;
                a.x = xMin;
                b.x = Mathf.Lerp(xMin, xMax, Mathf.Clamp01(ratio));
                rect.anchorMin = a;
                rect.anchorMax = b;
            }

            public void SetRange(float min, float max, float yMin, float yMax)
            {
                xMin = min; xMax = max;
                if (rect == null) return;
                rect.anchorMin = new Vector2(min, yMin);
                rect.anchorMax = new Vector2(max, yMax);
            }
        }

        /// <summary>보스 종류별 바 틀 (억쇠 3칸 / 어린 억쇠 1칸)</summary>
        [Serializable]
        public class BossFrame
        {
            public Sprite frame;
            public Sprite ring;
            [Tooltip("틀 그림 속 빈 칸 (왼, 아래, 오른, 위) 0~1")]
            public Vector4 hole;
        }

        [Tooltip("웨이브 글. 시간 글(timeText)을 비우면 '웨이브 1/10 · 01:15'처럼 한 줄로 쓴다")]
        [SerializeField] TMP_Text waveText;
        [SerializeField] TMP_Text timeText;
        [Tooltip("체력 숫자 (150 / 150)")]
        [SerializeField] TMP_Text healthText;
        [SerializeField] TMP_Text levelText;
        [SerializeField] TMP_Text grudgeText;
        [Tooltip("경험치 바 위 숫자: 모은 영혼 / 레벨업에 필요한 영혼")]
        [SerializeField] TMP_Text expText;
        [SerializeField] TMP_Text coinText;
        [Tooltip("고른 캐릭터 초상화")]
        [SerializeField] Image portraitImage;
        [SerializeField] Fill health = new Fill();
        [SerializeField] Fill exp = new Fill();

        [Header("원한 4칸 (맑음·짙음·한·폭주)")]
        [SerializeField] Fill[] grudgeSegments;
        [Tooltip("단계를 넘긴 칸의 색 (테두리 그림에 곱함)")]
        [SerializeField] Color passedRingColor = new Color(0.53f, 0.13f, 0.19f, 1f);
        [Tooltip("아직 넘기지 않은 칸의 색")]
        [SerializeField] Color ringColor = Color.white;
        [SerializeField] Image[] grudgeRings;

        [Header("보스 체력 바")]
        [SerializeField] GameObject bossBar;
        [SerializeField] TMP_Text bossNameText;
        [SerializeField] Image bossFrameImage;
        [SerializeField] Image bossRingImage;
        [SerializeField] Fill bossFill = new Fill();
        [Tooltip("칸 나눔 선 (억쇠 3칸이면 2개 사용)")]
        [SerializeField] RectTransform[] bossDividers;
        [SerializeField] BossFrame eoksoeFrame;
        [SerializeField] BossFrame kidFrame;

        Boss _shownBoss;
        bool _portraitSet;

        public void Refresh(GameManager gm)
        {
            int tl = Mathf.Max(0, Mathf.CeilToInt(gm.PhaseTimeLeft));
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
                        waveText.text = gm.IsFinalBattle ? "최종전" : $"웨이브 {Mathf.Max(1, gm.WaveNumber)}/{gm.WaveCount}";
                        break;
                }
                if (timeText == null) waveText.text += $" · {tl / 60:00}:{tl % 60:00}";
            }
            if (timeText != null)
            {
                int t = Mathf.Max(0, Mathf.CeilToInt(gm.PhaseTimeLeft));
                timeText.text = $"{t / 60}:{t % 60:00}";
            }
            if (levelText != null) levelText.text = $"Lv.{gm.Level}";
            if (grudgeText != null)
            {
                // 지금 원한 / 다음 단계 기준 (폭주면 기준 없음)
                int[] th = gm.GrudgeThresholds;
                int st = gm.GrudgeStage;
                grudgeText.text = th != null && st < th.Length
                    ? $"원한 {gm.Grudge:N0} / {th[st]:N0} · {gm.GrudgeStageName}"
                    : $"원한 {gm.Grudge:N0} · {gm.GrudgeStageName}";
            }
            if (expText != null) expText.text = $"{gm.Exp:N0} / {gm.ExpToNext:N0}";
            if (coinText != null) coinText.text = $"{gm.RunCoins}";

            var p = Player.Instance;
            if (!_portraitSet && p != null && portraitImage != null)
            {
                _portraitSet = true;
                if (p.Character != null && p.Character.portrait != null) portraitImage.sprite = p.Character.portrait;
            }
            if (p != null) health.Set(p.Health / Mathf.Max(1f, p.MaxHealth));
            if (p != null && healthText != null)
            {
                string t = $"{Mathf.CeilToInt(p.Health):N0} / {Mathf.CeilToInt(p.MaxHealth):N0}";
                if (p.Shield >= 1f) t += $" <color=#9FD8FF>+{Mathf.FloorToInt(p.Shield):N0}</color>"; // 신내림 보호막
                healthText.text = t;
            }
            exp.Set((float)gm.Exp / Mathf.Max(1, gm.ExpToNext));
            RefreshGrudge(gm);
            RefreshBoss(gm.CurrentBoss);
        }

        void RefreshGrudge(GameManager gm)
        {
            if (grudgeSegments == null) return;
            int[] th = gm.GrudgeThresholds;
            int stage = gm.GrudgeStage;
            for (int i = 0; i < grudgeSegments.Length; i++)
            {
                float lo = i == 0 ? 0f : (th != null && i - 1 < th.Length ? th[i - 1] : 0f);
                float hi = th != null && i < th.Length ? th[i] : lo + Mathf.Max(1f, lo);
                float ratio = gm.Grudge <= lo ? 0f : Mathf.Clamp01((gm.Grudge - lo) / Mathf.Max(1f, hi - lo));
                grudgeSegments[i].Set(ratio);
                if (grudgeRings != null && i < grudgeRings.Length && grudgeRings[i] != null)
                    grudgeRings[i].color = i < stage || stage == 3 ? passedRingColor : ringColor;
            }
        }

        void RefreshBoss(Boss boss)
        {
            if (bossBar == null) return;
            bool show = boss != null;
            if (bossBar.activeSelf != show) bossBar.SetActive(show);
            if (!show) { _shownBoss = null; return; }

            if (boss != _shownBoss)
            {
                _shownBoss = boss;
                BossFrame f = boss is EorinEoksoeBoss ? kidFrame : eoksoeFrame;
                if (f != null)
                {
                    if (bossFrameImage != null && f.frame != null) bossFrameImage.sprite = f.frame;
                    if (bossRingImage != null && f.ring != null) bossRingImage.sprite = f.ring;
                    bossFill.SetRange(f.hole.x, f.hole.z, f.hole.y, f.hole.w);
                }
                if (bossNameText != null) bossNameText.text = boss.DisplayName;
            }
            bossFill.Set(boss.Health / Mathf.Max(1f, boss.MaxHealth));
            for (int i = 0; bossDividers != null && i < bossDividers.Length; i++)
            {
                if (bossDividers[i] == null) continue;
                bool on = i < boss.Bars - 1;
                if (bossDividers[i].gameObject.activeSelf != on) bossDividers[i].gameObject.SetActive(on);
                if (!on) continue;
                float x = Mathf.Lerp(bossFill.xMin, bossFill.xMax, (i + 1f) / boss.Bars);
                var a = bossFill.rect != null ? bossFill.rect.anchorMin : Vector2.zero;
                var b = bossFill.rect != null ? bossFill.rect.anchorMax : Vector2.one;
                bossDividers[i].anchorMin = new Vector2(x, a.y);
                bossDividers[i].anchorMax = new Vector2(x, b.y);
            }
        }
    }
}
