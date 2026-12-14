using System;
using System.Collections.Generic;
using Enemies;
using UnityEngine;

namespace Prototype.Runner
{
    // 러너 한 지역 = 한 종족의 땅, 낮 동안 나올 적과 경계에서 막아서는 영주, 꺾으면 교역로가 열리는 거래처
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
