using System;
using System.Collections.Generic;
using UnityEngine;

namespace Maps
{
    // 전투 한 번에 세울 적 배치: 자리마다 적 id와 스포너 기준 위치
    [Serializable]
    public class EnemyTemplate
    {
        // 적 한 자리
        [Serializable]
        public class Slot
        {
            [SerializeField] private string enemyId;
            [SerializeField] private Vector3 position;   // 스포너 기준 (+z가 플레이어에게서 먼 쪽)

            public string EnemyId => enemyId;
            public Vector3 Position => position;

            /// <summary>적 id와 위치로 자리를 만든다.</summary>
            /// <param name="enemyId">세울 적의 id</param>
            /// <param name="position">스포너 기준 위치</param>
            public Slot(string enemyId, Vector3 position)
            {
                this.enemyId = enemyId;
                this.position = position;
            }
        }

        [SerializeField] private List<Slot> slots = new List<Slot>();

        public IReadOnlyList<Slot> Slots => slots;

        /// <summary>자리 목록으로 템플릿을 만든다.</summary>
        /// <param name="slots">적 자리 목록</param>
        public EnemyTemplate(List<Slot> slots)
        {
            this.slots = slots;
        }
    }
}
