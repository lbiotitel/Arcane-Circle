using System;
using System.Collections.Generic;
using Items;
using Stats;

namespace WagonSystem
{
    // 효과를 거는 차례: 앞의 것이 뒤의 것이 닿는 범위나 수치를 바꾼다
    public enum EEffectStep
    {
        Reach,    // 닿는 범위
        Power,    // 수치 배율
        Normal,   // 나머지
    }

    // 패시브 능력이 하는 일의 부모, 필요한 시점의 메서드만 채운다
    [Serializable]
    public abstract class PassiveEffect
    {
        public virtual bool IsRoundCounted => false;               // 놓은 뒤 지난 판을 세는지
        public virtual EEffectStep Step => EEffectStep.Normal;   // 거는 차례
        public virtual bool IsMimic => false;                    // 맞닿은 기물을 따라 하는지

        /// <summary>조립할 때: 받는 기물에 효과를 건다 (기물의 성질을 바꾸는 효과는 여기서 바로 바꾼다).</summary>
        /// <param name="receiver">받는 기물의 통장</param>
        /// <param name="giver">패시브를 가진 기물의 통장</param>
        /// <param name="amount">센 개수</param>
        public virtual void Attach(EffectAccount receiver, EffectAccount giver, double amount)
        {
            receiver.AddEffect(this, giver.Part, giver.Power * amount);
        }

        /// <summary>조립할 때: 받는 기물에 줄 스탯을 더한다.</summary>
        /// <param name="passive">이 효과를 담은 패시브</param>
        /// <param name="board">패시브를 가진 기물이 놓인 바닥판</param>
        /// <param name="rival">그 상대의 바닥판, 대결 중이 아니면 null</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="isForUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public virtual void CollectStats(PassiveAbility passive, WagonBoard board, WagonBoard rival, PlacedPart giver, bool isForUnit, List<StatModifier> result)
        {
        }

        /// <summary>쏠 때: 이번 공격을 고쳐 쓴다.</summary>
        /// <param name="draft">이번 공격</param>
        /// <param name="scale">수치 배율 (준 기물의 배율 × 센 개수)</param>
        public virtual void ModifyAttack(AttackDraft draft, double scale)
        {
        }

        /// <summary>맞을 때: 이번 피해를 고쳐 쓴다.</summary>
        /// <param name="draft">이번 피해</param>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <param name="scale">수치 배율 (준 기물의 배율 × 센 개수)</param>
        public virtual void ModifyHit(HitDraft draft, PlacedPart giver, double scale)
        {
        }

        /// <summary>회복할 때: 이번 회복을 고쳐 쓴다.</summary>
        /// <param name="draft">이번 회복</param>
        public virtual void ModifyHeal(HealDraft draft)
        {
        }

        /// <summary>상태이상이 걸릴 때: 대신 받을 기물을 정한다.</summary>
        /// <param name="giver">패시브를 가진 기물</param>
        /// <returns>대신 받을 기물, 그대로 받으면 null</returns>
        public virtual PlacedPart RedirectStatus(PlacedPart giver)
        {
            return null;
        }

        /// <summary>대결 시작: 기물이 더 쓸 능력을 담는다.</summary>
        /// <param name="owner">받는 기물</param>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="result">능력을 담을 목록 (비우지 않고 덧붙인다)</param>
        public virtual void CollectAbilities(PlacedPart owner, WagonBoard board, List<TriggerAbility> result)
        {
        }

        /// <summary>판이 끝날 때: 기물이 변할 때가 됐으면 무엇으로 변할지 정한다.</summary>
        /// <param name="part">패시브를 가진 기물</param>
        /// <param name="pick">그 등급의 무작위 기물을 뽑는 함수</param>
        /// <returns>변할 기물, 변하지 않으면 null</returns>
        public virtual WagonPartData TransformInto(PlacedPart part, Func<EItemGrade, WagonPartData> pick)
        {
            return null;
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public abstract string Describe(double scale);
    }
}
