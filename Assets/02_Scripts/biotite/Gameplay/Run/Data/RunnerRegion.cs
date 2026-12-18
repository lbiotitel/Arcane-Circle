using System;
using UnityEngine;

namespace RunSystem
{
    // 종족 하나와 그 땅의 겉모습
    [Serializable]
    public class RunnerRegion
    {
        [SerializeField] private EFaction faction;
        [SerializeField] private MapThemeData theme;   // 비우면 앞 판의 땅 그대로

        public EFaction Faction => faction;
        public MapThemeData Theme => theme;
    }
}
