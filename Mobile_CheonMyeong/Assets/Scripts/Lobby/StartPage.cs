using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 "시작" 화면: 정사각형 맵 그림 + 스테이지 이름 + 「맵 변경」(스테이지 목록 창) + 시작 버튼.
    /// 시작을 누르면 출전 확인 창: 얻을 수 있는 재화 · 나오는 원귀/보스 · 내 캐릭터(도트 · 영력 · 전투력 · 스탯 · 장비) → 「출전」.
    /// 재화 글은 지금 게임이 실제로 주는 값(웨이브 표 · 원귀 · 어린 억쇠 · 장비 표)에서 만든다.
    /// </summary>
    public class StartPage : MonoBehaviour
    {
        [System.Serializable]
        public class Monster
        {
            public string displayName;
            public Sprite sprite;
            [Tooltip("원귀 · 중형 · 중간 보스 · 최종 보스 등")]
            public string tag;
            [Tooltip("누르면 말풍선에 나오는 설명 (비우면 구분만)")]
            [TextArea] public string description;
        }

        [System.Serializable]
        public class Stage
        {
            public string mapId = "dalbam";
            public string displayName = "1스테이지 · 달밤의 폐장터";
            public Sprite art;
            [Tooltip("끄면 '준비 중'으로 시작할 수 없다")]
            public bool open = true;
            [Tooltip("재화 글에 쓰는 웨이브 표 (클리어 보너스)")]
            public WaveConfig waves;
            [Tooltip("하드 모드 웨이브 표 (보상 표시용, 비우면 하드를 고를 수 없음)")]
            public WaveConfig hardWaves;
            [Tooltip("재화 글에 쓰는 원귀 (엽전을 떨어뜨리는지)")]
            public EnemyStats[] enemies;
            [Tooltip("재화 글에 쓰는 중간 보스 (쫓아내면 엽전)")]
            public KidBossStats midBoss;
            [Tooltip("출전 확인 창에 보일 원귀 · 보스 (순서대로)")]
            public Monster[] monsters;
        }

        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Stage[] stages = { new Stage() };

        [Header("시작 화면")]
        [SerializeField] Image mapImage;
        [SerializeField] TMP_Text stageNameText;
        [SerializeField] Button changeMapButton;
        [SerializeField] Button startButton;
        [SerializeField] TMP_Text startLabel;

        [Header("난이도 (이지 클리어 후 하드)")]
        [SerializeField] Button easyButton;
        [SerializeField] Button hardButton;
        [Tooltip("하드 버튼 글 (잠겨 있으면 「이지 클리어 후」)")]
        [SerializeField] TMP_Text hardLabel;
        [SerializeField] Color difficultyOnColor = new Color(0.71f, 0.17f, 0.23f, 1f);
        [SerializeField] Color difficultyOffColor = new Color(0.19f, 0.19f, 0.24f, 1f);

        [Header("스테이지 목록 창")]
        [SerializeField] GameObject stagePanel;
        [SerializeField] Button[] stageCloseButtons;
        [Tooltip("스테이지 칸 하나 (꺼 둠, 스테이지 수만큼 복제). 자식 Art(Image) · Name(TMP) · State(TMP)")]
        [SerializeField] Button stageTemplate;
        [SerializeField] Color stageSelectedColor = new Color(0.45f, 0.13f, 0.18f, 1f);
        [SerializeField] Color stageNormalColor = new Color(0.19f, 0.19f, 0.24f, 1f);

        [Header("출전 확인 창")]
        [SerializeField] GameObject confirmPanel;
        [SerializeField] Button[] confirmCloseButtons;
        [SerializeField] TMP_Text confirmStageText;
        [Tooltip("「최초 클리어 보상」 / 「클리어 보상」 제목")]
        [SerializeField] TMP_Text rewardLabel;
        [Tooltip("보상 아이콘 칸 하나 (꺼 둠, 보상 수만큼 복제해 가로로 놓음). 자식 Icon(Image) · Count(TMP)")]
        [SerializeField] RectTransform rewardTemplate;
        [SerializeField, Min(0)] float rewardGap = 8f;
        [SerializeField] Sprite yeopjeonIcon;
        [SerializeField] Sprite ohsaekIcon;
        [SerializeField] Sprite diamondIcon;
        [Tooltip("장비 (칸 무작위)")]
        [SerializeField] Sprite equipIcon;
        [Tooltip("원귀 · 보스 칸 (순서대로, 남는 칸은 숨김). 자식 Image · Name(TMP) · Tag(TMP)")]
        [SerializeField] GameObject[] monsterSlots;
        [SerializeField] Image heroImage;
        [SerializeField] TMP_Text heroNameText;
        [Tooltip("영력 Lv · 전투력")]
        [SerializeField] TMP_Text heroLevelText;
        [Tooltip("체력 · 공격력 · 초당 공격 · 방어력")]
        [SerializeField] TMP_Text heroStatsText;
        [Tooltip("장착 장비 5칸 (머리 · 무복 · 부적 · 신발 · 노리개)")]
        [SerializeField] EquipCellView[] heroEquipCells;
        [SerializeField] Button deployButton;

        int _stage;
        readonly List<Button> _stageButtons = new List<Button>();
        readonly List<RectTransform> _rewardCells = new List<RectTransform>();

        void Awake()
        {
            if (startButton != null) startButton.onClick.AddListener(OpenConfirm);
            if (changeMapButton != null) changeMapButton.onClick.AddListener(OpenStages);
            if (deployButton != null) deployButton.onClick.AddListener(StartGame);
            if (easyButton != null) easyButton.onClick.AddListener(() => { SceneFlow.HardMode = false; Refresh(); });
            if (hardButton != null) hardButton.onClick.AddListener(() => { if (HardUnlocked(Current)) { SceneFlow.HardMode = true; Refresh(); } });
            Hook(stageCloseButtons, stagePanel);
            Hook(confirmCloseButtons, confirmPanel);
            if (stagePanel != null) stagePanel.SetActive(false);
            if (confirmPanel != null) confirmPanel.SetActive(false);
        }

        static void Hook(Button[] buttons, GameObject panel)
        {
            for (int i = 0; buttons != null && i < buttons.Length; i++)
                if (buttons[i] != null) buttons[i].onClick.AddListener(() => { if (panel != null) panel.SetActive(false); });
        }

        void OnEnable() { Refresh(); }

        Stage Current => stages != null && stages.Length > 0 ? stages[Mathf.Clamp(_stage, 0, stages.Length - 1)] : null;

        void Refresh()
        {
            var st = Current;
            if (st == null) return;
            if (mapImage != null && st.art != null) mapImage.sprite = st.art;
            if (stageNameText != null) stageNameText.text = st.displayName;
            bool can = st.open && !string.IsNullOrEmpty(st.mapId);
            if (startButton != null) startButton.interactable = can;
            if (startLabel != null) startLabel.text = can ? "시작" : "준비 중";
            if (changeMapButton != null) changeMapButton.interactable = stages.Length > 0;

            // 난이도: 하드는 그 스테이지를 이지로 깬 뒤에 열림
            bool hardOk = HardUnlocked(st);
            if (!hardOk) SceneFlow.HardMode = false;
            SetDifficultyColor(easyButton, !SceneFlow.HardMode);
            SetDifficultyColor(hardButton, SceneFlow.HardMode);
            if (hardButton != null) hardButton.interactable = hardOk;
            if (hardLabel != null) hardLabel.text = hardOk ? "하드" : "하드\n<size=65%>이지 클리어 후</size>";
        }

        bool HardUnlocked(Stage st) =>
            st != null && st.hardWaves != null && SaveData.Current.IsMapCleared(SceneFlow.ClearKey(st.mapId, false));

        WaveConfig WavesOf(Stage st) => SceneFlow.HardMode && st.hardWaves != null ? st.hardWaves : st.waves;

        void SetDifficultyColor(Button b, bool on)
        {
            if (b == null || b.targetGraphic == null) return;
            b.targetGraphic.color = on ? difficultyOnColor : difficultyOffColor;
        }

        // ───── 스테이지 목록 ─────

        void OpenStages()
        {
            if (stagePanel == null || stageTemplate == null) return;
            stageTemplate.gameObject.SetActive(false);
            while (_stageButtons.Count < stages.Length)
            {
                int k = _stageButtons.Count;
                var b = Instantiate(stageTemplate, stageTemplate.transform.parent);
                b.name = "Stage_" + (k + 1);
                b.onClick.AddListener(() => PickStage(k));
                _stageButtons.Add(b);
            }
            for (int i = 0; i < _stageButtons.Count; i++)
            {
                var b = _stageButtons[i];
                bool has = i < stages.Length;
                b.gameObject.SetActive(has);
                if (!has) continue;
                var st = stages[i];
                var art = b.transform.Find("Art");
                if (art != null && art.TryGetComponent<Image>(out var ai) && st.art != null) ai.sprite = st.art;
                SetText(b.transform, "Name", st.displayName);
                SetText(b.transform, "State", !st.open ? "준비 중" : SaveData.Current.IsMapCleared(st.mapId) ? "클리어" : i == _stage ? "선택 중" : "");
                if (b.targetGraphic != null) b.targetGraphic.color = i == _stage ? stageSelectedColor : stageNormalColor;
            }
            stagePanel.SetActive(true);
        }

        void PickStage(int i)
        {
            Sound.Play(Sfx.UiClick);
            if (i < 0 || i >= stages.Length) return;
            if (!stages[i].open) { Sound.Play(Sfx.UiClick, 0.7f); return; }
            _stage = i;
            Sound.Play(Sfx.PaperFlip, 1f, 0.5f);
            if (stagePanel != null) stagePanel.SetActive(false);
            Refresh();
        }

        static void SetText(Transform root, string child, string text)
        {
            var t = root.Find(child);
            if (t != null && t.TryGetComponent<TMP_Text>(out var tmp)) tmp.text = text;
        }

        // ───── 출전 확인 ─────

        void OpenConfirm()
        {
            var st = Current;
            if (st == null || !st.open || confirmPanel == null) { StartGame(); return; }
            if (confirmStageText != null)
                confirmStageText.text = SceneFlow.HardMode ? $"{st.displayName} · <color=#E0475B>하드</color>" : $"{st.displayName} · 이지";
            ShowRewards(st);

            for (int i = 0; monsterSlots != null && i < monsterSlots.Length; i++)
            {
                var slot = monsterSlots[i];
                if (slot == null) continue;
                bool has = st.monsters != null && i < st.monsters.Length;
                slot.SetActive(has);
                if (!has) continue;
                var m = st.monsters[i];
                var img = slot.transform.Find("Image");
                if (img != null && img.TryGetComponent<Image>(out var im)) { im.sprite = m.sprite; im.enabled = m.sprite != null; }
                SetText(slot.transform, "Name", m.displayName);
                SetText(slot.transform, "Tag", m.tag);
                var mm = m;
                InfoTip.Bind(slot, () => new InfoTip.Content
                {
                    title = mm.displayName,
                    body = string.IsNullOrEmpty(mm.description) ? mm.tag : mm.tag + "\n" + mm.description
                });
            }

            var c = catalog != null ? catalog.Selected : null;
            if (c != null)
            {
                var v = catalog.StatsOf(c);
                var g = catalog.growth;
                if (heroImage != null)
                {
                    heroImage.sprite = c.lobbyIdleFrames != null && c.lobbyIdleFrames.Length > 0 ? c.lobbyIdleFrames[0] : c.portrait;
                    heroImage.enabled = heroImage.sprite != null;
                }
                if (heroNameText != null) heroNameText.text = $"{c.displayName}  <size=70%>{c.weaponCaption}</size>";
                if (heroLevelText != null)
                {
                    int power = c.stats != null ? v.Power(c.stats, g) : 0;
                    heroLevelText.text = c.stats != null ? $"영력 Lv.{v.level} · 전투력 {NumFormat.Short(power)}" : "";
                    InfoTip.Bind(heroLevelText.gameObject, () => c.stats != null ? HeroDetail.PowerTip(power) : null);
                }
                if (heroStatsText != null)
                    heroStatsText.text = c.stats != null
                        ? $"체력 {v.maxHealth:N0}   공격력 {v.attackPower:N0}\n초당 공격 {v.attacksPerSecond:0.##}   방어력 {v.defense:0.#}"
                        : "";
                var cfg = catalog.equipment;
                for (int i = 0; heroEquipCells != null && i < heroEquipCells.Length; i++)
                {
                    var cell = heroEquipCells[i];
                    if (cell == null) continue;
                    var item = EquipmentRules.Equipped(c.characterId, i);
                    var sd = cfg != null ? cfg.SlotOf(i) : null;
                    if (item != null && cfg != null) cell.Set(cfg, item);
                    else cell.SetEmpty(sd != null ? sd.slotName : "");
                    var it = item;
                    InfoTip.Bind(cell.gameObject, () => it != null ? Rewards.Tip(cfg, it) : null);
                }
            }
            confirmPanel.SetActive(true);
        }

        /// <summary>클리어 보상을 아이콘 + 개수로 (최초 클리어 전이면 최초 보상)</summary>
        void ShowRewards(Stage st)
        {
            var items = new List<(Sprite icon, int count, RewardKind kind)>();
            bool first = !SaveData.Current.firstClearRewards.Contains(SceneFlow.ClearKey(st.mapId, SceneFlow.HardMode));
            var wv = WavesOf(st);
            var r = wv != null ? (first ? wv.firstClearReward : wv.repeatClearReward) : null;
            if (r != null)
            {
                if (r.yeopjeon > 0) items.Add((yeopjeonIcon, r.yeopjeon, RewardKind.Yeopjeon));
                if (r.ohsaekcheon > 0) items.Add((ohsaekIcon, r.ohsaekcheon, RewardKind.Ohsaekcheon));
                if (r.diamond > 0) items.Add((diamondIcon, r.diamond, RewardKind.Diamond));
                if (r.equipCount > 0) items.Add((equipIcon, r.equipCount, RewardKind.Equipment));
            }
            if (rewardLabel != null) rewardLabel.text = first ? "최초 클리어 보상" : "클리어 보상";
            if (rewardTemplate == null) return;
            rewardTemplate.gameObject.SetActive(false);
            while (_rewardCells.Count < items.Count)
            {
                var c = Instantiate(rewardTemplate, rewardTemplate.parent);
                c.name = "Reward_" + (_rewardCells.Count + 1);
                _rewardCells.Add(c);
            }
            float step = rewardTemplate.sizeDelta.x + rewardGap;
            for (int i = 0; i < _rewardCells.Count; i++)
            {
                var c = _rewardCells[i];
                bool has = i < items.Count;
                c.gameObject.SetActive(has);
                if (!has) continue;
                c.anchoredPosition = rewardTemplate.anchoredPosition + new Vector2(step * i, 0f);
                var icon = c.Find("Icon");
                if (icon != null && icon.TryGetComponent<Image>(out var im)) { im.sprite = items[i].icon; im.enabled = items[i].icon != null; }
                SetText(c, "Count", $"{items[i].count:N0}");
                var kind = items[i].kind;
                int amount = items[i].count;
                var cfg = catalog != null ? catalog.equipment : null;
                InfoTip.Bind(c.gameObject, () => kind == RewardKind.Equipment
                    ? Rewards.Tip(kind, amount, "등급 확률: " + Rewards.GradeOdds(r.equipGradeWeights, cfg))
                    : Rewards.Tip(kind, amount));
            }
        }

        void StartGame()
        {
            var st = Current;
            if (st == null || !st.open || string.IsNullOrEmpty(st.mapId)) return;
            if (confirmPanel != null) confirmPanel.SetActive(false);
            SceneFlow.SelectedMap = st.mapId;
            Sound.Repeat(Sfx.Drum, 2, 0.25f); // 출진
            SceneFlow.GoVia(SceneFlow.Game);
        }
    }
}
