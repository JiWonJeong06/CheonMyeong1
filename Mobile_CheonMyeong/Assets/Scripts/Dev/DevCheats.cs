using UnityEngine;
using UnityEngine.InputSystem;

namespace CheonMyeong
{
    /// <summary>
    /// 개발자 키 (PC 천명과 같은 키). 에디터와 Development Build에서만 생긴다 (정식 빌드엔 오브젝트 자체가 없음).
    /// PC에 있던 실행 인자 "-cheats"는 넣지 않았다 (CLAUDE.md: 커맨드라인 인자를 믿지 않는다).
    ///
    /// 어디서나: F3 / F4 = 엽전 · 영옥 · 오색천 모두 -1,000 / +1,000 (Shift ×10) · Ctrl+F3 / F4 = 오색천 -5 / +5 · Alt+F3 / F4 = 무료 영옥 -100 / +100 (Shift ×10) · Alt+F5 = 오늘 출석을 다시 받을 수 있게 · F8 = 신내림 초기화 · F9 = 키 안내 보이기/숨기기
    ///           Ctrl+F6 = 무작위 장비 1개 (Ctrl+Shift = 10개, 등급도 무작위) · Shift+F12 = 저장 데이터 전체 초기화 (실수로 누르지 않게 Shift 같이)
    /// 게임 중:  F1 = 웨이브·대기 시간 1 → 3 → 5배속 · F2 = 지금 단계 바로 끝내기 · F5 / F10 / F11 = 5웨이브 / 10웨이브 / 최종전으로
    ///           F6 = 즉시 레벨업 (Shift = 5레벨) · F7 = 무적 켜기/끄기
    /// 노트북은 F키가 밝기·볼륨이면 Fn을 같이 눌러야 한다.
    /// </summary>
    public sealed class DevCheats : MonoBehaviour
    {
        public const int Step = 1000;
        const float MessageSeconds = 2.5f;
        const string HelpText =
            "[DEV] F3/F4 엽전·영옥·오색천 -/+1000 (Shift ×10) · Ctrl+F3/F4 오색천 -/+5 · Alt+F3/F4 영옥 -/+100 (Shift ×10) · Alt+F5 출석 다시 · Ctrl+F6 장비 (Shift 10) · F8 신내림 초기화 · Shift+F12 데이터 전체 초기화 · F9 안내 숨기기\n" +
            "게임: F1 배속 · F2 단계 끝 · F5/F10/F11 이동 · F6 레벨업 (Shift 5) · F7 무적";
        static readonly float[] TimerScales = { 1f, 3f, 5f };

        static DevCheats _instance;
        static string _message;
        static float _messageUntil;

        bool _showHelp;
        int _timerScaleIndex;
        GUIStyle _style;

        /// <summary>개발자 키를 쓸 수 있는지 (에디터 · Development Build)</summary>
        public static bool Enabled => Application.isEditor || Debug.isDebugBuild;

        /// <summary>F7 무적</summary>
        public static bool GodMode { get; private set; }

        /// <summary>F1 웨이브·대기 시간 배속</summary>
        public static float TimerScale { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
            GodMode = false;
            TimerScale = 1f;
            _message = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (_instance != null || !Enabled)
                return;
            var go = new GameObject("[Dev] Cheats");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DevCheats>();
        }

        public static void Notify(string text)
        {
            _message = text;
            _messageUntil = Time.unscaledTime + MessageSeconds;
            Debug.Log("[CheonMyeong] (개발자) " + text);
        }

        void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null)
                return;
            bool shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;

            if (k.f9Key.wasPressedThisFrame) _showHelp = !_showHelp;
            if (k.f8Key.wasPressedThisFrame) ResetSinnaerim();
            if (k.f12Key.wasPressedThisFrame)
            {
                if (shift)
                {
                    SaveData.DebugResetAll();
                    Notify("저장 데이터 전체 초기화 (엽전·해금·신내림·스토리·설정)");
                }
                else Notify("데이터 전체 초기화는 Shift+F12");
            }
            bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
            int sign = k.f4Key.wasPressedThisFrame ? 1 : k.f3Key.wasPressedThisFrame ? -1 : 0;
            bool alt = k.leftAltKey.isPressed || k.rightAltKey.isPressed;
            if (sign != 0 && alt)
            {
                int dd = sign * 100 * (shift ? 10 : 1);
                SaveData.Current.DebugAdjustDiamond(dd);
                Notify($"영옥 {(dd > 0 ? "+" : "")}{dd:N0} → {SaveData.Current.Diamonds:N0}");
            }
            else if (sign != 0 && ctrl)
            {
                SaveData.Current.DebugAdjustOhsaekcheon(sign * 5);
                Notify($"오색천 {(sign > 0 ? "+5" : "-5")} → {SaveData.Current.ohsaekcheon}");
            }
            else if (sign != 0)
            {
                // F3 / F4 = 엽전 · 영옥 · 오색천 모두 -1,000 / +1,000 (2026-12-05 사용자 요청)
                int delta = sign * Step * (shift ? 10 : 1);
                var s = SaveData.Current;
                s.DebugAdjustYeopjeon(delta);
                s.DebugAdjustDiamond(delta);
                s.DebugAdjustOhsaekcheon(delta);
                Notify($"엽전 · 영옥 · 오색천 {(delta > 0 ? "+" : "")}{delta:N0} → 엽전 {s.yeopjeon:N0} · 영옥 {s.Diamonds:N0} · 오색천 {s.ohsaekcheon:N0}");
            }

