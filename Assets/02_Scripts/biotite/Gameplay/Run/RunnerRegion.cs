using System;
using Enemies;
using UnityEngine;

namespace RunSystem
{
    // 러너 한 지역 = 한 종족의 땅, 그 종족 카드로 짠 마차들이 나오고 부수면 이 땅의 화물을 뺏는다
    [Serializable]
    public class RunnerRegion
    {
        [SerializeField] private EFaction faction;
        [SerializeField] private LootTable cargo = new LootTable();   // 적 마차를 부수면 굴리는 화물
        [SerializeField] private MapThemeData theme;   // 이 땅의 겉모습, 비우면 앞 지역 그대로

        public EFaction Faction => faction;
        public LootTable Cargo => cargo;
        public MapThemeData Theme => theme;
    }
}
