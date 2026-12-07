using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 웨이브 설정. Assets/Data/Waves 의 에셋을 Inspector에서 고친다.
    /// 시간·성장 값은 PC 천명 DefaultWaves, 원귀 수는 PC(2인 기준)의 절반.
    /// 흐름: 웨이브 1~4 → 5 중간 보스 → 6~10 → 최종전(억쇠).
    /// </summary>
    [CreateAssetMenu(menuName = "CheonMyeong/Wave Config", fileName = "WaveConfig")]
    public class WaveConfig : ScriptableObject
    {
        [Serializable]
        public class SpawnEntry
        {
            public Enemy prefab;
            [Min(0)] public float weight = 1f;
        }

        [Serializable]
        public class Wave
        {
            public string label = "1웨이브";
            [Tooltip("켜면 이 웨이브는 중간 보스(어린 억쇠)가 나온다. 원귀 수 · 종류는 함께 나오는 원귀 (0이면 보스만)")]
            public bool midBoss;
            [Tooltip("이 웨이브에 나오는 원귀 수")]
            [Min(0)] public int enemyCount = 63;
            public SpawnEntry[] spawns;
        }

        [Header("시간 (초)")]
        [Tooltip("게임 시작 후 첫 웨이브까지")]
        [Min(0)] public float preparationSeconds = 15f;
        [Tooltip("웨이브 사이 정비 시간")]
        [Min(0)] public float intermissionSeconds = 15f;
        [Min(1)] public float waveDurationSeconds = 75f;
        [Tooltip("웨이브 끝나기 이 시간 전에 소환을 멈춘다")]
        [Min(0)] public float spawnEndsBeforeWaveEnd = 30f;
        [Tooltip("최종전 시간. 이 안에 억쇠를 못 잡으면 패배")]
        [Min(1)] public float finalBattleSeconds = 180f;
        [Tooltip("중간 보스 시간 (이 안에 못 쫓아내면 실패). 0이면 웨이브 시간")]
        [Min(0)] public float midBossSeconds = 120f;
        [Tooltip("최종전에 억쇠와 함께 나오는 원귀 수 (억쇠의 원귀 부르기와 따로)")]
        [Min(0)] public int finalBattleEnemyCount = 30;
        public SpawnEntry[] finalBattleSpawns;
        [Tooltip("보스가 나오기 전 잠깐 쉬는 시간")]
        [Min(0)] public float bossIntroSeconds = 3f;

        [Header("웨이브마다 원귀가 세지는 정도")]
        [Tooltip("웨이브 1개당 체력 증가 비율 (0.1 = +10%)")]
        [Min(0)] public float healthGrowthPerWave = 0.1f;
        [Tooltip("웨이브 1개당 피해 증가 비율")]
        [Min(0)] public float damageGrowthPerWave = 0.07f;

        [Header("원한 단계 (PC 250·630·1,260의 절반)")]
        [Tooltip("짙음·한·폭주가 시작되는 원한")]
        public int[] grudgeStageThresholds = { 125, 315, 630 };
        public string[] grudgeStageNames = { "맑음", "짙음", "한", "폭주" };

        [Header("클리어 보상 (억쇠를 봉인했을 때)")]
        [Tooltip("최초 클리어 (스테이지마다 한 번): 오색천 5 · 엽전 1,000 · 장비 4 (일반 60 · 희귀 30 · 영웅 10) · 영옥 100")]
        public ClearReward firstClearReward = new ClearReward
        {
            yeopjeon = 1000, ohsaekcheon = 5, diamond = 100, equipCount = 4,
            equipGradeWeights = new float[] { 60, 30, 10, 0, 0 },
        };
        [Tooltip("반복 클리어: 오색천 1 · 엽전 200 · 장비 1 (일반 75 · 희귀 25)")]
        public ClearReward repeatClearReward = new ClearReward
        {
            yeopjeon = 200, ohsaekcheon = 1, diamond = 0, equipCount = 1,
            equipGradeWeights = new float[] { 75, 25, 0, 0, 0 },
        };

        [Header("기타")]
        [Tooltip("웨이브 끝 정비 때 회복하는 최대 체력 비율")]
        [Range(0, 1)] public float endOfWaveHealRatio = 0.1f;
        [Tooltip("동시에 살아 있을 수 있는 원귀 수")]
        [Min(1)] public int maxAliveEnemies = 300;
        [Tooltip("화면 밖 소환 여유 거리 (유닛)")]
        [Min(0)] public float spawnScreenMargin = 1f;

        public Wave[] waves;

        [Header("난이도 배수 (이지 = 모두 1, 하드 = 따로 만든 웨이브 표)")]
        [Tooltip("원귀 · 보스 체력 배수")]
        [Min(0.01f)] public float healthMultiplier = 1f;
        [Tooltip("원귀 · 보스가 주는 피해 배수 (지금 체력 % 피해 · 즉사는 제외)")]
        [Min(0.01f)] public float damageMultiplier = 1f;
        [Tooltip("레벨업에 필요한 경험치 배수")]
        [Min(0.01f)] public float expMultiplier = 1f;
        [Tooltip("판에서 주운 엽전 배수 (결과 창에서 곱함)")]
        [Min(0)] public float coinMultiplier = 1f;
        [Tooltip("중간 보스 웨이브에 나오는 어린 억쇠 수")]
        [Min(1)] public int midBossCount = 1;
        [Tooltip("최종전에 억쇠와 함께 나오는 어린 억쇠 수")]
        [Min(0)] public int finalKidCount = 0;

        public float MidBossSeconds => midBossSeconds > 0f ? midBossSeconds : waveDurationSeconds;
    }

    /// <summary>스테이지 클리어 보상 한 묶음 (장비는 칸 무작위, 등급은 비율로)</summary>
    [Serializable]
    public class ClearReward
    {
        [Min(0)] public int yeopjeon;
        [Min(0)] public int ohsaekcheon;
        [Tooltip("무료 영옥")]
        [Min(0)] public int diamond;
        [Min(0)] public int equipCount;
        [Tooltip("장비 등급 비율 (일반 · 희귀 · 영웅 · 전설 · 초월)")]
        public float[] equipGradeWeights = { 100, 0, 0, 0, 0 };
    }
}
