using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CheonMyeong
{
    /// <summary>
    /// 한 판의 흐름: 준비 → 웨이브 1~4 → 5 중간 보스 → 6~10 → 최종전(억쇠 3분) → 결과.
    /// 원귀 소환, 영혼·경험치·레벨업, 엽전, 원한(단계) 집계를 맡는다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum Phase { Preparation, Wave, Intermission, BossIntro, MidBoss, FinalBattle, LevelUp, Result }

        public static GameManager Instance { get; private set; }

        [Header("데이터")]
        [SerializeField] WaveConfig waveConfig;
        [SerializeField] Soul soulPrefab;
        [SerializeField] Coin coinPrefab;
        [Tooltip("원귀가 떨구는 엽전 그림")]
        [SerializeField] Sprite dropCoinSprite;
        [Tooltip("원귀가 떨구는 장비 (확률 · 등급은 CharacterCatalog의 장비 표)")]
        [SerializeField] EquipDrop equipDropPrefab;
        [Tooltip("레벨업 때 보여 줄 신통력 카드 수 (목록은 Player의 PlayerSintong)")]
        [SerializeField, Min(1)] int optionsPerLevelUp = 3;

        [Header("소리")]
        [Tooltip("원귀(일반 · 중형)가 쓰러질 때 퇴마 소리 (2026-12-05 사용자 요청으로 끔)")]
        [SerializeField] bool enemyDeathSound = false;

        [Header("보스")]
        [SerializeField] EorinEoksoeBoss midBossPrefab;
        [SerializeField] EoksoeBoss finalBossPrefab;
        [Tooltip("하드 모드 웨이브 표 (로비에서 하드를 고르면 waveConfig 대신 씀)")]
        [SerializeField] WaveConfig hardWaveConfig;
        [Tooltip("보스가 플레이어에게서 얼마나 떨어진 곳에 나오는지 (유닛)")]
        [SerializeField, Min(1)] float bossSpawnDistance = 5f;
        [Tooltip("원귀 부르기에 섞이는 중형 원귀 (아귀·역귀)")]
        [SerializeField] Enemy[] summonElitePrefabs;
        [Tooltip("맵 이름 (클리어 기록·스토리 열람에 쓴다)")]
        [SerializeField] string mapId = "dalbam";
        /// <summary>클리어 기록 이름 (하드는 「dalbam:hard」)</summary>
        string ClearKey => SceneFlow.ClearKey(mapId, HardMode);

        [Header("필요 영혼 = (기본 + 1차 × 레벨 + 2차 × 레벨²) × 배율  (기획서 10장). 2026-12-05 배율 0.2025: 10웨이브까지 다 잡으면(영혼 약 3,256) 50레벨")]
        [SerializeField] float expBase = 20f;
        [SerializeField] float expLinear = 11f;
        [SerializeField] float expQuadratic = 0.04f;
        [SerializeField] float expScale = 0.2025f;

        [Header("연결")]
        [SerializeField] Camera gameCamera;
        [SerializeField] GameHud hud;
        [SerializeField] LevelUpPanel levelUpPanel;
        [SerializeField] ResultPanel resultPanel;
        [SerializeField] PausePanel pausePanel;
        [Tooltip("HUD 오른쪽 위 일시정지 버튼")]
        [SerializeField] UnityEngine.UI.Button pauseButton;
        [Tooltip("원귀·영혼을 모아 둘 부모 (Hierarchy 정리용)")]
        [SerializeField] Transform spawnRoot;
        [Tooltip("원귀가 나타날 자리가 건물·나무와 겹치는지 볼 반지름 (유닛)")]
        [SerializeField, Min(0.05f)] float spawnClearRadius = 0.4f;
        [Tooltip("로비 씬 이름")]
        [SerializeField] string lobbyScene = "Lobby";

        [Header("소리")]
        [Tooltip("체력이 이 비율 아래면 북을 느리게 친다 (체력 위험)")]
        [SerializeField, Range(0f, 1f)] float lowHealthRatio = 0.3f;
        [SerializeField, Min(0.2f)] float lowHealthDrumSeconds = 1.1f;

        readonly Dictionary<Enemy, Stack<Enemy>> _enemyPools = new Dictionary<Enemy, Stack<Enemy>>();
        readonly Stack<Soul> _soulPool = new Stack<Soul>();
        readonly List<Soul> _activeSouls = new List<Soul>();
        readonly Stack<Coin> _coinPool = new Stack<Coin>();
        // 이번 판에 주운 장비 (칸, 등급). 결과 창 때 가방에 넣는다.
        readonly List<Vector2Int> _runEquip = new List<Vector2Int>();
        int _equipDropped;
        bool _bagFullMissed;
        bool _equipCommitted;
        readonly List<SintongChoice> _choiceBuffer = new List<SintongChoice>();
        float _expCarry;
        [Tooltip("칸이 다 차서 레벨업 대신 회복할 때 글자 색")]
        [SerializeField] Color healTextColor = new Color(0.5f, 1f, 0.55f, 1f);
        readonly Collider2D[] _overlap = new Collider2D[4];

        Phase _phase;
        Phase _phaseBeforeLevelUp;
        float _phaseTimer;
        int _waveIndex = -1;
        int _spawnedThisWave;
        float _spawnClock;
        int _pendingLevelUps;
        /// <summary>지금 싸우는 보스들 (하드: 어린 억쇠 2마리, 최종전 억쇠 + 어린 억쇠 2마리)</summary>
        readonly List<Boss> _bosses = new List<Boss>();
        float _coinSlowCap = 0.5f;
        bool _finalNext;
        bool _paused;
        bool _leaving;
        float _lowHealthDrum;

        public Phase CurrentPhase => _phase;
        public bool IsPaused => _paused;
        public int WaveNumber => _waveIndex + 1;
        public int WaveCount => waveConfig.waves.Length;
        public float PhaseTimeLeft => _phaseTimer;
        public int Level { get; private set; }
        public int Exp { get; private set; }
        public int ExpToNext => ExpRequired(Level);
        public int Grudge { get; private set; }
        public int Kills { get; private set; }
        /// <summary>원귀를 처치했을 때 (고유 패시브가 씀)</summary>
        public event System.Action<Enemy> EnemyKilled;
        /// <summary>영혼을 주웠을 때 (고유 패시브가 씀)</summary>
        public event System.Action SoulCollected;
        /// <summary>이번 판에 주운 엽전</summary>
        public int RunCoins { get; private set; }
        /// <summary>HUD 보스 바에 보일 보스: 억쇠 먼저, 없으면 남은 어린 억쇠</summary>
        public Boss CurrentBoss
        {
            get
            {
                Boss kid = null;
                foreach (var b in _bosses)
                {
                    if (b == null || b.IsDefeated) continue;
                    if (b is EoksoeBoss) return b;
                    if (kid == null) kid = b;
                }
                return kid;
            }
        }

        /// <summary>이번 판 난이도가 하드인지</summary>
        public bool HardMode { get; private set; }

        bool AllBossesDown()
        {
            foreach (var b in _bosses)
                if (b != null && !b.IsDefeated) return false;
            return true;
        }

        void VanishBosses()
        {
            foreach (var b in _bosses)
                if (b != null && !b.IsDefeated) b.Vanish();
            _bosses.Clear();
        }

        /// <summary>보스 자리 둘레로 n마리를 벌려 놓는다 (1마리면 가운데)</summary>
        Vector2 BossSpot(int i, int n)
        {
            Vector2 c = BossSpawnPosition();
            if (n <= 1) return c;
            float ang = Mathf.PI * 2f * i / n;
            Vector2 p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 2.5f;
            return IsBlocked(p) ? c : p;
        }
        public bool IsFinalBattle => _phase == Phase.FinalBattle || (_phase == Phase.LevelUp && _phaseBeforeLevelUp == Phase.FinalBattle);

        /// <summary>원한 단계 0 맑음 · 1 짙음 · 2 한 · 3 폭주</summary>
        public int GrudgeStage
        {
            get
            {
                int s = 0;
                var t = waveConfig.grudgeStageThresholds;
                for (int i = 0; t != null && i < t.Length; i++)
                    if (Grudge >= t[i]) s = i + 1;
                return Mathf.Clamp(s, 0, 3);
            }
        }

        /// <summary>원한 단계가 바뀌는 값 (짙음·한·폭주 시작)</summary>
        public int[] GrudgeThresholds => waveConfig.grudgeStageThresholds;

        public string GrudgeStageName
        {
            get
            {
                var n = waveConfig.grudgeStageNames;
                int s = GrudgeStage;
                return n != null && s < n.Length ? n[s] : s.ToString();
            }
        }

        void Awake()
        {
            Instance = this;
            // 난이도: 하드면 하드 웨이브 표를 쓴다 (원귀 수 · 배수 · 보스 수가 모두 그 표에)
            HardMode = SceneFlow.HardMode && hardWaveConfig != null;
            if (HardMode) waveConfig = hardWaveConfig;
            Player.IncomingDamageScale = waveConfig != null ? waveConfig.damageMultiplier : 1f;
        }

        /// <summary>로딩 화면이 덮고 있는 동안 (게임 멈춤, 준비만)</summary>
        bool _held;
        int _startFrame = int.MaxValue;

        /// <summary>Start가 끝나고 한 프레임이 지났다 (모든 오브젝트의 Start = 맵·길찾기 준비 끝)</summary>
        public bool ReadyToBegin => Time.frameCount > _startFrame;

        /// <summary>로딩 화면이 사라질 때 부른다: 게임 시작</summary>
        public void BeginRun()
        {
            if (!_held) return;
            _held = false;
            Time.timeScale = 1f;
            OpenGate();
        }

        // ───── 관문 (신내림): 판을 시작할 때 전용 신통력 카드 ─────
        bool _gateChoosing;

        void OpenGate()
        {
            var p = Player.Instance;
            if (p == null || p.Sinnaerim == null || !p.Sinnaerim.GateOpen || p.Sintong == null || levelUpPanel == null) return;
            int n = p.Sinnaerim.Config != null ? p.Sinnaerim.Config.gateCardCount : 2;
            p.Sintong.BuildGateChoices(n, _choiceBuffer);
            if (_choiceBuffer.Count == 0) return;
            _gateChoosing = true;
            _phaseBeforeLevelUp = _phase;
            _phase = Phase.LevelUp;
            Time.timeScale = 0f;
            levelUpPanel.Show(Level, _choiceBuffer, "고른 신통력을 1단계로 들고 시작합니다", "관문 · 신통력을 고르세요");
            levelUpPanel.SetOwned(p.Sintong.Picked, p.Sintong.TotalSlots);
            levelUpPanel.StartTimer(p.Sintong.Catalog != null ? p.Sintong.Catalog.choiceSeconds : 0f);
            SoundManager.SetMuffled("levelup", true);
            Sound.Play(Sfx.BellRise);
            Sound.Repeat(Sfx.PaperFlip, _choiceBuffer.Count, 0.12f);
        }

        void Start()
        {
            Time.timeScale = 1f;
            Hittable.RealmActive = false;
            if (Player.Instance != null)
                Player.Instance.Died += OnPlayerDied;
            if (levelUpPanel != null)
                levelUpPanel.Chosen += OnLevelUpChosen;
            if (resultPanel != null)
            {
                resultPanel.RetryClicked += Retry;
                resultPanel.LobbyClicked += GoLobby;
            }
            if (pausePanel != null)
            {
                pausePanel.ResumeClicked += Resume;
                pausePanel.RetryClicked += () => QuitRun(true);
                pausePanel.LobbyClicked += GiveUp;
            }
            if (pauseButton != null)
                pauseButton.onClick.AddListener(Pause);
            SetPhase(Phase.Preparation, waveConfig.preparationSeconds);
            _startFrame = Time.frameCount;
            if (SceneFlow.HoldGameStart)
            {
                // 로딩 화면이 사라질 때까지 멈춰 둔다 (BeginRun)
                _held = true;
                Time.timeScale = 0f;
            }
            else
                OpenGate();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Hittable.RealmActive = false;
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            // 안드로이드 뒤로 가기 = Escape 키: 일시정지 창을 열고 닫는다
            if (_held)
                return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_paused) Resume();
                else Pause();
            }
            if (_paused)
                return;
            switch (_phase)
            {
                case Phase.Preparation:
                    _phaseTimer -= PhaseDelta;
                    if (_phaseTimer <= 0f)
                        StartWave(0);
                    break;
                case Phase.Wave:
                    _phaseTimer -= PhaseDelta;
                    UpdateSpawning(waveConfig.waves[_waveIndex].enemyCount, waveConfig.waves[_waveIndex].spawns, waveConfig.waveDurationSeconds);
                    if (_phaseTimer <= 0f)
                        EndWave();
                    break;
                case Phase.Intermission:
                    _phaseTimer -= PhaseDelta;
                    if (_phaseTimer <= 0f)
                        StartWave(_waveIndex + 1);
                    break;
                case Phase.BossIntro:
                    _phaseTimer -= PhaseDelta;
                    if (_phaseTimer <= 0f)
                    {
                        if (_finalNext) StartFinalBattle();
                        else StartMidBoss();
                    }
                    break;
                case Phase.MidBoss:
                    _phaseTimer -= PhaseDelta;
                    UpdateSpawning(waveConfig.waves[_waveIndex].enemyCount, waveConfig.waves[_waveIndex].spawns, waveConfig.MidBossSeconds);
                    if (_bosses.Count > 0 && AllBossesDown())
                        EndMidBoss(true); // 레벨업 창 중에 쓰러진 경우
                    else if (_phaseTimer <= 0f)
                        EndMidBoss(false);
                    break;
                case Phase.FinalBattle:
                    _phaseTimer -= PhaseDelta;
                    UpdateSpawning(waveConfig.finalBattleEnemyCount, waveConfig.finalBattleSpawns, waveConfig.finalBattleSeconds);
                    if (_phaseTimer <= 0f)
                    {
                        VanishBosses();
                        ShowResult(false);
                    }
                    break;
            }
            UpdateLowHealthDrum();
            if (hud != null)
                hud.Refresh(this);
        }

        void UpdateLowHealthDrum()
        {
            Player p = Player.Instance;
            bool fighting = _phase == Phase.Wave || _phase == Phase.MidBoss || _phase == Phase.FinalBattle;
            if (!fighting || p == null || p.IsDead || p.MaxHealth <= 0f || p.Health / p.MaxHealth > lowHealthRatio)
            {
                _lowHealthDrum = 0f;
                return;
            }
            _lowHealthDrum -= Time.deltaTime;
            if (_lowHealthDrum <= 0f)
            {
                _lowHealthDrum = lowHealthDrumSeconds;
                Sound.Play(Sfx.Drum, 0.85f, 0.5f);
            }
        }

        /// <summary>원한 단계가 올랐으면 소리 (단계가 높을수록 낮게)</summary>
        void GrudgeSound(int stageBefore)
        {
            int now = GrudgeStage;
            if (now > stageBefore)
                Sound.Play(Sfx.Grudge, 1f - 0.08f * now);
        }

        /// <summary>단계 시간이 흐르는 양 (개발자 키 F1 배속 포함)</summary>
        static float PhaseDelta => Time.deltaTime * DevCheats.TimerScale;

        void SetPhase(Phase phase, float seconds)
        {
            _phase = phase;
            _phaseTimer = seconds;
        }

        // ───── 웨이브 ─────

        void StartWave(int index)
        {
            _waveIndex = index;
            _spawnedThisWave = 0;
            _spawnClock = 0f;
            if (waveConfig.waves[index].midBoss)
            {
                _finalNext = false;
                SetPhase(Phase.BossIntro, waveConfig.bossIntroSeconds);
                Sound.Repeat(Sfx.Drum, 6, 0.13f); // 보스 등장 연타
                return;
            }
            SetPhase(Phase.Wave, waveConfig.waveDurationSeconds);
            Sound.Repeat(Sfx.Drum, 3, 0.25f); // 웨이브 시작 3타
        }

        /// <summary>count마리를 (duration - 소환 멈춤 시간) 동안 고르게 나눠 소환. 웨이브 · 중간 보스 · 최종전 공통</summary>
        void UpdateSpawning(int count, WaveConfig.SpawnEntry[] spawns, float duration)
        {
            if (_spawnedThisWave >= count)
                return;

            float spawnWindow = Mathf.Max(1f, duration - waveConfig.spawnEndsBeforeWaveEnd);
            _spawnClock += PhaseDelta;
            int shouldHave = Mathf.Min(count, Mathf.CeilToInt(count * Mathf.Clamp01(_spawnClock / spawnWindow)));
            while (_spawnedThisWave < shouldHave && Enemy.Active.Count < waveConfig.maxAliveEnemies)
            {
                Enemy prefab = PickEnemy(spawns);
                if (prefab == null)
                    break;
                SpawnEnemy(prefab, SpawnPosition());
                _spawnedThisWave++;
            }
        }

        Enemy PickEnemy(WaveConfig.SpawnEntry[] spawns)
        {
            if (spawns == null || spawns.Length == 0)
                return null;
            float total = 0f;
            foreach (var s in spawns)
                if (s.prefab != null && !AtMaxAlive(s.prefab)) total += s.weight;
            if (total <= 0f)
                return null;
            float r = Random.value * total;
            foreach (var s in spawns)
            {
                if (s.prefab == null || AtMaxAlive(s.prefab)) continue;
                r -= s.weight;
                if (r <= 0f) return s.prefab;
            }
            return null;
        }

        /// <summary>물귀신처럼 동시 최대 수가 정해진 종류가 이미 꽉 찼는지</summary>
        bool AtMaxAlive(Enemy prefab)
        {
            int max = prefab.Stats != null ? prefab.Stats.maxAlive : 0;
            if (max <= 0) return false;
            int n = 0;
            foreach (var e in Enemy.Active)
                if (e.SourcePrefab == prefab && !e.IsDying) n++;
            return n >= max;
        }

        Enemy SpawnEnemy(Enemy prefab, Vector2 position)
        {
            if (!_enemyPools.TryGetValue(prefab, out var pool))
                _enemyPools[prefab] = pool = new Stack<Enemy>();

            Enemy e = null;
            while (pool.Count > 0 && e == null)
                e = pool.Pop();
            if (e == null)
            {
                e = Instantiate(prefab, spawnRoot);
                e.SourcePrefab = prefab;
                e.Died += OnEnemyDied;
            }

            float growth = Mathf.Max(0, _waveIndex);
            e.Spawn(position,
                (1f + waveConfig.healthGrowthPerWave * growth) * waveConfig.healthMultiplier,
                1f + waveConfig.damageGrowthPerWave * growth);
            return e;
        }

        Vector2 SpawnPosition()
        {
            Vector2 center = Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;
            float halfH = gameCamera != null ? gameCamera.orthographicSize : 5f;
            float halfW = gameCamera != null ? halfH * gameCamera.aspect : 2.8f;
            float radius = Mathf.Sqrt(halfW * halfW + halfH * halfH) + waveConfig.spawnScreenMargin;
            return FreeSpotOnRing(center, radius);
        }

        /// <summary>center 둘레 radius 원 위에서 맵 안 + 건물·나무와 겹치지 않는 곳</summary>
        Vector2 FreeSpotOnRing(Vector2 center, float radius)
        {
            MapArea map = MapArea.Instance;
            Vector2 fallback = center;
            for (int i = 0; i < 8; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                Vector2 p = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (map != null)
                    p = map.ClampInside(p);
                if (i == 0)
                    fallback = p;
                if (!IsBlocked(p))
                    return p;
            }
            return fallback;
        }

        bool IsBlocked(Vector2 p)
        {
            int n = Physics2D.OverlapCircle(p, spawnClearRadius, ContactFilter2D.noFilter, _overlap);
            for (int i = 0; i < n; i++)
            {
                Collider2D c = _overlap[i];
                if (c.isTrigger || c.attachedRigidbody != null && c.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
                    continue; // 원귀·플레이어는 막힌 곳이 아님
                return true;
            }
            return false;
        }

        void OnEnemyDied(Enemy e)
        {
            Kills++;
            EnemyKilled?.Invoke(e);
            if (enemyDeathSound) Sound.Play(Sfx.Exorcise, e.TargetPriority > 0 ? 0.85f : 1f);
            if (e.Stats.expReward > 0)
                SpawnSoul(e.transform.position, e.Stats.expReward, e.TargetPriority > 0); // 중형 = 빨간 영혼
            if (e.Stats.goldReward > 0 && Random.value < e.Stats.goldDropChance)
                for (int i = 0; i < e.Stats.goldReward; i++)
                    SpawnCoin(e.transform.position, (Vector2)e.transform.position + Random.insideUnitCircle * 0.3f, 0f, 1,
                              dropCoinSprite, 0f, 0f);
            TryDropEquipment(e.transform.position);
            ReturnEnemy(e);
        }

        // ───── 장비 드랍 ─────

        EquipmentConfig EquipCfg => Player.Instance != null && Player.Instance.Catalog != null ? Player.Instance.Catalog.equipment : null;

        /// <summary>원귀 처치 때 확률로 장비를 떨어뜨린다 (한 판 최대 수, 가방이 차면 안 떨어짐)</summary>
        void TryDropEquipment(Vector2 at)
        {
            var cfg = EquipCfg;
            if (cfg == null || equipDropPrefab == null || _equipDropped >= cfg.dropMaxPerRun || Random.value >= cfg.dropChance)
                return;
            if (EquipmentRules.BagFull(cfg, _equipDropped))
            {
                _bagFullMissed = true;
                return;
            }
            _equipDropped++;
            int grade = EquipmentConfig.RollWeighted(cfg.dropGradeWeights);
            int slot = Random.Range(0, Mathf.Max(1, cfg.slots.Length));
            var d = Instantiate(equipDropPrefab, spawnRoot);
            d.Collected += OnEquipCollected;
            var sd = cfg.SlotOf(slot);
            d.Spawn(at, slot, grade, sd != null ? sd.icon : null, cfg.GradeColor(grade));
        }

        void OnEquipCollected(EquipDrop d)
        {
            _runEquip.Add(new Vector2Int(d.Slot, d.Grade));
            Sound.Play(Sfx.BellRise);
            var cfg = EquipCfg;
            if (cfg != null)
                HitFeedback.ShowText(d.transform.position, cfg.ItemName(new EquipItem { slot = d.Slot, grade = d.Grade }) + "!", cfg.GradeColor(d.Grade));
            Destroy(d.gameObject);
        }

        /// <summary>주운 장비를 가방에 넣는다 (판이 끝날 때 한 번). 결과 창에 보일 안내 글(가방 가득 참)을 돌려준다.</summary>
        string CommitEquipment(List<EquipItem> got = null)
        {
            if (_equipCommitted) return null;
            _equipCommitted = true;
            var cfg = EquipCfg;
            if (cfg == null) return null;
            var names = new List<string>();
            bool full = _bagFullMissed;
            foreach (var e in _runEquip)
            {
                var item = EquipmentRules.Create(cfg, e.x, e.y);
                if (EquipmentRules.Add(cfg, item, false)) { names.Add(cfg.ItemName(item)); got?.Add(item); }
                else full = true;
            }
            if (_runEquip.Count > 0) SaveData.Current.Save();
            return full ? "장비 가방이 가득 찼습니다. 분해하세요." : "";
        }

        void ReturnEnemy(Enemy e)
        {
            e.gameObject.SetActive(false);
            if (e.SourcePrefab != null && _enemyPools.TryGetValue(e.SourcePrefab, out var pool) && !pool.Contains(e))
                pool.Push(e);
        }

        /// <summary>살아 있는 원귀를 모두 거둔다. grudge면 원한으로 쌓는다.</summary>
        void AbsorbAllEnemies(bool grudge)
        {
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue;
                Enemy e = Enemy.Active[i];
                if (grudge && !e.IsDying)
                    Grudge += e.Stats.grudgeWeight;
                e.Absorb();
                ReturnEnemy(e);
            }
        }

        /// <summary>징: 남은 원귀는 원한으로, 바닥 영혼은 자동 흡수, 체력 회복, 정비.</summary>
        void EndWave()
        {
            int stage = GrudgeStage, grudge = Grudge;
            AbsorbAllEnemies(true);
            Sound.Play(Sfx.Gong);
            if (Grudge > grudge) Sound.Play(Sfx.Absorb);
            GrudgeSound(stage);
            foreach (var s in _activeSouls)
                s.ForcePull();
            HealEndOfWave();
            NextAfter();
        }

        void HealEndOfWave()
        {
            if (Player.Instance != null)
                Player.Instance.Heal(Player.Instance.MaxHealth * waveConfig.endOfWaveHealRatio);
        }

        void NextAfter()
        {
            if (_waveIndex + 1 >= waveConfig.waves.Length)
            {
                _finalNext = true;
                SetPhase(Phase.BossIntro, waveConfig.bossIntroSeconds);
                Sound.Repeat(Sfx.Drum, 6, 0.13f);
            }
            else
            {
                SetPhase(Phase.Intermission, waveConfig.intermissionSeconds);
            }
        }

        // ───── 보스 ─────

        Vector2 BossSpawnPosition()
        {
            // 맵에 정한 보스 자리 (달밤: 당산나무 아래 멍석). 막혀 있으면 둘레의 빈 곳
            MapArea map = MapArea.Instance;
            if (map != null)
            {
                Vector2 spot = map.BossSpawnPoint;
                if (!IsBlocked(spot)) return spot;
                for (float r = 0.75f; r <= 3f; r += 0.75f)
                {
                    Vector2 p = FreeSpotOnRing(spot, r);
                    if (!IsBlocked(p)) return p;
                }
                return spot;
            }
            Vector2 center = Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;
            return FreeSpotOnRing(center, bossSpawnDistance);
        }

        void StartMidBoss()
        {
            SetPhase(Phase.MidBoss, waveConfig.MidBossSeconds);
            _spawnedThisWave = 0;
            _spawnClock = 0f;
            SoundManager.PlayBossMusic();
            if (midBossPrefab == null) return;
            _bosses.Clear();
            int n = Mathf.Max(1, waveConfig.midBossCount);
            for (int i = 0; i < n; i++)
            {
                var boss = Instantiate(midBossPrefab, BossSpot(i, n), Quaternion.identity);
                boss.ScaleHealth(waveConfig.healthMultiplier);
                boss.Defeated += OnKidDefeated;
                _bosses.Add(boss);
            }
        }

        /// <summary>어린 억쇠 하나를 쫓아냄: 영혼 · 엽전. 모두 쓰러지면 중간 보스 끝 / 최종전 클리어</summary>
        void OnKidDefeated(Boss b)
        {
            if (_phase == Phase.Result) return;
            if (b is EorinEoksoeBoss kid)
            {
                RunCoins += kid.Stats.defeatGold;
                SpawnSoul(kid.transform.position, kid.Stats.defeatSoul);
            }
            if (!AllBossesDown()) return;
            if (_phase == Phase.MidBoss) EndMidBoss(true);
            else if (IsFinalBattle) StartCoroutine(ClearAfterSeal());
        }

        void EndMidBoss(bool defeated)
        {
            if (_phase != Phase.MidBoss)
                return;
            if (!defeated)
            {
                // 못 쫓아낸 어린 억쇠마다 원한 벌칙
                int stage = GrudgeStage;
                foreach (var b in _bosses)
                    if (b is EorinEoksoeBoss kid && !kid.IsDefeated)
                        Grudge += kid.Stats.failGrudge;
                GrudgeSound(stage);
            }
            VanishBosses();
            AbsorbAllEnemies(false); // 함께 나온 원귀는 원한 없이 사라짐
            Sound.Play(Sfx.Gong);
            SoundManager.PlaySceneMusic();
            foreach (var s in _activeSouls)
                s.ForcePull();
            HealEndOfWave();
            NextAfter();
        }

        void StartFinalBattle()
        {
            AbsorbAllEnemies(false);
            SetPhase(Phase.FinalBattle, waveConfig.finalBattleSeconds);
            _spawnedThisWave = 0;
            _spawnClock = 0f;
            SoundManager.PlayBossMusic();
            Sound.Repeat(Sfx.Gong, 3, 0.9f); // 최종전 시작 징 3번
            _bosses.Clear();
            if (finalBossPrefab != null)
            {
                var boss = Instantiate(finalBossPrefab, BossSpawnPosition(), Quaternion.identity);
                boss.Init(GrudgeStage);
                boss.ScaleHealth(waveConfig.healthMultiplier);
                boss.Defeated += _ => { if (_phase != Phase.Result && AllBossesDown()) StartCoroutine(ClearAfterSeal()); };
                _bosses.Add(boss);
            }
            int kids = midBossPrefab != null ? waveConfig.finalKidCount : 0;
            for (int i = 0; i < kids; i++)
            {
                // 어린 억쇠는 억쇠 둘레에 벌려 놓음
                var kid = Instantiate(midBossPrefab, BossSpot(i, Mathf.Max(2, kids)), Quaternion.identity);
                kid.ScaleHealth(waveConfig.healthMultiplier);
                kid.Defeated += OnKidDefeated;
                _bosses.Add(kid);
            }
        }

        System.Collections.IEnumerator ClearAfterSeal()
        {
            // 봉인 연출(DIE)을 잠깐 보여 주고 결과 창
            float wait = 1.5f;
            while (wait > 0f && _phase != Phase.Result)
            {
                if (_phase != Phase.LevelUp) wait -= Time.deltaTime;
                yield return null;
            }
            ShowResult(true);
        }

        /// <summary>억쇠 원귀 부르기: 보스 둘레에 원귀를 불러낸다</summary>
        public void SpawnSummon(int count, float eliteRatio, Vector2 center, float radius)
        {
            var wave = waveConfig.waves[Mathf.Clamp(_waveIndex, 0, waveConfig.waves.Length - 1)];
            for (int i = 0; i < count; i++)
            {
                Enemy prefab = null;
                if (summonElitePrefabs != null && summonElitePrefabs.Length > 0 && Random.value < eliteRatio)
                    prefab = summonElitePrefabs[Random.Range(0, summonElitePrefabs.Length)];
                if (prefab == null)
                    prefab = PickNormal(wave);
                if (prefab == null) continue;
                float a = i / (float)Mathf.Max(1, count) * Mathf.PI * 2f;
                Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                if (MapArea.Instance != null) p = MapArea.Instance.ClampInside(p);
                SpawnEnemy(prefab, p);
            }
        }

        /// <summary>웨이브 목록에서 스킬 없는 일반 원귀만 고른다</summary>
        Enemy PickNormal(WaveConfig.Wave wave)
        {
            float total = 0f;
            foreach (var s in wave.spawns)
                if (s.prefab != null && s.prefab.Stats.skill == EliteSkill.None) total += s.weight;
            float r = Random.value * total;
            foreach (var s in wave.spawns)
            {
                if (s.prefab == null || s.prefab.Stats.skill != EliteSkill.None) continue;
                r -= s.weight;
                if (r <= 0f) return s.prefab;
            }
            return null;
        }

        /// <summary>땅 꺼짐: 구덩이 안의 원귀가 같이 떨어진다</summary>
        public void DropEnemiesInto(Vector2 center, float radius)
        {
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.Active.Count) continue;
                Enemy e = Enemy.Active[i];
                if (((Vector2)e.transform.position - center).sqrMagnitude <= radius * radius)
                {
                    e.Absorb();
                    ReturnEnemy(e);
                }
            }
        }

        /// <summary>금 나와라 뚝딱 엽전</summary>
        public void SpawnBossCoin(Vector2 from, Vector2 to, float flight, int value, Sprite sprite, float damageRatio, float slow, float slowCap)
        {
            _coinSlowCap = slowCap;
            SpawnCoin(from, to, flight, value, sprite, damageRatio, slow, true);
        }

        // ───── 영혼·엽전·레벨 ─────

        void SpawnSoul(Vector2 position, int exp, bool elite = false)
        {
            if (soulPrefab == null)
            {
                AddExp(exp);
                return;
            }
            Soul s = null;
            while (_soulPool.Count > 0 && s == null)
                s = _soulPool.Pop();
            if (s == null)
            {
                s = Instantiate(soulPrefab, spawnRoot);
                s.Collected += OnSoulCollected;
            }
            s.Spawn(position, exp, elite);
            _activeSouls.Add(s);
        }

        void OnSoulCollected(Soul s)
        {
            Sound.Play(Sfx.Soul, PickupPitch());
            AddExp(SoulExp(s.Exp));
            SoulCollected?.Invoke();
            s.gameObject.SetActive(false);
            _activeSouls.Remove(s);
            _soulPool.Push(s);
        }

        void SpawnCoin(Vector2 from, Vector2 to, float flight, int value, Sprite sprite, float damageRatio, float slow, bool boss = false)
        {
            if (coinPrefab == null)
            {
                RunCoins += value;
                return;
            }
            Coin c = null;
            while (_coinPool.Count > 0 && c == null)
                c = _coinPool.Pop();
            if (c == null)
            {
                c = Instantiate(coinPrefab, spawnRoot);
                c.Collected += OnCoinCollected;
            }
            c.Spawn(from, to, flight, value, sprite, damageRatio, slow, boss);
        }

        void OnCoinCollected(Coin c)
        {
            Sound.Play(Sfx.Coin, PickupPitch());
            RunCoins += c.Value;
            Player p = Player.Instance;
            if (p != null && c.DamageRatio > 0f)
                p.TakeDamage(p.Health * c.DamageRatio, false, true); // 지금 체력의 % 피해라 방어력 무시
            if (p != null && c.Slow > 0f)
                p.CoinSlow = Mathf.Min(_coinSlowCap, p.CoinSlow + c.Slow);
            c.gameObject.SetActive(false);
            _coinPool.Push(c);
        }

        /// <summary>줍기 소리 피치 3종</summary>
        static float PickupPitch()
        {
            switch (Random.Range(0, 3))
            {
                case 0: return 1f;
                case 1: return Sfx.Semitones(2f);
                default: return Sfx.Semitones(4f);
            }
        }

        int ExpRequired(int fromLevel)
        {
            float raw = (expBase + expLinear * fromLevel + expQuadratic * fromLevel * fromLevel) * expScale
                        * (waveConfig != null ? waveConfig.expMultiplier : 1f); // 하드 ×2.5
            return Mathf.Max(1, Mathf.RoundToInt(raw));
        }

        /// <summary>영혼 획득량 신통력을 반영한 경험치 (소수는 모아 둠)</summary>
        int SoulExp(int baseExp)
        {
            float mult = Player.Instance != null ? Player.Instance.SoulGainMultiplier : 1f;
            float g = baseExp * mult + _expCarry;
            int n = Mathf.FloorToInt(g);
            _expCarry = g - n;
            return n;
        }

        void AddExp(int amount)
        {
            if (_phase == Phase.Result)
                return;
            Exp += amount;
            while (Exp >= ExpRequired(Level))
            {
                Exp -= ExpRequired(Level);
                Level++;
                _pendingLevelUps++;
            }
            if (_pendingLevelUps > 0 && _phase != Phase.LevelUp)
                OpenLevelUp();
        }

        void OpenLevelUp()
        {
            Player player = Player.Instance;
            PlayerSintong sintong = player != null ? player.Sintong : null;
            if (levelUpPanel == null || sintong == null)
            {
                _pendingLevelUps = 0;
                return;
            }
            // 칸이 다 차고 고를 카드가 없으면 체력을 조금 회복하고 넘어간다
            while (_pendingLevelUps > 0)
            {
                sintong.BuildChoices(optionsPerLevelUp, _choiceBuffer);
                if (_choiceBuffer.Count > 0) break;
                _pendingLevelUps--;
                float heal = player.MaxHealth * (sintong.Catalog != null ? sintong.Catalog.fullHealRatio : 0.1f);
                player.Heal(heal);
                HitFeedback.ShowText(player.transform.position, $"+{Mathf.RoundToInt(heal)}", healTextColor);
                Sound.Play(Sfx.BellRise);
            }
            if (_pendingLevelUps <= 0)
                return;
            _phaseBeforeLevelUp = _phase;
            _phase = Phase.LevelUp;
            Time.timeScale = 0f;
            int count = _choiceBuffer.Count;
            levelUpPanel.Show(Level, _choiceBuffer, sintong.Summary);
            levelUpPanel.SetOwned(sintong.Picked, sintong.TotalSlots);
            levelUpPanel.StartTimer(sintong.Catalog != null ? sintong.Catalog.choiceSeconds : 0f);
            SoundManager.SetMuffled("levelup", true);
            Sound.Play(Sfx.BellRise);
            Sound.Repeat(Sfx.PaperFlip, count, 0.12f);
        }

        void OnLevelUpChosen(SintongChoice choice)
        {
            if (_phase != Phase.LevelUp)
                return;
            if (Player.Instance != null && Player.Instance.Sintong != null)
                Player.Instance.Sintong.Apply(choice);
            Sound.Play(Sfx.PaperFlip);
            Sound.Play(Sfx.PaperBurn, 1f, 0.6f);
            if (_gateChoosing)
            {
                _gateChoosing = false;
                _phase = _phaseBeforeLevelUp;
                if (_pendingLevelUps > 0) { OpenLevelUp(); if (_phase == Phase.LevelUp) return; }
                levelUpPanel.Hide();
                SoundManager.SetMuffled("levelup", false);
                Time.timeScale = 1f;
                return;
            }
            _pendingLevelUps--;
            _phase = _phaseBeforeLevelUp;
            if (_pendingLevelUps > 0)
            {
                OpenLevelUp();
                if (_phase == Phase.LevelUp)
                    return;
            }
            levelUpPanel.Hide();
            SoundManager.SetMuffled("levelup", false);
            _phase = _phaseBeforeLevelUp;
            Time.timeScale = 1f;
        }

        // ───── 일시정지 ─────

        /// <summary>앱이 뒤로 가거나(홈·전화) 화면을 잃으면 자동으로 멈춘다</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) Pause();
        }

        /// <summary>일시정지 창을 연다. 레벨업 고르는 중·결과 창에서는 열지 않는다.</summary>
        public void Pause()
        {
            if (_held || _paused || _leaving || _phase == Phase.LevelUp || _phase == Phase.Result || pausePanel == null)
                return;
            _paused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true; // 효과음은 멈추고, 배경음은 먹먹하게 계속
            SoundManager.SetMuffled("pause", true);
            pausePanel.Show(RunCoins);
        }

        public void Resume()
        {
            if (!_paused || _leaving)
                return;
            _paused = false;
            pausePanel.Hide();
            AudioListener.pause = false;
            SoundManager.SetMuffled("pause", false);
            Time.timeScale = 1f;
        }

        /// <summary>일시정지 → 로비로: 판을 포기하고 결과 창(봉인 포기)을 띄운다. 주운 엽전은 받는다.</summary>
        void GiveUp()
        {
            if (_leaving || _phase == Phase.Result)
                return;
            _paused = false;
            if (pausePanel != null) pausePanel.Hide();
            AudioListener.pause = false;
            SoundManager.SetMuffled("pause", false);
            ShowResult(false, true);
        }

        /// <summary>판을 포기한다 (다시 하기 / 로비로). 쓰러졌을 때처럼 이번 판에 주운 엽전은 받는다.</summary>
        void QuitRun(bool retry)
        {
            if (_leaving || _phase == Phase.Result)
                return;
            _leaving = true;
            CommitEquipment();
            SaveData.Current.AddYeopjeon(RunCoins);
            AudioListener.pause = false;
            if (retry) Retry();
            else GoLobby();
        }

        // ───── 개발자 키 (DevCheats) ─────

        /// <summary>F2: 지금 단계를 바로 끝낸다 (웨이브 → 징, 보스 단계는 시간 끝과 같음)</summary>
        public void DebugEndPhase()
        {
            if (_phase == Phase.LevelUp || _phase == Phase.Result || _paused) return;
            _phaseTimer = 0f;
        }

        /// <summary>F5 / F10: 그 웨이브부터 시작 (남은 원귀·보스는 원한 없이 정리)</summary>
        public void DebugSkipToWave(int waveNumber)
        {
            if (_phase == Phase.LevelUp || _phase == Phase.Result || _paused) return;
            ClearForSkip();
            StartWave(Mathf.Clamp(waveNumber - 1, 0, waveConfig.waves.Length - 1));
        }

        /// <summary>F11: 최종전으로</summary>
        public void DebugSkipToFinal()
        {
            if (_phase == Phase.LevelUp || _phase == Phase.Result || _paused) return;
            ClearForSkip();
            _waveIndex = waveConfig.waves.Length - 1;
            _finalNext = true;
            SetPhase(Phase.BossIntro, 0.1f);
        }

        void ClearForSkip()
        {
            AbsorbAllEnemies(false);
            foreach (var b in _bosses)
                if (b != null) Destroy(b.gameObject);
            _bosses.Clear();
            Hittable.RealmActive = false;
            if (Player.Instance != null) Player.Instance.ClearConfine();
        }

        /// <summary>F6: 즉시 레벨업 n번</summary>
        public void DebugLevelUp(int n)
        {
            if (_phase == Phase.Result || _paused || n <= 0) return;
            Exp = 0;
            Level += n;
            _pendingLevelUps += n;
            if (_phase != Phase.LevelUp)
                OpenLevelUp();
        }

        // ───── 결과 ─────

        void OnPlayerDied()
        {
            ShowResult(false);
        }

        void ShowResult(bool cleared, bool gaveUp = false)
        {
            if (_phase == Phase.Result)
                return;
            if (_phase == Phase.LevelUp && levelUpPanel != null)
                levelUpPanel.Hide();
            bool timeOut = !cleared && !gaveUp && Player.Instance != null && !Player.Instance.IsDead;
            _phase = Phase.Result;
            SoundManager.SetMuffled("levelup", false);
            SoundManager.SetMuffled("result", true);
            SoundManager.SetDimension(false);
            if (cleared) Sound.Play(Sfx.BellRise);
            else if (timeOut) Sound.Play(Sfx.Grudge, 0.8f);
            _pendingLevelUps = 0;
            Hittable.RealmActive = false;
            Time.timeScale = 0f;

            var save = SaveData.Current;
            // 클리어 보상: 최초(맵마다 한 번) / 반복. 엽전은 「획득 엽전」에 합친다.
            ClearReward reward = null;
            bool first = false;
            if (cleared)
            {
                first = !save.firstClearRewards.Contains(ClearKey);
                reward = first ? waveConfig.firstClearReward : waveConfig.repeatClearReward; // 하드 표의 보상은 이지의 2배
                if (first) save.firstClearRewards.Add(ClearKey);
            }
            int runCoins = Mathf.RoundToInt(RunCoins * waveConfig.coinMultiplier);
            int earned = runCoins + (reward != null ? reward.yeopjeon : 0);
            if (cleared) save.MarkMapCleared(ClearKey);
            // 받은 보상 아이콘 (2026-12-05): 엽전 · 오색천 · 영옥 · 장비 하나씩. 글은 안내(가방 가득 참)만.
            var picked = new List<EquipItem>();
            var clearItems = new List<EquipItem>();
            string bagNote = CommitEquipment(picked);
            string clearNote = reward != null ? Rewards.GrantClear(reward, EquipCfg, clearItems) : "";
            save.AddYeopjeon(earned);
            save.Save();
            var icons = new List<ResultPanel.Reward>();
            if (earned > 0) icons.Add(new ResultPanel.Reward { kind = RewardKind.Yeopjeon, amount = earned });
            if (reward != null && reward.ohsaekcheon > 0) icons.Add(new ResultPanel.Reward { kind = RewardKind.Ohsaekcheon, amount = reward.ohsaekcheon });
            if (reward != null && reward.diamond > 0) icons.Add(new ResultPanel.Reward { kind = RewardKind.Diamond, amount = reward.diamond });
            foreach (var it in clearItems) icons.Add(new ResultPanel.Reward { kind = RewardKind.Equipment, amount = 1, item = it });
            foreach (var it in picked) icons.Add(new ResultPanel.Reward { kind = RewardKind.Equipment, amount = 1, item = it });
            string rewardNote = bagNote ?? "";
            if (reward != null && reward.equipCount > clearItems.Count && clearNote.Contains("가득"))
                rewardNote += (rewardNote.Length > 0 ? " · " : "") + $"클리어 보상 장비 {reward.equipCount - clearItems.Count}개를 못 받음 (가방 가득 참)";

            if (resultPanel != null)
            {
                resultPanel.Show(cleared, Mathf.Max(1, WaveNumber), WaveCount, Kills, Time.timeSinceLevelLoad, Grudge, GrudgeStageName, earned, gaveUp);
                resultPanel.SetEquipment(rewardNote);
                resultPanel.SetRewards(icons);
            }
        }

        // 다시 하기·로비로 모두 로딩 화면을 거친다
        void Retry()
        {
            Time.timeScale = 1f;
            SceneFlow.GoVia(SceneManager.GetActiveScene().name);
        }

        void GoLobby()
        {
            Time.timeScale = 1f;
            SceneFlow.GoVia(lobbyScene);
        }
    }
}
