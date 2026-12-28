using System;
using UnityEngine;

namespace WagonSystem
{
    // 병사를 어디서 어떻게 부르는지
    public enum ESummonMode
    {
        Owner,    // 능력을 가진 기물 자리에서 부른다 (약한 병사면 사건이 일어난 자리)
        Revive,   // 쓰러진 병사를 그 자리에서 우리 편으로 되살린다
        Again,    // 사건의 병사와 같은 병사를 그 자리에 더 부른다
    }

    // 능력을 가진 기물 자리에서 병사를 부르거나, 쓰러진 병사를 그 자리에서 우리 편으로 되살린다
    [Serializable]
    public class SummonEffect : TriggerEffect
    {
        [SerializeField] private ESummonMode mode;              // 어디서 어떻게 부를지
        [ShowIf(nameof(mode), ESummonMode.Owner, ESummonMode.Revive)]
        [SerializeField] private BarracksPieceData unitPiece;   // 부를 병사의 모습·공격을 가진 막사 기물, 되살릴 때 비우면 쓰러진 그 병사
        [SerializeField] private string unitName;             // 기물 문구에 쓸 병사 이름
        [SerializeField, Min(1)] private int count = 1;   // 부를 병사 수
        [SerializeField, Min(0.1f)] private float size = 1f;       // 병사 크기 배율
        [SerializeField, Min(0.01f)] private float strength = 1f;  // 병사 공격력·체력 배율

        /// <summary>정한 수만큼 병사를 부른다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            BarracksPieceData piece = PickPiece(context);
            if (piece == null) return;
            Transform root = context.OwnerBody.transform;
            Vector3 point = mode != ESummonMode.Owner || strength < 1f ? context.Position : root.position;
            for (int i = 0; i < GetCount(context.Scale); i++)
            {
                Unit unit = context.WagonController.Army.Spawn(context.Owner, piece, context.OwnerBody.PartAction?.UnitBonusStats, point, root.rotation, false, size, strength);
                if (unit != null && mode == ESummonMode.Revive) context.EnqueueEvent(ETrigger.UnitRevived, unit.Position, unit, unit: unit);
            }
        }

        /// <summary>부를 병사를 가진 막사 기물을 고른다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>막사 기물, 되살릴 병사가 없으면 null</returns>
        private BarracksPieceData PickPiece(TriggerContext context)
        {
            switch (mode)
            {
                case ESummonMode.Revive:
                    return !(context.Target is Unit fallen) ? null : unitPiece != null ? unitPiece : fallen.Piece;
                case ESummonMode.Again:
                    return context.Event.Unit?.Piece;
                default:
                    return unitPiece;
            }
        }

        /// <summary>병사 이름과 수를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            int total = GetCount(scale);
            if (mode == ESummonMode.Revive) return unitPiece == null ? "우리 편으로 되살아난다" : $"쓰러진 자리에 우리 편 {unitName} 소환";
            if (mode == ESummonMode.Again) return $"같은 병사 {total}명 더 소환";
            return total > 1 ? $"{unitName} {total}명 소환" : $"{unitName} 소환";
        }

        /// <summary>수치 배율을 반영한 병사 수를 구한다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>병사 수</returns>
        private int GetCount(double scale)
        {
            return (int)(count * scale);
        }
    }
}
