using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 장비 상세 (아래에서 올라오는 창): 그림 · 이름(등급 색) · +강화 / 주 스탯 1줄 + 부 스탯 줄 /
    /// 장착·해제 · 강화(엽전) · 잠금 · 분해(돌려받는 엽전). 강화하면 오른 줄이 반짝인다.
    /// 분해는 실수 방지로 두 번 누른다. 무구(캐릭터 고유 무기) 칸을 누르면 같은 창에 무기 설명만 보인다.
    /// </summary>
    public class EquipDetailPanel : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [Tooltip("바깥 (누르면 닫힘)")]
        [SerializeField] Button outsideButton;
        [SerializeField] Button closeButton;
        [SerializeField] EquipCellView cell;
        [SerializeField] TMP_Text nameText;
        [Tooltip("칸 이름 · 장착한 영웅")]
        [SerializeField] TMP_Text infoText;
        [Tooltip("0번 = 주 스탯, 1번부터 부 스탯")]
        [SerializeField] TMP_Text[] lineTexts;
        [SerializeField] Button equipButton;
        [SerializeField] TMP_Text equipLabel;
        [SerializeField] Button enhanceButton;
        [SerializeField] TMP_Text enhanceLabel;
        [SerializeField] Button lockButton;
        [SerializeField] TMP_Text lockLabel;
        [SerializeField] Button dismantleButton;
        [SerializeField] TMP_Text dismantleLabel;
        [Tooltip("버튼 줄 (무구 설명일 때 숨김)")]
        [SerializeField] GameObject buttonRow;

        [SerializeField] Color lineColor = new Color(0.9f, 0.9f, 0.92f, 1f);
        [SerializeField] Color mainLineColor = Color.white;
        [Tooltip("강화로 오른 줄이 반짝이는 색")]
        [SerializeField] Color flashColor = new Color(1f, 0.85f, 0.4f, 1f);
        [SerializeField, Min(0.1f)] float flashSeconds = 0.8f;

        EquipItem _item;
        string _heroId;
        bool _heroOwned;
        bool _confirmDismantle;
        int _flashLine = -99;
        float _flashLeft;

        EquipmentConfig Cfg => catalog != null ? catalog.equipment : null;

        void Awake()
        {
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (equipButton != null) equipButton.onClick.AddListener(ToggleEquip);
            if (enhanceButton != null) enhanceButton.onClick.AddListener(Enhance);
            if (lockButton != null) lockButton.onClick.AddListener(() => { EquipmentRules.ToggleLock(_item); _confirmDismantle = false; Refresh(); });
            if (dismantleButton != null) dismantleButton.onClick.AddListener(Dismantle);
        }

        /// <param name="heroId">지금 영웅 화면에 보이는 영웅 (장착 대상)</param>
        public void Open(EquipItem item, string heroId, bool heroOwned)
        {
            _item = item;
            _heroId = heroId;
            _heroOwned = heroOwned;
            _confirmDismantle = false;
            _flashLeft = 0f;
            gameObject.SetActive(true);
            Refresh();
        }

        /// <summary>무구 칸: 무기 이름 · 기본 공격 설명만</summary>
        public void OpenWeapon(CharacterCatalog.CharacterEntry c)
        {
            _item = null;
            gameObject.SetActive(true);
            if (cell != null) cell.SetEmpty(c.weaponCaption);
            if (nameText != null) { nameText.text = c.weaponCaption; nameText.color = mainLineColor; }
            if (infoText != null) infoText.text = $"무구 · {c.displayName} 고유 무기 (바꿀 수 없음)";
            for (int i = 0; lineTexts != null && i < lineTexts.Length; i++)
            {
                if (lineTexts[i] == null) continue;
                lineTexts[i].gameObject.SetActive(i == 0);
                if (i == 0) { lineTexts[i].text = c.basicAttackDescription; lineTexts[i].color = lineColor; }
            }
            if (buttonRow != null) buttonRow.SetActive(false);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        void OnEnable() { SaveData.Changed += OnSaveChanged; }
        void OnDisable() { SaveData.Changed -= OnSaveChanged; }

        void OnSaveChanged()
        {
            if (_item != null) Refresh();
        }

        void Update()
        {
            if (_flashLeft <= 0f || lineTexts == null) return;
            _flashLeft -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_flashLeft / flashSeconds);
            // 주 스탯(0번 줄)은 항상, 부 스탯은 오른 줄 하나
            if (lineTexts.Length > 0 && lineTexts[0] != null)
                lineTexts[0].color = Color.Lerp(mainLineColor, flashColor, k);
            int i = _flashLine + 1;
            if (_flashLine >= 0 && i < lineTexts.Length && lineTexts[i] != null)
                lineTexts[i].color = Color.Lerp(lineColor, flashColor, k);
        }

        void Refresh()
        {
            var cfg = Cfg;
            if (cfg == null || _item == null) return;
            if (!SaveData.Current.equipment.Contains(_item)) { Close(); return; }
            if (buttonRow != null) buttonRow.SetActive(true);
            if (cell != null) cell.Set(cfg, _item);
            Color gc = cfg.GradeColor(_item.grade);
            if (nameText != null)
            {
                nameText.text = cfg.ItemName(_item) + (_item.enhance > 0 ? $" +{_item.enhance}" : "");
                nameText.color = gc;
            }
            var slot = cfg.SlotOf(_item.slot);
            string owner = "";
            if (_item.IsEquipped && catalog != null)
            {
                var c = catalog.FindById(_item.owner);
                owner = $" · {(c != null ? c.displayName : _item.owner)} 장착 중";
            }
            if (infoText != null) infoText.text = $"{(slot != null ? slot.slotName : "")} · 강화 {_item.enhance}/{cfg.maxEnhance} · 점수 {EquipmentRules.Score(cfg, _item):N0}{owner}";

            // 스탯 줄
            for (int i = 0; lineTexts != null && i < lineTexts.Length; i++)
            {
                var t = lineTexts[i];
                if (t == null) continue;
                string s = null;
                if (i == 0)
                {
                    var st = EquipmentRules.MainStat(cfg, _item);
                    s = $"주  {cfg.Label(st)} {cfg.Format(st, EquipmentRules.MainValue(cfg, _item))}";
                    float mainGain = EquipmentRules.MainGain(cfg, _item);
                    if (mainGain > 0f) s += $"  <color=#7CE07C>({cfg.Format(st, mainGain)})</color>";
                }
                else if (i - 1 < _item.subs.Count)
                {
                    var l = _item.subs[i - 1];
                    s = $"부  {cfg.Label(l.stat)} {cfg.Format(l.stat, EquipmentRules.SubValue(cfg, _item, l))}";
                    // 강화로 오른 줄은 얼마나 올랐는지 (+n) — 2026-12-05
                    float gain = EquipmentRules.SubGain(cfg, _item, l);
                    if (gain > 0f) s += $"  <color=#7CE07C>({cfg.Format(l.stat, gain)})</color>";
                }
                t.gameObject.SetActive(s != null);
                if (s != null) { t.text = s; t.color = i == 0 ? mainLineColor : lineColor; }
            }

            // 버튼
            var save = SaveData.Current;
            bool mine = _item.owner == _heroId;
            if (equipLabel != null) equipLabel.text = mine ? "해제" : _item.IsEquipped ? "이 영웅에게 장착" : "장착";
            if (equipButton != null) equipButton.interactable = mine || _heroOwned;
            bool maxed = _item.enhance >= cfg.maxEnhance;
            int cost = cfg.EnhanceCost(_item.enhance + 1);
            if (enhanceLabel != null) enhanceLabel.text = maxed ? "최대 강화" : $"강화\n엽전 {cost:N0}";
            if (enhanceButton != null) enhanceButton.interactable = !maxed && save.yeopjeon >= cost;
            if (lockLabel != null) lockLabel.text = _item.locked ? "잠금 해제" : "잠금";
            int value = EquipmentRules.DismantleValue(cfg, _item);
            bool canD = EquipmentRules.CanDismantle(_item);
            if (dismantleLabel != null)
                dismantleLabel.text = !canD ? (_item.locked ? "잠김" : "장착 중") : _confirmDismantle ? $"한 번 더 누르면 분해\n+{value:N0}" : $"분해\n엽전 +{value:N0}";
            if (dismantleButton != null) dismantleButton.interactable = canD;
        }

        void ToggleEquip()
        {
            if (_item == null) return;
            if (_item.owner == _heroId) EquipmentRules.Unequip(_item);
            else if (_heroOwned) EquipmentRules.Equip(_item, _heroId);
            Sound.Play(Sfx.PaperFlip);
            _confirmDismantle = false;
            Refresh();
        }

        void Enhance()
        {
            var cfg = Cfg;
            if (cfg == null || _item == null) return;
            int? line = EquipmentRules.Enhance(cfg, _item);
            if (line.HasValue)
            {
                Sound.Play(Sfx.Coin);
                Sound.Play(Sfx.BellRise);
                _confirmDismantle = false;
                Refresh();
                _flashLine = line.Value;
                _flashLeft = flashSeconds;
            }
            else Sound.Play(Sfx.UiClick, 0.7f); // 엽전 부족 · 최대
        }

        void Dismantle()
        {
            var cfg = Cfg;
            if (cfg == null || !EquipmentRules.CanDismantle(_item)) return;
            if (!_confirmDismantle)
            {
                _confirmDismantle = true;
                Refresh();
                return;
            }
            EquipmentRules.Dismantle(cfg, _item);
            Sound.Play(Sfx.Coin);
            Sound.Play(Sfx.PaperBurn);
            Close();
        }
    }
}
