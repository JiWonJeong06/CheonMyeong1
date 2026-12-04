using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CheonMyeong
{
    /// <summary>
    /// 로비 상점: 위 탭 3개 [뽑기 | 다이아 | 오색천].
    /// 지금 동작하는 것은 오색천(다이아 50, 하루 3개)뿐. 뽑기 · 다이아 묶음(인앱 결제) · 광고 보기는 「준비 중」 —
    /// 수익 모델 · 대상 연령을 정하고 정지원 확인을 받은 뒤 연결한다 (유료 확률형 아이템 · 결제 · 광고 SDK).
    /// </summary>
    public class ShopScreen : MonoBehaviour
    {
        [SerializeField] ShopConfig config;
        [Tooltip("탭 버튼 (뽑기 · 다이아 · 오색천)")]
        [SerializeField] Button[] tabButtons;
        [Tooltip("탭마다 보일 판 (탭 버튼과 같은 순서)")]
        [SerializeField] GameObject[] tabPanels;
        [Tooltip("처음 열 탭 번호")]
        [SerializeField, Min(0)] int startTab = 2;
        [SerializeField] Color tabSelectedColor = new Color(0.71f, 0.17f, 0.23f, 1f);
        [SerializeField] Color tabNormalColor = new Color(0.19f, 0.19f, 0.24f, 1f);

        [Header("다이아 탭")]
        [Tooltip("가진 다이아 (무료 · 유료)")]
        [SerializeField] TMP_Text diamondBalanceText;

        [Header("오색천 탭")]
        [SerializeField] TMP_Text ohsaekPriceText;
        [SerializeField] TMP_Text ohsaekRemainText;
        [SerializeField] Button ohsaekBuyButton;
        [SerializeField] TMP_Text ohsaekBuyLabel;
        [Tooltip("가진 오색천")]
        [SerializeField] TMP_Text ohsaekOwnedText;

        int _tab;

        void Awake()
        {
            for (int i = 0; tabButtons != null && i < tabButtons.Length; i++)
            {
                int k = i;
                if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => SelectTab(k));
            }
            if (ohsaekBuyButton != null) ohsaekBuyButton.onClick.AddListener(BuyOhsaek);
            _tab = startTab;
        }

        void OnEnable()
        {
            SaveData.Changed += Refresh;
            SelectTab(_tab);
        }

        void OnDisable() { SaveData.Changed -= Refresh; }

        void SelectTab(int i)
        {
            int n = tabPanels != null ? tabPanels.Length : 0;
            _tab = n > 0 ? Mathf.Clamp(i, 0, n - 1) : 0;
            for (int k = 0; k < n; k++)
                if (tabPanels[k] != null) tabPanels[k].SetActive(k == _tab);
            for (int k = 0; tabButtons != null && k < tabButtons.Length; k++)
                if (tabButtons[k] != null && tabButtons[k].targetGraphic != null)
                    tabButtons[k].targetGraphic.color = k == _tab ? tabSelectedColor : tabNormalColor;
            Refresh();
        }

        void Refresh()
        {
            var save = SaveData.Current;
            if (diamondBalanceText != null)
                diamondBalanceText.text = $"가진 다이아 {save.Diamonds:N0}\n<size=75%>무료 {save.diamondFree:N0} · 유료 {save.diamondPaid:N0}  (쓸 때는 무료부터)</size>";
            if (config == null) return;
            int left = Mathf.Max(0, config.ohsaekcheonDailyLimit - save.OhsaekBoughtToday);
            bool canPay = save.Diamonds >= config.ohsaekcheonPrice;
            if (ohsaekPriceText != null) ohsaekPriceText.text = $"다이아 {config.ohsaekcheonPrice}";
            if (ohsaekRemainText != null) ohsaekRemainText.text = $"오늘 남은 개수 {left}/{config.ohsaekcheonDailyLimit}";
            if (ohsaekOwnedText != null) ohsaekOwnedText.text = $"가진 오색천 {save.ohsaekcheon}";
            if (ohsaekBuyButton != null) ohsaekBuyButton.interactable = left > 0 && canPay;
            if (ohsaekBuyLabel != null) ohsaekBuyLabel.text = left <= 0 ? "내일 다시" : canPay ? "구매" : "다이아 부족";
        }

        void BuyOhsaek()
        {
            if (config == null) return;
            if (SaveData.Current.TryBuyOhsaekcheon(config.ohsaekcheonPrice, config.ohsaekcheonDailyLimit))
            {
                Sound.Play(Sfx.Coin);
                Sound.Play(Sfx.BellRise);
            }
            else Sound.Play(Sfx.UiClick, 0.7f);
        }
    }
}
