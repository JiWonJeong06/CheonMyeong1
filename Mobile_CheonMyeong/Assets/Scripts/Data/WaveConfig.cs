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
            [Tooltip("켜면 이 웨이브는 중간 보스(어린 억쇠)만 나온다")]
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

        [Header("보상")]
        [Tooltip("억쇠를 봉인하면 받는 엽전")]
        [Min(0)] public int clearRewardGold = 200;

        [Header("기타")]
        [Tooltip("웨이브 끝 정비 때 회복하는 최대 체력 비율")]
        [Range(0, 1)] public float endOfWaveHealRatio = 0.1f;
        [Tooltip("동시에 살아 있을 수 있는 원귀 수")]
        [Min(1)] public int maxAliveEnemies = 300;
        [Tooltip("화면 밖 소환 여유 거리 (유닛)")]
        [Min(0)] public float spawnScreenMargin = 1f;

        public Wave[] waves;
    }
}
