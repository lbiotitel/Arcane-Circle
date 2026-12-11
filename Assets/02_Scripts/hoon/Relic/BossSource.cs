using System;
using GameEvents;
using UnityEngine;

namespace Relics
{
    // 특정 보스를 처치하면 지급되는 획득처
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceAssembly: "Hoon")]   // asmdef 통합 전 데이터(asm: Hoon) 호환
    public class BossSource : EventSource
    {
        [SerializeField] private string bossId;   // 보스가 된 대상의 EnemyData.Id

        /// <summary>보스 id로 획득처를 만든다.</summary>
        /// <param name="bossId">보스가 된 대상의 EnemyData.Id</param>
        public BossSource(string bossId)
        {
            this.bossId = bossId;
        }

        /// <summary>같은 보스의 처치 이벤트인지 확인한다.</summary>
        /// <param name="evt">발행된 이벤트</param>
        /// <returns>BossDefeatedEvent이고 id가 같으면 true</returns>
        public override bool Matches(object evt)
        {
            return evt is BossDefeatedEvent defeated && defeated.Id == bossId;
        }
    }
}
