using System.Collections.Generic;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 원귀 길찾기 (흐름장 + 공격 자리 + 서로 밀어내기).
    /// - 흐름장: 맵을 칸으로 나눠 플레이어까지의 최단 거리를 한 번만 계산하고, 모든 원귀가 같이 쓴다 (건물을 돌아옴).
    ///   플레이어가 다른 칸으로 옮기면 다시 계산한다 (최소 간격 recomputeInterval).
    /// - 공격 자리: 플레이어 둘레에 여러 줄의 자리를 두고, 원귀마다 비어 있는 가장 가까운 자리로 간다. 자리가 다 차면 바깥 줄에서 기다린다.
    /// - 밀어내기: 가까운 원귀끼리 서로 밀어 겹치거나 한 줄로 늘어서지 않게 한다.
    /// </summary>
    public class EnemyNavigator : MonoBehaviour
    {
        public static EnemyNavigator Instance { get; private set; }

        [Header("흐름장")]
        [Tooltip("칸 크기 (유닛)")]
        [SerializeField, Min(0.1f)] float cellSize = 0.5f;
        [Tooltip("막힌 칸인지 볼 때 칸 크기의 몇 배 상자로 볼지")]
        [SerializeField, Range(0.3f, 1.2f)] float blockProbe = 0.8f;
        [Tooltip("다시 계산하는 최소 간격 (초)")]
        [SerializeField, Min(0.02f)] float recomputeInterval = 0.15f;
        [Tooltip("원귀 몸 반지름 (유닛). 벽까지 이보다 가까운 칸은 좁은 칸으로 보고 피해 간다 (건물 사이 틈에 끼지 않게)")]
        [SerializeField, Min(0f)] float agentRadius = 0.4f;
        [Tooltip("좁은 칸 한 칸을 지나는 비용 (보통 칸 = 1). 클수록 틈을 더 피하고 멀리 돌아온다")]
        [SerializeField, Min(1f)] float tightCost = 25f;

        [Header("공격 자리")]
        [Tooltip("자리 줄 수 (안쪽부터)")]
        [SerializeField, Range(1, 6)] int ringCount = 3;
        [Tooltip("원귀 한 마리가 차지하는 폭 (유닛)")]
        [SerializeField, Min(0.2f)] float slotSpacing = 0.9f;
        [Tooltip("자리 다시 나누는 간격 (초)")]
        [SerializeField, Min(0.05f)] float assignInterval = 0.25f;

        [Header("밀어내기")]
        [Tooltip("이 거리 안의 원귀끼리 밀어낸다 (반지름 합에 더하는 여유, 유닛)")]
        [SerializeField, Min(0f)] float separationPadding = 0.1f;
        [SerializeField, Min(0f)] float separationWeight = 1.5f;
        [Tooltip("자리에 이만큼 가까우면 멈춘다 (유닛)")]
        [SerializeField, Min(0.01f)] float arriveDistance = 0.12f;

        // 격자
        Rect _area;
        int _w, _h;
        bool[] _blocked;
        bool[] _tight;   // 벽에 너무 가까워 원귀 몸이 다 안 들어가는 칸
        float[] _dist;   // 좁은 칸 비용을 더한 거리 (길 고르기용)
        float[] _len;    // 그 길의 실제 길이 (칸)
        readonly Queue<int> _queue = new Queue<int>();
        int[] _clear;
        int _playerCell = -1;
        float _nextCompute;
        bool _rebuildBlocked;
        readonly MinHeap _heap = new MinHeap();
        readonly Collider2D[] _probe = new Collider2D[8];

        // 공격 자리
        readonly List<Vector2> _slotOffsets = new List<Vector2>();
        readonly List<int> _slotRing = new List<int>();
        bool[] _slotTaken;
        float _nextAssign;
        readonly Dictionary<Enemy, int> _assigned = new Dictionary<Enemy, int>();
        readonly List<Enemy> _sorted = new List<Enemy>();

        // 밀어내기용 공간 칸
        readonly Dictionary<long, List<Enemy>> _buckets = new Dictionary<long, List<Enemy>>();
        readonly Stack<List<Enemy>> _bucketPool = new Stack<List<Enemy>>();
        int _bucketFrame = -1;

        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };
        const float Diag = 1.41421356f;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            BuildGrid();
            BuildSlots();
        }

        /// <summary>구덩이가 생기거나 사라졌을 때: 다음 프레임에 막힌 칸을 다시 본다</summary>
        public void RequestRebuild() { _rebuildBlocked = true; }

        void BuildGrid()
        {
            _area = MapArea.Instance != null ? MapArea.Instance.PlayableArea : new Rect(-40f, -40f, 80f, 80f);
            _w = Mathf.CeilToInt(_area.width / cellSize);
            _h = Mathf.CeilToInt(_area.height / cellSize);
            _blocked = new bool[_w * _h];
            _tight = new bool[_w * _h];
            _clear = new int[_w * _h];
            _dist = new float[_w * _h];
            _len = new float[_w * _h];
            ScanBlocked();
        }

        void ScanBlocked()
        {
            Vector2 box = Vector2.one * (cellSize * blockProbe);
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    Vector2 c = CellCenter(x, y);
                    int n = Physics2D.OverlapBox(c, box, 0f, ContactFilter2D.noFilter, _probe);
                    bool b = false;
                    for (int i = 0; i < n && !b; i++)
                    {
                        Collider2D col = _probe[i];
                        if (col.isTrigger) continue;
                        if (GhostPassable.Contains(col)) continue; // 물 위는 원귀가 지나감
                        Rigidbody2D rb = col.attachedRigidbody;
                        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic) continue; // 원귀·플레이어·보스
                        b = true;
                    }
                    _blocked[y * _w + x] = b;
                }
            ScanTight();
            _playerCell = -1;
        }

        /// <summary>막힌 칸에서 몇 칸 떨어졌는지 (8방향) 세고, 원귀 몸이 다 안 들어가는 칸을 좁은 칸으로 표시</summary>
        void ScanTight()
        {
            _queue.Clear();
            for (int i = 0; i < _clear.Length; i++)
            {
                _clear[i] = _blocked[i] ? 0 : int.MaxValue;
                if (_blocked[i]) _queue.Enqueue(i);
            }
            while (_queue.Count > 0)
            {
                int c = _queue.Dequeue();
                int cx = c % _w, cy = c / _w;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], ny = cy + DY[k];
                    if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                    int n = ny * _w + nx;
                    if (_clear[n] > _clear[c] + 1)
                    {
                        _clear[n] = _clear[c] + 1;
                        _queue.Enqueue(n);
                    }
                }
            }
            // 칸 가운데에서 막힌 칸 가장자리까지 ≈ (칸 수 - 0.5) × 칸 크기
            for (int i = 0; i < _tight.Length; i++)
                _tight[i] = !_blocked[i] && (_clear[i] - 0.5f) * cellSize < agentRadius;
        }

        void BuildSlots()
        {
            _slotOffsets.Clear();
            _slotRing.Clear();
            float pr = Player.Instance != null ? Player.Instance.Radius : 0.4f;
            float r = pr + slotSpacing * 0.5f - 0.05f; // 첫 줄은 몸이 닿는 거리 (접촉 피해가 나게)
            for (int ring = 0; ring < ringCount; ring++)
            {
                int count = Mathf.Max(4, Mathf.FloorToInt(2f * Mathf.PI * r / slotSpacing));
                float offset = ring % 2 == 0 ? 0f : Mathf.PI / count;
                for (int i = 0; i < count; i++)
                {
                    float a = offset + i * Mathf.PI * 2f / count;
                    _slotOffsets.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                    _slotRing.Add(ring);
                }
                r += slotSpacing;
            }
            _slotTaken = new bool[_slotOffsets.Count];
        }

        /// <summary>바깥 줄 반지름 (자리를 못 받은 원귀가 기다리는 거리)</summary>
        public float WaitRadius => _slotOffsets.Count > 0 ? _slotOffsets[_slotOffsets.Count - 1].magnitude + slotSpacing : 3f;

        void Update()
        {
            if (_rebuildBlocked)
            {
                _rebuildBlocked = false;
                ScanBlocked();
            }
            Player p = Player.Instance;
            if (p == null) return;
            int cell = CellOf(p.transform.position);
            if (cell != _playerCell && Time.time >= _nextCompute)
            {
                _playerCell = cell;
                _nextCompute = Time.time + recomputeInterval;
                ComputeField(cell);
            }
            if (Time.time >= _nextAssign)
            {
                _nextAssign = Time.time + assignInterval;
                AssignSlots(p.transform.position);
            }
        }

        // ───── 흐름장 ─────

        Vector2 CellCenter(int x, int y) => new Vector2(_area.xMin + (x + 0.5f) * cellSize, _area.yMin + (y + 0.5f) * cellSize);

        int CellOf(Vector2 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x - _area.xMin) / cellSize), 0, _w - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((p.y - _area.yMin) / cellSize), 0, _h - 1);
            return y * _w + x;
        }

        void ComputeField(int target)
        {
            for (int i = 0; i < _dist.Length; i++) _dist[i] = float.MaxValue;
            _heap.Clear();
            _dist[target] = 0f;
            _len[target] = 0f;
            _heap.Push(target, 0f);
            while (_heap.Count > 0)
            {
                _heap.Pop(out int c, out float d);
                if (d > _dist[c]) continue;
                int cx = c % _w, cy = c / _w;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], ny = cy + DY[k];
                    if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                    int n = ny * _w + nx;
                    if (_blocked[n]) continue;
                    if (k >= 4 && (_blocked[cy * _w + nx] || _blocked[ny * _w + cx])) continue; // 모서리 끼어 지나가기 금지
                    float step = k >= 4 ? Diag : 1f;
                    // 좁은 칸(건물 사이 틈·벽에 붙은 칸)은 비싸게: 넓은 길로 돌아오게 한다.
                    // 막지는 않아서 이미 틈에 들어간 원귀도 빠져나올 길이 있다.
                    float nd = d + step * (_tight[n] ? tightCost : 1f);
                    if (nd < _dist[n])
                    {
                        _dist[n] = nd;
                        _len[n] = _len[c] + step;
                        _heap.Push(n, nd);
                    }
                }
            }
        }

        /// <summary>from 위치에서 플레이어 쪽 최단 경로로 갈 방향 (길이 1). 길이 없으면 곧장.</summary>
        public Vector2 FlowDirection(Vector2 from)
        {
            Player p = Player.Instance;
            Vector2 straight = p != null ? ((Vector2)p.transform.position - from).normalized : Vector2.zero;
            if (_dist == null || _playerCell < 0) return straight;
            int c = CellOf(from);
            float best = _dist[c];
            int bestN = -1;
            int cx = c % _w, cy = c / _w;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + DX[k], ny = cy + DY[k];
                if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                int n = ny * _w + nx;
                if (_dist[n] < best)
                {
                    best = _dist[n];
                    bestN = n;
                }
            }
            if (bestN < 0) return straight;
            Vector2 d = CellCenter(bestN % _w, bestN / _w) - from;
            return d.sqrMagnitude > 0.0001f ? d.normalized : straight;
        }

        /// <summary>from에서 플레이어까지 막힘 없이 곧게 갈 수 있는지 (흐름장 거리가 곧은 거리와 거의 같으면 열린 길)</summary>
        public bool HasOpenPath(Vector2 from)
        {
            Player p = Player.Instance;
            if (p == null || _dist == null || _playerCell < 0) return true;
            int cell = CellOf(from);
            if (_dist[cell] == float.MaxValue) return true;
            float field = _len[cell];
            float straight = Vector2.Distance(from, p.transform.position) / cellSize;
            return field <= straight * 1.15f + 1.5f;
        }

        // ───── 공격 자리 ─────

        void AssignSlots(Vector2 player)
        {
            for (int i = 0; i < _slotTaken.Length; i++) _slotTaken[i] = false;
            _assigned.Clear();
            _sorted.Clear();
            foreach (var e in Enemy.Active)
                if (e.UsesSlots && !e.IsDying) _sorted.Add(e);
            _sorted.Sort((a, b) => ((Vector2)a.transform.position - player).sqrMagnitude
                                   .CompareTo(((Vector2)b.transform.position - player).sqrMagnitude));
            foreach (var e in _sorted)
            {
                Vector2 pos = e.transform.position;
                int best = -1;
                float bestScore = float.MaxValue;
                for (int i = 0; i < _slotOffsets.Count; i++)
                {
                    if (_slotTaken[i]) continue;
                    Vector2 slot = player + _slotOffsets[i];
                    if (_blocked != null && _blocked[CellOf(slot)]) continue;
                    // 안쪽 줄을 먼저, 그 안에서는 가까운 자리
                    float score = _slotRing[i] * 100f + (slot - pos).sqrMagnitude;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                if (best < 0) break;
                _slotTaken[best] = true;
                _assigned[e] = best;
            }
        }

        /// <summary>
        /// 원귀가 이번에 움직일 속도. standOff > 0 이면 그 거리에서 멈춘다 (역귀 호리병 사거리).
        /// </summary>
        public Vector2 Steer(Enemy e, Vector2 pos, float speed, float standOff = 0f)
        {
            Player p = Player.Instance;
            if (p == null) return Vector2.zero;
            Vector2 player = p.transform.position;

            Vector2 goal;
            if (standOff > 0f)
            {
                Vector2 away = pos - player;
                goal = player + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down) * standOff;
            }
            else if (_assigned.TryGetValue(e, out int slot))
            {
                goal = player + _slotOffsets[slot];
            }
            else
            {
                Vector2 away = pos - player;
                goal = player + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down) * WaitRadius;
            }

            Vector2 seek;
            Vector2 toGoal = goal - pos;
            if (HasOpenPath(pos))
            {
                float d = toGoal.magnitude;
                seek = d <= arriveDistance ? Vector2.zero : toGoal / d * Mathf.Clamp01(d / 0.5f);
            }
            else
            {
                seek = FlowDirection(pos);
            }

            Vector2 v = seek + Separation(e, pos) * separationWeight;
            if (v.sqrMagnitude > 1f) v.Normalize();
            return v * speed;
        }

        Vector2 Separation(Enemy self, Vector2 pos)
        {
            RebuildBuckets();
            Vector2 push = Vector2.zero;
            float myR = self.Radius;
            long key0X = Mathf.FloorToInt(pos.x), key0Y = Mathf.FloorToInt(pos.y);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (!_buckets.TryGetValue(Key(key0X + dx, key0Y + dy), out var list)) continue;
                    foreach (var o in list)
                    {
                        if (o == self) continue;
                        Vector2 d = pos - (Vector2)o.transform.position;
                        float want = myR + o.Radius + separationPadding;
                        float m = d.magnitude;
                        if (m >= want) continue;
                        if (m < 0.0001f) { d = Random.insideUnitCircle; m = 0.0001f; }
                        push += d / m * ((want - m) / want);
                    }
                }
            return push;
        }

        static long Key(long x, long y) => (x << 32) ^ (y & 0xffffffffL);

        void RebuildBuckets()
        {
            if (_bucketFrame == Time.frameCount) return;
            _bucketFrame = Time.frameCount;
            foreach (var l in _buckets.Values) { l.Clear(); _bucketPool.Push(l); }
            _buckets.Clear();
            foreach (var e in Enemy.Active)
            {
                if (e.IsDying) continue;
                Vector2 p = e.transform.position;
                long k = Key(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                if (!_buckets.TryGetValue(k, out var list))
                {
                    list = _bucketPool.Count > 0 ? _bucketPool.Pop() : new List<Enemy>();
                    _buckets[k] = list;
                }
                list.Add(e);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (_blocked == null) return;
            Gizmos.color = new Color(1f, 0f, 0f, 0.35f);
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                    if (_blocked[y * _w + x])
                        Gizmos.DrawCube(CellCenter(x, y), Vector3.one * cellSize * 0.9f);
            Player p = Player.Instance;
            if (p == null) return;
            Gizmos.color = Color.cyan;
            foreach (var o in _slotOffsets)
                Gizmos.DrawWireSphere((Vector2)p.transform.position + o, 0.1f);
        }

        /// <summary>흐름장 계산용 최소 힙</summary>
        sealed class MinHeap
        {
            readonly List<int> _items = new List<int>();
            readonly List<float> _keys = new List<float>();
            public int Count => _items.Count;
            public void Clear() { _items.Clear(); _keys.Clear(); }

            public void Push(int item, float key)
            {
                _items.Add(item); _keys.Add(key);
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (_keys[p] <= _keys[i]) break;
                    Swap(i, p);
                    i = p;
                }
            }

            public void Pop(out int item, out float key)
            {
                item = _items[0]; key = _keys[0];
                int last = _items.Count - 1;
                _items[0] = _items[last]; _keys[0] = _keys[last];
                _items.RemoveAt(last); _keys.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, s = i;
                    if (l < _items.Count && _keys[l] < _keys[s]) s = l;
                    if (r < _items.Count && _keys[r] < _keys[s]) s = r;
                    if (s == i) break;
                    Swap(i, s);
                    i = s;
                }
            }

            void Swap(int a, int b)
            {
                (_items[a], _items[b]) = (_items[b], _items[a]);
                (_keys[a], _keys[b]) = (_keys[b], _keys[a]);
            }
        }
    }
}
