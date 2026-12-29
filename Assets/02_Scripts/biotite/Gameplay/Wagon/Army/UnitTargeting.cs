using Combat;
using UnityEngine;

namespace WagonSystem
{
    // 병사가 때릴 대상을 고른다: 결투 상대 → 가까운 도발 병사 → 노리기로 정한 병사 → 가장 가까운 병사(같은 층 먼저) 순서다
    public class UnitTargeting
    {
        private const float GUARD_RADIUS = 4f;      // 지키는 병사가 막으러 나서는 거리 (m)
        public const float GUARD_TIME = 10f;        // 지키는 병사가 성 앞에 머무는 시간 (초)
        private const float LURE_RADIUS = 5f;       // 도발이나 표식이 걸린 병사에게 끌리는 거리 (m)
        private float? guardEnd;                    // 지키기를 끝낼 시각, 아직 안 쟀으면 null

        private readonly Unit self;
        private RivalField rivalField;   // 노릴 상대 진영

        private Unit challenger;   // 결투 상대, 있으면 그 병사만 노린다
        private bool IsChallenged => challenger != null && challenger.IsTargetable && self.AttackLayer.CanReach(challenger);

        /// <summary>대상을 고를 병사와 상대 진영을 받아 만든다.</summary>
        /// <param name="self">대상을 고를 병사</param>
        /// <param name="rivalField">노릴 상대 진영</param>
        public UnitTargeting(Unit self, RivalField rivalField)
        {
            this.self = self;
            this.rivalField = rivalField;
        }

        /// <summary>노릴 상대 진영을 바꾸고 노리던 대상을 잊는다.</summary>
        /// <param name="rivals">새로 노릴 상대 진영</param>
        public void SetRivals(RivalField rivals)
        {
            rivalField = rivals;
            Forget();
        }

        /// <summary>결투 상대를 잊어 다음에 새로 고르게 한다.</summary>
        public void Forget()
        {
            challenger = null;
        }

        /// <summary>그 병사하고만 싸우게 한다.</summary>
        /// <param name="rival">결투 상대</param>
        public void Challenge(Unit rival)
        {
            challenger = rival;
        }

        /// <summary>지금 때릴 병사를 고른다 (지키는 병사는 처음 얼마 동안 다가온 병사만 막는다).</summary>
        /// <returns>때릴 병사, 없으면 null</returns>
        public ITargetable Choose()
        {
            EAim aim = self.EffectAccount.Aim;
            if (aim.HasFlag(EAim.GuardFort) && IsGuarding()) return Guard();
            if (IsChallenged) return challenger;
            Unit lured = rivalField.FindAimed(EAim.None, self.Position, LURE_RADIUS, self.AttackLayer);
            if (lured != null) return lured;
            Unit aimed = rivalField.FindAimed(aim, self.Position, float.PositiveInfinity, self.AttackLayer);
            return aimed != null ? aimed : FindRival();
        }

        /// <summary>아직 성 앞을 지킬 시간인지 본다, 처음 물을 때부터 잰다.</summary>
        /// <returns>지킬지</returns>
        private bool IsGuarding()
        {
            guardEnd ??= Time.time + GUARD_TIME;
            return Time.time < guardEnd;
        }


        /// <summary>다가온 상대 병사를 막아서고, 떠 있는 병사면 나와 싸우게 만든다.</summary>
        /// <returns>막아설 병사, 없으면 null</returns>
        private Unit Guard()
        {
            Unit rival = IsChallenged ? challenger : rivalField.FindNearest(self.Position, GUARD_RADIUS, self.IsAirborne, true);
            if (rival != null && rival.IsAirborne) rival.Challenge(self);
            return rival != null && self.AttackLayer.CanReach(rival) ? rival : null;
        }

        /// <summary>거리와 상관없이 공격이 닿는 가장 가까운 상대 병사를 찾는다 (같은 층에 없으면 다른 층에서 찾는다).</summary>
        /// <returns>먼저 싸울 병사, 때릴 수 있는 병사가 없으면 null</returns>
        private Unit FindRival()
        {
            Unit rival = rivalField.FindNearest(self.Position, float.PositiveInfinity, self.IsAirborne, false, self.AttackLayer);
            return rival != null ? rival : rivalField.FindNearest(self.Position, float.PositiveInfinity, self.IsAirborne, true, self.AttackLayer);
        }

        /// <summary>남은 상대 성을 찾는다.</summary>
        /// <returns>상대 성, 없으면 null</returns>
        public Castle FindHostileCastle()
        {
            return Castle.Find(rivalField.Entities);
        }
    }
}
