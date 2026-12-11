using System;
using UnityEngine;

namespace Relics
{
    // 시설이 동작할 때 정한 확률로 나오는 획득처
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceAssembly: "Hoon")]   // asmdef 통합 전 데이터(asm: Hoon) 호환
    public class ChanceSource : RelicSource
    {
        [SerializeField] private ERelicSource source;
        [SerializeField, Range(0f, 1f)] private float chance;   // 한 번 굴릴 때 이 유물이 나올 확률

        public ERelicSource Source => source;
        public float Chance => chance;

        /// <summary>시설과 확률로 획득처를 만든다.</summary>
        /// <param name="source">굴리는 시설</param>
        /// <param name="chance">나올 확률 (0~1)</param>
        public ChanceSource(ERelicSource source, float chance)
        {
            this.source = source;
            this.chance = chance;
        }
    }
}
