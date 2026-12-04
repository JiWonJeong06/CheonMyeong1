using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 장비 합성 창 (영웅 화면 「합성」): 재료 3칸 → 결과 1칸. 아래 후보 목록에서 재료를 고른다.
    /// 후보 = 잠금 · 장착 중이 아니고 +5 이상인 장비. 첫 재료를 고르면 같은 칸 · 같은 등급만 남는다.
    /// 성공률은 기본 + 실패 보너스를 따로 보여 준다. 실패하면 엽전만 잃고 재료는 그대로 남는다.
    /// </summary>
    public class EquipSynthPanel : MonoBehaviour
    {
        [SerializeField] CharacterCatalog catalog;
        [SerializeField] Button outsideButton;
        [SerializeField] Button closeButton;
        [SerializeField] EquipCellView[] materialCells;
        [SerializeField] EquipCellView resultCell;
        [Tooltip("성공률 (기본 + 실패 보너스)")]
        [SerializeField] TMP_Text rateText;
        [Tooltip("조건 · 결과 안내")]
        [SerializeField] TMP_Text messageText;
        [SerializeField] Button synthButton;
        [SerializeField] TMP_Text synthLabel;
        [Tooltip("후보 목록 칸 하나 (꺼 둠, 필요한 만큼 복제)")]
        [SerializeField] EquipCellView candidateTemplate;
        [SerializeField] TMP_Text emptyListText;

        [SerializeField] Color successColor = new Color(0.95f, 0.8f, 0.35f, 1f);
        [SerializeField] Color failColor = new Color(0.85f, 0.4f, 0.4f, 1f);
        [SerializeField] Color normalColor = new Color(0.8f, 0.8f, 0.85f, 1f);

        readonly List<EquipItem> _mats = new List<EquipItem>();
        readonly List<EquipItem> _candidates = new List<EquipItem>();
        readonly List<EquipCellView> _pool = new List<EquipCellView>();
        EquipItem _lastResult;
        string _message;
        Color _messageColor;

        EquipmentConfig Cfg => catalog != null ? catalog.equipment : null;

        void Awake()
        {
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (synthButton != null) synthButton.onClick.AddListener(Synthesize);
            for (int i = 0; materialCells != null && i < materialCells.Length; i++)
                if (materialCells[i] != null) materialCells[i].Clicked += RemoveMaterial;
        }

        public void Open()
        {
            _mats.Clear();
            _lastResult = null;
            _message = null;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close() { gameObject.SetActive(false); }

        void RemoveMaterial(EquipCellView v)
        {
            if (v.Item == null) return;
            _mats.Remove(v.Item);
            Refresh();
        }

        void AddMaterial(EquipCellView v)
        {
            var cfg = Cfg;
            if (cfg == null || v.Item == null) return;
            if (_mats.Contains(v.Item)) _mats.Remove(v.Item);
            else if (_mats.Count < cfg.synthCount) _mats.Add(v.Item);
            _lastResult = null;
            _message = null;
            Refresh();
        }

        void Refresh()
        {
            var cfg = Cfg;
            if (cfg == null) return;
            var save = SaveData.Current;
            _mats.RemoveAll(m => !save.equipment.Contains(m) || !EquipmentRules.CanBeMaterial(cfg, m));

            // 재료 칸
            for (int i = 0; materialCells != null && i < materialCells.Length; i++)
            {
                if (materialCells[i] == null) continue;
                if (i < _mats.Count) materialCells[i].Set(cfg, _mats[i]);
                else materialCells[i].SetEmpty("재료");
            }

            // 결과 칸 · 성공률
            EquipItem first = _mats.Count > 0 ? _mats[0] : null;
            if (resultCell != null)
            {
                if (_lastResult != null) resultCell.Set(cfg, _lastResult);
                else if (first != null) resultCell.Set(cfg, new EquipItem { slot = first.slot, grade = first.grade + 1 });
                else resultCell.SetEmpty("결과");
            }
            if (rateText != null)
            {
                if (first == null) rateText.text = "성공률 -";
                else
                {
                    var g = cfg.GradeOf(first.grade);
                    float baseRate = g != null ? g.synthRate : 0f;
                    float bonus = EquipmentRules.FailBonus(cfg, first.grade);
                    float total = EquipmentRules.SuccessRate(cfg, first.grade);
                    rateText.text = bonus > 0f
                        ? $"성공률 {total * 100f:0}%  (기본 {baseRate * 100f:0}% + 실패 보너스 {bonus * 100f:0}%)"
                        : $"성공률 {total * 100f:0}%";
                }
            }

            // 버튼
            int cost = first != null && cfg.GradeOf(first.grade) != null ? cfg.GradeOf(first.grade).synthCost : 0;
            bool ready = _mats.Count == cfg.synthCount;
            if (synthLabel != null) synthLabel.text = first != null ? $"합성\n엽전 {cost:N0}" : "합성";
            if (synthButton != null) synthButton.interactable = ready && save.yeopjeon >= cost;
            if (messageText != null)
            {
                if (_message != null) { messageText.text = _message; messageText.color = _messageColor; }
                else
                {
                    messageText.text = $"같은 장비(같은 칸 · 같은 등급) {cfg.synthCount}개, 모두 +{cfg.synthMinEnhance} 이상. 잠금 · 장착 중인 장비는 쓸 수 없습니다. 실패하면 엽전만 잃고 다음 성공률이 오릅니다.";
                    messageText.color = normalColor;
                }
            }

            // 후보 목록
            _candidates.Clear();
            foreach (var it in save.equipment)
            {
                if (!EquipmentRules.CanBeMaterial(cfg, it)) continue;
                if (first != null && (it.slot != first.slot || it.grade != first.grade)) continue;
                _candidates.Add(it);
            }
            _candidates.Sort(EquipmentRules.Compare);
            EquipCellView.Ensure(candidateTemplate, _pool, _candidates.Count, AddMaterial);
            for (int i = 0; i < _candidates.Count; i++)
                _pool[i].Set(cfg, _candidates[i], _mats.Contains(_candidates[i]));
            if (emptyListText != null)
            {
                emptyListText.gameObject.SetActive(_candidates.Count == 0);
                emptyListText.text = $"합성할 수 있는 장비가 없습니다 (+{cfg.synthMinEnhance} 이상 강화 필요)";
            }
        }

        void Synthesize()
        {
            var cfg = Cfg;
            if (cfg == null) return;
            int grade = _mats.Count > 0 ? _mats[0].grade : 0;
            var r = EquipmentRules.Synthesize(cfg, _mats, out var result);
            switch (r)
            {
                case EquipmentRules.SynthResult.Success:
                    Sound.Play(Sfx.BellRise);
                    Sound.Play(Sfx.Gong);
                    _mats.Clear();
                    _lastResult = result;
                    _message = $"합성 성공! {cfg.ItemName(result)}";
                    _messageColor = successColor;
                    break;
                case EquipmentRules.SynthResult.Failed:
                    Sound.Play(Sfx.PaperBurn);
                    _message = $"합성 실패… 엽전만 잃었습니다. 다음 성공률 +{cfg.synthFailBonus * 100f:0}% (지금 {EquipmentRules.SuccessRate(cfg, grade) * 100f:0}%)";
                    _messageColor = failColor;
                    break;
                default:
                    Sound.Play(Sfx.UiClick, 0.7f);
                    break;
            }
            Refresh();
        }
    }
}
