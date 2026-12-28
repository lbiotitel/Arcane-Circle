using System;
using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 대상 기물을 모두 부수고, 부순 가격의 합만큼 강한 병사를 부른다
    [Serializable]
    public class SacrificeSummonEffect : TriggerEffect
    {
        [SerializeField] private BarracksPieceData unitPiece;   // 부를 병사의 모습·공격을 가진 막사 기물
        [SerializeField] private string unitName;             // 기물 문구에 쓸 병사 이름
        [SerializeField, Min(1)] private int count = 1;   // 부를 병사 수
        [SerializeField, Min(0.1f)] private float size = 1f;   // 병사 크기 배율

        [SerializeField, Min(0.01f)] private float baseStrength = 1f;   // 바친 기물이 없을 때 공격력·체력 배율
        [SerializeField, Min(0f)] private float strengthPerGold;        // 바친 기물 가격 1마다 더하는 배율

        public override bool IsTargetShown => true;

        /// <summary>자신과 타워를 뺀 대상을 모두 부수고, 그 가격 합으로 강해진 병사를 부른다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            int gold = 0;
            foreach (PartBody body in new List<PartBody>(context.Targets))
            {
                if (body.Part == context.Owner || body.Part.Data.IsTower || body.Hp <= 0d) continue;
                gold += body.Part.Data.Price;
                body.Lose(body.Hp);
            }
            if (unitPiece == null) return;
            Transform root = context.OwnerBody.transform;
            float strength = baseStrength + strengthPerGold * gold;
            for (int i = 0; i < count; i++) context.WagonController.Army.Spawn(context.Owner, unitPiece, context.OwnerBody.PartAction?.UnitBonusStats, root.position, root.rotation, false, size, strength);
        }

        /// <summary>부수는 것과 부르는 병사를 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string unit = count > 1 ? $"{unitName} {count}명" : unitName;
            return $"모두 부수고, 부순 가격 1마다 강해지는 {unit} 소환";
        }
    }
}
