using System.Collections.Generic;
using System.Linq;
using Stats;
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

        public override IEnumerable<TriggerAbility> AllAbilities => unitData != null ? Abilities.Concat(unitData.Abilities) : Abilities;

        /// <summary>받은 스탯을 막사의 병사가 쓰는지 정한다 (건물에만 쓰는 것은 뺀다).</summary>
        /// <param name="type">받은 스탯</param>
        /// <param name="receiver">막사가 받았을 때 쓰는 쪽</param>
        /// <returns>행동에 쓰는지</returns>
        public override bool UsesInAction(EStatType type, EStatReceiver receiver)
        {
            return !StatRoute.StaysOnPiece(type) || receiver != EStatReceiver.Piece;
        }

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
