using System;
using UnityEngine;

namespace WagonSystem
{
    // 받을 기물 가운데 가장 비싼 것의 능력을 이번 대결 동안 물려받는다
    [Serializable]
    public class InheritAbilityEffect : TriggerEffect
    {
        private const float WHOLE_DUEL = 999f;   // 대결 내내 잠재우는 시간 (초)

        [SerializeField, Min(0f)] private float multiplier = 1f;   // 물려받은 능력의 배율
        [SerializeField] private bool isSealed;                    // 능력을 내준 기물을 잠재울지
        [SerializeField] private bool isUnitCopied;                // 그 막사의 병사까지 따라 할지

        public override bool IsTargetShown => true;

        /// <summary>능력을 물려받는다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            PartBody source = FindPriciest(context);
            if (source == null) return;
            context.TriggerList.Inherit(context.Team, context.Owner, source.Part, multiplier);
            if (isUnitCopied) Mimic(context, source.Part.Data as BarracksPieceData);
            if (isSealed) source.Status.TryAdd(EStatus.Seal, 0d, context.Owner, WHOLE_DUEL);
        }

        /// <summary>이번 대결 동안 그 막사의 병사와 패시브를 따라 하고 스탯을 다시 건다.</summary>
        /// <param name="context">발동 정보</param>
        /// <param name="piece">따라 할 막사</param>
        private static void Mimic(TriggerContext context, BarracksPieceData piece)
        {
            context.OwnerAccount.MimicPiece = piece;
            context.WagonController.CombatStats.Refresh();
        }

        /// <summary>받을 기물에서 자기와 물려받는 기물을 빼고 가장 비싼 것을 찾는다.</summary>
        /// <param name="context">발동 정보</param>
        /// <returns>기물의 몸, 없으면 null</returns>
        private static PartBody FindPriciest(TriggerContext context)
        {
            PartBody best = null;
            foreach (PartBody body in context.Targets)
            {
                if (body.Part == context.Owner || InheritsAbility(body.Part.Data)) continue;   // 물려받기를 물려받으면 끝없이 되풀이된다
                if (best == null || body.Part.Data.Price > best.Part.Data.Price) best = body;
            }
            return best;
        }

        /// <summary>다른 기물의 능력을 물려받는 기물인지 확인한다.</summary>
        /// <param name="data">볼 기물</param>
        /// <returns>물려받는 기물인지</returns>
        private static bool InheritsAbility(WagonPartData data)
        {
            foreach (TriggerAbility ability in data.Abilities)
                foreach (TriggerEffect effect in ability.Effects) if (effect is InheritAbilityEffect) return true;
            return false;
        }

        /// <summary>하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public override string Describe(double scale)
        {
            string power = multiplier == 1f ? string.Empty : $" {multiplier:0.#}배로";
            string look = isUnitCopied ? "병사 모습과 " : string.Empty;
            string cost = isSealed ? "잠재우고 " : string.Empty;
            return $"중 가장 비싼 것을 {cost}{look}능력을{power} 물려받음";
        }
    }
}
