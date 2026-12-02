using System;
using UnityEngine;

namespace CheonMyeong
{
    /// <summary>
    /// 웨이브 설정. Assets/Data/Waves 의 에셋을 Inspector에서 고친다.
    /// 시간·성장 값은 PC 천명 DefaultWaves, 원귀 수는 PC(2인 기준)의 절반.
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

        [Header("웨이브마다 원귀가 세지는 정도")]
        [Tooltip("웨이브 1개당 체력 증가 비율 (0.1 = +10%)")]
        [Min(0)] public float healthGrowthPerWave = 0.1f;
        [Tooltip("웨이브 1개당 피해 증가 비율")]
        [Min(0)] public float damageGrowthPerWave = 0.07f;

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