            if (k.f5Key.wasPressedThisFrame && alt)
            {
                SaveData.Current.DebugRewindAttendanceDay();
                Notify("출석: 오늘 칸을 다시 받을 수 있게");
                return; // 게임 중 F5(5웨이브)와 겹치지 않게
            }

            if (k.f6Key.wasPressedThisFrame && ctrl)
            {
                AddRandomEquipment(shift ? 10 : 1);
                return; // 게임 중 F6 레벨업과 겹치지 않게
            }

            if (k.f7Key.wasPressedThisFrame)
            {
                GodMode = !GodMode;
                Notify(GodMode ? "무적 켬" : "무적 끔");
            }

            GameManager gm = GameManager.Instance;
            if (gm == null)
                return;
            if (k.f1Key.wasPressedThisFrame)
            {
                _timerScaleIndex = (_timerScaleIndex + 1) % TimerScales.Length;
                TimerScale = TimerScales[_timerScaleIndex];
                Notify($"웨이브 시간 {TimerScale:0}배속");
            }
            if (k.f2Key.wasPressedThisFrame) { gm.DebugEndPhase(); Notify("지금 단계 끝"); }
            if (k.f5Key.wasPressedThisFrame) { gm.DebugSkipToWave(5); Notify("5웨이브로"); }
            else if (k.f10Key.wasPressedThisFrame) { gm.DebugSkipToWave(10); Notify("10웨이브로"); }
            else if (k.f11Key.wasPressedThisFrame) { gm.DebugSkipToFinal(); Notify("최종전으로"); }
            if (k.f6Key.wasPressedThisFrame)
            {
                int n = shift ? 5 : 1;
                gm.DebugLevelUp(n);
                Notify($"레벨업 +{n}");
            }
        }

        static void AddRandomEquipment(int count)
        {
            var all = Resources.FindObjectsOfTypeAll<EquipmentConfig>();
            if (all == null || all.Length == 0) { Notify("장비 표(EquipmentConfig)를 찾지 못함"); return; }
            var cfg = all[0];
            int added = 0;
            for (int i = 0; i < count; i++)
                if (EquipmentRules.AddRandom(cfg, Random.Range(0, cfg.GradeCount), false) != null) added++;
            SaveData.Current.Save();
            Notify(added < count ? $"장비 +{added} (가방 가득 참)" : $"장비 +{added} → 가방 {SaveData.Current.equipment.Count}/{cfg.bagSize}");
        }

        static void ResetSinnaerim()
        {
            string id = SkillTreeScreen.FocusedCharacterId;
            if (string.IsNullOrEmpty(id)) id = SaveData.Current.selectedCharacter;
            if (string.IsNullOrEmpty(id)) return;
            SaveData.Current.DebugResetNodes(id);
            Notify("신내림 초기화: " + id);
        }

        void OnGUI()
        {
            if (_style == null)
                _style = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            float w = Screen.width - 16f;
            string overlay = TimerScale > 1f || GodMode
                ? "[DEV]" + (TimerScale > 1f ? $" 시간 x{TimerScale:0}" : "") + (GodMode ? " 무적" : "")
                : null;
            if (overlay != null)
                GUI.Label(new Rect(8f, 8f, w, 24f), overlay, _style);
            if (_showHelp)
                GUI.Label(new Rect(8f, Screen.height - 120f, w, 60f), HelpText, _style);
            if (_message != null && Time.unscaledTime < _messageUntil)
                GUI.Label(new Rect(8f, Screen.height - 56f, w, 24f), _message, _style);
        }
    }
}
