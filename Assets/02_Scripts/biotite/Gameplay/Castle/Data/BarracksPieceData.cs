using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CastleSystem
{
    // 막사 기물, 대결을 시작할 때 내보낼 부대와 싸우는 동안 보낼 지원군을 정한다
    [CreateAssetMenu(fileName = "NewBarracksPiece", menuName = "Castle/Barracks Piece")]
    public class BarracksPieceData : PieceData
    {
        [SerializeField] private UnitData unitData;             // 내보낼 병사
        [SerializeField, Min(1)] private int unitSquad = 4;     // 대결을 시작할 때 내보내는 병사 수
        [SerializeField, Min(0f)] private float reinforceGap;   // 지원군이 나오는 간격 (초), 0이면 나오지 않는다

        public UnitData UnitData => unitData;
        public int SquadSize => unitSquad;
        public float ReinforceGap => reinforceGap;

        public override IEnumerable<PassiveAbility> AllPassives => unitData != null ? Passives.Concat(unitData.Passives) : Passives;
        public override IEnumerable<TriggerAbility> AllAbilities => unitData != null ? Abilities.Concat(unitData.Abilities) : Abilities;

        /// <summary>대결 중 기물이 직접 할 행동을 만든다.</summary>
        /// <param name="body">기물의 몸</param>
        /// <param name="owner">기물을 실은 성</param>
        /// <returns>행동, 없으면 null</returns>
        public override IPartAction CreateAction(PartBody body, CastleController owner)
        {
            return new Barracks(body, owner);
        }
    }
}
