using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CastleSystem
{
    // 병사를 어디서 어떻게 부르는지
    public enum ESummonMode
    {
        Owner,    // 능력을 가진 기물 자리에서 부른다
        Revive,   // 쓰러진 병사를 그 자리에서 우리 편으로 되살린다
        Again,    // 사건의 병사와 같은 병사를 그 자리에 더 부른다
        Fallen,   // 받을 막사의 쓰러진 병사를 되살린다 (막사가 없으면 우리 병사 모두에서)
    }

    // 병사가 나타날 자리
    public enum ESummonPlace
    {
        Default,      // 부르는 방법대로
        OurFront,     // 우리 성 앞
        EnemyFront,   // 적 성 앞
        EnemyRear,    // 적 뒷줄
        EventSpot,    // 사건이 일어난 자리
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
        [ShowIf(nameof(mode), ESummonMode.Fallen)]
        [SerializeField, Range(0f, 1f)] private float share;       // 쓰러진 병사 중 되살릴 비율, 0이면 수로 정한다
        [SerializeField] private ESummonPlace place;               // 나타날 자리
        [SerializeField, Range(0.01f, 1f)] private float hpRatio = 1f;   // 나타날 때 체력 비율
        [SerializeField, Min(0f)] private float seconds;           // 싸우다 저절로 쓰러질 때까지 (초), 0이면 끝까지
        [SerializeField] private bool isFlying;                    // 날개를 달고 공중군이 되는지
        [SerializeField, Min(0f)] private float protectTime;       // 나타난 뒤 피해를 받지 않는 시간 (초)
        [SerializeField, Min(0f)] private double landingDamage;    // 나타난 자리의 적에게 줄 피해 (성 공격력 배율), 0이면 없음

        public override bool IsTargetShown => mode == ESummonMode.Fallen;   // 어느 막사의 쓰러진 병사인지 쓴다

        private const float LANDING_RADIUS = 1.2f;   // 나타난 자리의 피해 반경 (m)

        /// <summary>병사를 부르거나 되살린다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            if (mode == ESummonMode.Fallen)
            {
                ReviveFallen(context);
                return;
            }
            BarracksPieceData piece = PickPiece(context);
            if (piece == null) return;
            PlacedPart owner = context.Owner;
            if (mode == ESummonMode.Revive && unitPiece == null && context.Target is Unit fallen && context.CastleController.Layout.Placed.Contains(fallen.Part))
            {
                if (!context.CastleController.Army.TryTakeFallen(fallen)) return;   // 이미 되살아났던 병사는 다시 일어나지 않는다
                owner = fallen.Part;
            }
            Vector3 point = mode != ESummonMode.Owner ? context.Position : context.OwnerBody.Position;
            for (int i = 0; i < GetCount(context.Scale); i++) Create(context, owner, piece, point);
        }

        /// <summary>쓰러진 병사를 정한 수만큼 되살린다.</summary>
        /// <param name="context">발동 정보</param>
        private void ReviveFallen(TriggerContext context)
        {
            List<PlacedPart> owners = new List<PlacedPart>();
            foreach (PartBody body in context.Targets) if (body.PartAction is Barracks) owners.Add(body.Part);
            foreach (UnitArmy.Fallen fallen in context.CastleController.Army.TakeFallen(owners, share > 0f ? 0 : GetCount(context.Scale), share))
                Create(context, fallen.Part, unitPiece != null ? unitPiece : fallen.Unit.Piece, fallen.Position);
        }

        /// <summary>병사 하나를 나타나게 한다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="owner">병사를 가질 기물</param>
        /// <param name="piece">병사의 모습·공격을 가진 막사 기물</param>
        /// <param name="point">부르는 방법대로의 자리</param>
        private void Create(TriggerContext context, PlacedPart owner, BarracksPieceData piece, Vector3 point)
        {
            UnitArmy army = context.CastleController.Army;
            point = place switch
            {
                ESummonPlace.OurFront => context.CastleController.Castle.FrontEdge,
                ESummonPlace.EnemyFront => context.Hostile.Castle.FrontEdge,
                ESummonPlace.EnemyRear => army.FindRear(),
                ESummonPlace.EventSpot => context.Position,
                _ => point,
            };
            PartBody body = context.Team.FindBody(owner);
            Unit unit = army.Summon(owner, piece, body.PartAction?.UnitBonusStats, point, body.transform.rotation, size, strength, isFlying);
            if (landingDamage > 0d) BlastEffect.Explode(context, point, LANDING_RADIUS, landingDamage, 0f);
            if (unit == null) return;
            if (hpRatio < 1f) unit.SetHpRatio(hpRatio);
            if (seconds > 0f) unit.SetLifetime(seconds);
            if (protectTime > 0f) unit.Status.TryAdd(EStatus.Invincible, 0d, context.Owner, protectTime);
            if (mode == ESummonMode.Owner || mode == ESummonMode.Again) return;
            unit.IsRevived = true;
            context.EnqueueEvent(ETrigger.UnitRevived, unit.Position, unit, unit: unit);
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
            if (mode == ESummonMode.Fallen) return $"쓰러진 병사 {(share > 0f ? $"{share * 100f:0}%" : $"{total}명")}{(hpRatio < 1f ? $" 체력 {hpRatio * 100f:0}%로" : string.Empty)} 되살림";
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
