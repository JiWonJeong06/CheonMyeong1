using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CheonMyeong
{
    /// <summary>
    /// 한 판의 흐름: 준비 → 웨이브(75초) → 징 → 정비 → ... → 결과.
    /// 원귀 소환, 영혼·경험치·레벨업, 원한 집계를 맡는다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum Phase { Preparation, Wave, Intermission, LevelUp, Result }

        [Header("데이터")]
        [SerializeField] WaveConfig waveConfig;
        [SerializeField] Soul soulPrefab;
        [Tooltip("레벨업 때 보여 줄 선택지 (임시)")]
        [SerializeField] LevelUpOption[] levelUpOptions;
        [Tooltip("한 번에 보여 줄 선택지 수")]
        [SerializeField, Min(1)] int optionsPerLevelUp = 3;

        [Header("필요 영혼 = (기본 + 1차 × 레벨 + 2차 × 레벨²) × 배율  (기획서 10장)")]
        [SerializeField] float expBase = 20f;
        [SerializeField] float expLinear = 11f;
        [SerializeField] float expQuadratic = 0.04f;
        [SerializeField] float expScale = 5f / 12f;

        [Header("연결")]
        [SerializeField] Camera gameCamera;
        [SerializeField] GameHud hud;
        [SerializeField] LevelUpPanel levelUpPanel;
        [SerializeField] ResultPanel resultPanel;
        [Tooltip("원귀·영혼을 모아 둘 부모 (Hierarchy 정리용)")]
        [SerializeField] Transform spawnRoot;
        [Tooltip("원귀가 나타날 자리가 건물·나무와 겹치는지 볼 반지름 (유닛)")]
        [SerializeField, Min(0.05f)] float spawnClearRadius = 0.4f;

        readonly Dictionary<Enemy, Stack<Enemy>> _enemyPools = new Dictionary<Enemy, Stack<Enemy>>();
        readonly Stack<Soul> _soulPool = new Stack<Soul>();
        readonly List<Soul> _activeSouls = new List<Soul>();
        readonly List<LevelUpOption> _choiceBuffer = new List<LevelUpOption>();

        Phase _phase;
        Phase _phaseBeforeLevelUp;
        float _phaseTimer;
        int _waveIndex = -1;
        int _spawnedThisWave;
        float _spawnClock;
        int _pendingLevelUps;

        public Phase CurrentPhase => _phase;
        public int WaveNumber => _waveIndex + 1;
        public int WaveCount => waveConfig.waves.Length;
        public float PhaseTimeLeft => _phaseTimer;
        public int Level { get; private set; }
        public int Exp { get; private set; }
        public int ExpToNext => ExpRequired(Level);
        public int Grudge { get; private set; }
        public int Kills { get; private set; }

        void Start()
        {
            Time.timeScale = 1f;
            if (Player.Instance != null)
                Player.Instance.Died += OnPlayerDied;
            if (levelUpPanel != null)
                levelUpPanel.Chosen += OnLevelUpChosen;
            if (resultPanel != null)
                resultPanel.RetryClicked += Retry;
            SetPhase(Phase.Preparation, waveConfig.preparationSeconds);
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        void Update()
        {
            switch (_phase)
            {
                case Phase.Preparation:
                    _phaseTimer -= Time.deltaTime;
                    if (_phaseTimer <= 0f)
                        StartWave(0);
                    break;
                case Phase.Wave:
                    _phaseTimer -= Time.deltaTime;
                    UpdateSpawning();
                    if (_phaseTimer <= 0f)
                        EndWave();
                    break;
                case Phase.Intermission:
                    _phaseTimer -= Time.deltaTime;
                    if (_phaseTimer <= 0f)
                        StartWave(_waveIndex + 1);
                    break;
            }
            if (hud != null)
                hud.Refresh(this);
        }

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
            SetPhase(Phase.Wave, waveConfig.waveDurationSeconds);
        }

        void UpdateSpawning()
        {
            var wave = waveConfig.waves[_waveIndex];
            if (_spawnedThisWave >= wave.enemyCount)
                return;

            float spawnWindow = Mathf.Max(1f, waveConfig.waveDurationSeconds - waveConfig.spawnEndsBeforeWaveEnd);
            _spawnClock += Time.deltaTime;
            int shouldHave = Mathf.Min(wave.enemyCount, Mathf.CeilToInt(wave.enemyCount * Mathf.Clamp01(_spawnClock / spawnWindow)));
            while (_spawnedThisWave < shouldHave && Enemy.Active.Count < waveConfig.maxAliveEnemies)
            {
                Enemy prefab = PickEnemy(wave);
                if (prefab == null)
                    break;
                SpawnEnemy(prefab);
                _spawnedThisWave++;
            }
        }

        Enemy PickEnemy(WaveConfig.Wave wave)
        {
            if (wave.spawns == null || wave.spawns.Length == 0)
                return null;
            float total = 0f;
            foreach (var s in wave.spawns)
                if (s.prefab != null) total += s.weight;
            float r = Random.value * total;
            foreach (var s in wave.spawns)
            {
                if (s.prefab == null) continue;
                r -= s.weight;
                if (r <= 0f) return s.prefab;
            }
            return wave.spawns[wave.spawns.Length - 1].prefab;
        }

        void SpawnEnemy(Enemy prefab)
        {
            if (!_enemyPools.TryGetValue(prefab, out var pool))
                _enemyPools[prefab] = pool = new Stack<Enemy>();

            Enemy e;
            if (pool.Count > 0)
            {
                e = pool.Pop();
            }
            else
            {
                e = Instantiate(prefab, spawnRoot);
                e.SourcePrefab = prefab;
                e.Died += OnEnemyDied;
            }

            float growth = _waveIndex;
            e.Spawn(SpawnPosition(),
                1f + waveConfig.healthGrowthPerWave * growth,
                1f + waveConfig.damageGrowthPerWave * growth);
        }

        Vector2 SpawnPosition()
        {
            Vector2 center = Player.Instance != null ? (Vector2)Player.Instance.transform.position : Vector2.zero;
            float halfH = gameCamera != null ? gameCamera.orthographicSize : 5f;
            float halfW = gameCamera != null ? halfH * gameCamera.aspect : 2.8f;
            float radius = Mathf.Sqrt(halfW * halfW + halfH * halfH) + waveConfig.spawnScreenMargin;
            MapArea map = MapArea.Instance;

            // 화면 밖 + 맵 안 + 건물·나무와 겹치지 않는 곳을 몇 번 찾아본다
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

        readonly Collider2D[] _overlap = new Collider2D[4];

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
            if (e.Stats.expReward > 0)
                SpawnSoul(e.transform.position, e.Stats.expReward);
            ReturnEnemy(e);
        }

        void ReturnEnemy(Enemy e)
        {
            e.gameObject.SetActive(false);
            if (e.SourcePrefab != null && _enemyPools.TryGetValue(e.SourcePrefab, out var pool))
                pool.Push(e);
        }

        /// <summary>징: 남은 원귀는 원한으로, 바닥 영혼은 자동 흡수, 체력 회복, 정비.</summary>
        void EndWave()
        {
            for (int i = Enemy.Active.Count - 1; i >= 0; i--)
            {
                Enemy e = Enemy.Active[i];
                if (!e.IsDying)
                    Grudge += e.Stats.grudgeWeight;
                e.Absorb();
                ReturnEnemy(e);
            }
            foreach (var s in _activeSouls)
                s.ForcePull();

            if (Player.Instance != null)
                Player.Instance.Heal(Player.Instance.MaxHealth * waveConfig.endOfWaveHealRatio);

            if (_waveIndex + 1 >= waveConfig.waves.Length)
                ShowResult(true);
            else
                SetPhase(Phase.Intermission, waveConfig.intermissionSeconds);
        }

        // ───── 영혼·레벨 ─────

        void SpawnSoul(Vector2 position, int exp)
        {
            if (soulPrefab == null)
            {
                AddExp(exp);
                return;
            }
            Soul s;
            if (_soulPool.Count > 0)
            {
                s = _soulPool.Pop();
            }
            else
            {
                s = Instantiate(soulPrefab, spawnRoot);
                s.Collected += OnSoulCollected;
            }
            s.Spawn(position, exp);
            _activeSouls.Add(s);
        }

        void OnSoulCollected(Soul s)
        {
            AddExp(s.Exp);
            s.gameObject.SetActive(false);
            _activeSouls.Remove(s);
            _soulPool.Push(s);
        }

        int ExpRequired(int fromLevel)
        {
            float raw = (expBase + expLinear * fromLevel + expQuadratic * fromLevel * fromLevel) * expScale;
            return Mathf.Max(1, Mathf.RoundToInt(raw));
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
            if (levelUpPanel == null || levelUpOptions == null || levelUpOptions.Length == 0)
            {
                _pendingLevelUps = 0;
                return;
            }
            _phaseBeforeLevelUp = _phase;
            _phase = Phase.LevelUp;
            Time.timeScale = 0f;

            _choiceBuffer.Clear();
            _choiceBuffer.AddRange(levelUpOptions);
            for (int i = 0; i < _choiceBuffer.Count; i++)
            {
                int j = Random.Range(i, _choiceBuffer.Count);
                (_choiceBuffer[i], _choiceBuffer[j]) = (_choiceBuffer[j], _choiceBuffer[i]);
            }
            int count = Mathf.Min(optionsPerLevelUp, _choiceBuffer.Count);
            _choiceBuffer.RemoveRange(count, _choiceBuffer.Count - count);
            levelUpPanel.Show(Level, _choiceBuffer);
        }

        void OnLevelUpChosen(LevelUpOption option)
        {
            if (_phase != Phase.LevelUp)
                return;
            if (Player.Instance != null && option != null)
                Player.Instance.ApplyLevelUp(option);
            _pendingLevelUps--;
            if (_pendingLevelUps > 0)
            {
                _phase = _phaseBeforeLevelUp;
                OpenLevelUp();
                return;
            }
            levelUpPanel.Hide();
            _phase = _phaseBeforeLevelUp;
            Time.timeScale = 1f;
        }

        // ───── 결과 ─────

        void OnPlayerDied()
        {
            ShowResult(false);
        }

        void ShowResult(bool cleared)
        {
            if (_phase == Phase.Result)
                return;
            if (_phase == Phase.LevelUp && levelUpPanel != null)
                levelUpPanel.Hide();
            _phase = Phase.Result;
            _pendingLevelUps = 0;
            Time.timeScale = 0f;
            if (resultPanel != null)
                resultPanel.Show(cleared, Mathf.Max(1, WaveNumber), WaveCount, Level, Kills, Grudge);
        }

        void Retry()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
