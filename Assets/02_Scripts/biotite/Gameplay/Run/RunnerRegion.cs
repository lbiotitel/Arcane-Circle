using System.Collections.Generic;
using System;
using Enemies;
using UnityEngine;

namespace RunSystem
{
    // 러너 한 지역 = 한 종족의 땅, 낮 동안 나올 적과 경계에서 막아서는 영주, 꺾으면 그 종족 카드를 얻는다
    [Serializable]
    public class RunnerRegion
    {
        [SerializeField] private EFaction faction;
        [SerializeField] private List<EnemyData> enemies = new List<EnemyData>();
        [SerializeField] private EnemyData lord;

        public EFaction Faction => faction;
        public IReadOnlyList<EnemyData> Enemies => enemies;
        public EnemyData Lord => lord;
    }
}
