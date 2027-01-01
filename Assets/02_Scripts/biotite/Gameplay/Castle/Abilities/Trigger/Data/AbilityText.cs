using System.Collections.Generic;

namespace CastleSystem
{
    // 기물 능력을 "언제 누구에게 무엇을" 한 줄 문구로 바꾼다
    public static class AbilityText
    {
        private const string SOURCE_OBJECT = "그 기물을 ";   // 받는 쪽에서는 빼는 대상 글
        public const string ARMY = "우리 병사들 ";        // 부대가 나눠 받는 효과의 대상 글

        #region 능력 한 줄

        /// <summary>능력 한 줄을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="owner">능력을 가진 기물, 모르면 null</param>
        /// <returns>예: "병사 사망 ×10: ★ 포탑 공격력 +5%"</returns>
        public static string Line(TriggerAbility ability, PieceData owner = null)
        {
            return $"{Condition(ability)}: {ShortEffect(ability, owner)}";
        }

        /// <summary>누구에게 무엇을 하는지만 쓴다 (상태이상은 이름만 쓰고 설명은 따로 보여 준다).</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="owner">능력을 가진 기물, 모르면 null</param>
        /// <param name="power">수치 배율</param>
        /// <param name="placed">능력을 가진 놓인 기물, 주면 쌓인 지금 값도 쓴다</param>
        /// <returns>예: "★ 포탑 공격력 +5%"</returns>
        public static string ShortEffect(TriggerAbility ability, PieceData owner = null, double power = 1d, PlacedPart placed = null)
        {
            List<string> lines = new List<string>();
            foreach (TriggerEffect effect in ability.Effects) if (effect != null) lines.Add(WithValue(EffectText(ability, effect, owner, power), effect, power, placed));
            if (lines.Count == 0) return "효과 없음";
            string wait = ability.Delay > 0f ? $"{ability.Delay:0.#}초 뒤 " : string.Empty;
            if (ability.Repeats > 0) wait += $"{ability.Repeats}초 동안 1초마다 ";
            return $"{ability.Condition.Describe()}{wait}{string.Join(", ", lines)}{Limit(ability)}";
        }

        /// <summary>받는 기물 쪽에서 보는 능력 한 줄을 쓴다 (기물에 거는 효과만, 대상은 뺀다).</summary>
        /// <param name="ability">다른 기물의 능력</param>
        /// <param name="giver">능력을 가진 기물의 효과 통장</param>
        /// <returns>예: "부대 출전: 체력 3% 회복", 기물에 거는 효과가 없으면 빈 글</returns>
        public static string ReceivedLine(TriggerAbility ability, EffectAccount giver)
        {
            List<string> lines = new List<string>();
            foreach (TriggerEffect effect in ability.Effects) if (effect != null && effect.IsTargetShown) lines.Add(WithValue($"{(IsForArmy(ability, effect) ? ARMY : string.Empty)}{effect.Line(giver.Power).Replace(SOURCE_OBJECT, string.Empty)}", effect, giver.Power, giver.Part));
            if (lines.Count == 0) return string.Empty;
            return $"{Condition(ability, giver)}: {ability.Condition.Describe()}{string.Join(", ", lines)}{Limit(ability)}";
        }

        #endregion

        #region 언제 발동하는지

        /// <summary>언제 발동하는지만 쓴다 (통장을 주면 줄어든 횟수와 속도를 반영한 지금 값).</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="account">능력을 가진 기물의 효과 통장, 없으면 null</param>
        /// <returns>예: "병사 사망 ×10"</returns>
        public static string Condition(TriggerAbility ability, EffectAccount account = null)
        {
            float every = ability.EveryFor(account);
            return TriggerText(ability, ability.IsTimed && account != null ? every / (float)account.Speed : every);
        }

        /// <summary>언제 발동하는지 "무엇 ×몇 번"으로 짧게 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="every">몇 번째 사건마다인지</param>
        /// <returns>문구</returns>
        private static string TriggerText(TriggerAbility ability, float every)
        {
            string hp = ability.Condition.DescribeHp();
            if (hp.Length > 0) return hp;
            string counter = ability.CountBy == ECountBy.Unit ? "병사마다 " : ability.CountBy == ECountBy.Target ? "같은 적 " : string.Empty;
            string times = every > 1f ? $" {counter}×{every:0}" : string.Empty;
            bool isOurs = ability.TriggerSide == ETriggerSide.Ours;
            bool isSelf = isOurs && ability.TriggerArea == ENeighborArea.Self;
            bool isAll = isOurs && ability.TriggerArea == ENeighborArea.All;
            bool isFiltered = ability.TriggerKinds.Count > 0 || ability.TriggerTags.Count > 0;
            string source = ability.TriggerSide switch
            {
                ETriggerSide.Enemy => "적 ",
                ETriggerSide.Both => "양쪽 ",
                _ => isSelf || isAll ? string.Empty : $"{EquipmentText.AreaName(ability.TriggerArea)} ",
            };
            string part = $"{(isAll && !isFiltered ? "우리 " : source)}{PartFilter.Describe(ability.TriggerKinds, ability.TriggerTags)} ";
            string who = isSelf ? string.Empty : part;
            string army = isAll && !isFiltered ? ARMY : who;   // 체력과 보호막은 병사들이 갖는다
            string units = $"{(isSelf ? "이곳 " : source)}{(ability.IsStatusFiltered ? $"{StatusStyle.GetName(ability.TriggerStatus)} 걸린 " : string.Empty)}병사";
            string status = ability.IsStatusFiltered ? StatusStyle.GetName(ability.TriggerStatus) : "상태이상";
            switch (ability.Trigger)
            {
                case ETrigger.DuelStart:
                case ETrigger.LinedUp:
                    return "대결 시작";
                case ETrigger.Timer:
                    return ability.MaxTimes == 1 ? $"{every:0.#}초 후" : $"{every:0.#}초마다";
                case ETrigger.Fired:
                    return $"{who}공격{times}";
                case ETrigger.Hit:
                    return $"{who}{(ability.IsStatusFiltered ? $"{status} 걸린 적 " : string.Empty)}명중{times}";
                case ETrigger.WallHit:
                    return $"{who}적 성벽 명중{times}";
                case ETrigger.StatusApplied:
                    return $"{(isSelf ? "직접 " : isAll && !isFiltered ? string.Empty : who)}{status}{(times.Length > 0 ? times : " 부여")}";
                case ETrigger.Struck:
                    return $"{who}피격{times}";
                case ETrigger.Hurt:
                    return ability.IsAmountBased ? $"{who}체력 {every:0} 손실" : $"{who}체력 손실{times}";
                case ETrigger.Critical:
                    return $"{who}치명타{times}";
                case ETrigger.Blasted:
                    return $"{part}폭발{times}";
                case ETrigger.ThornsDealt:
                    return $"{who}가시 피해{times}";
                case ETrigger.Activated:
                    return $"{who}능력 발동{times}";
                case ETrigger.Healed:
                    return $"체력 회복{times}";
                case ETrigger.UnitSpawned:
                    return $"{units} 등장{times}";
                case ETrigger.UnitRevived:
                    return $"{units} 되살아남{times}";
                case ETrigger.Shielded:
                    return $"{army}보호막 {every:0} 획득";
                case ETrigger.Evaded:
                    return $"{who}회피{times}";
                case ETrigger.HpStep:
                    return $"{source}성벽 체력 {every * 10f:0}% 감소마다";
                case ETrigger.Leeched:
                    return ability.IsAmountBased ? $"흡혈 {every:0} 회복" : $"흡혈{times}";
                case ETrigger.Restored:
                    return ability.IsAmountBased ? $"{army}체력 {every:0} 회복" : $"{army}체력 회복{times}";
                case ETrigger.Drained:
                    return ability.IsAmountBased ? $"{army}효과로 체력 {every:0} 손실" : $"{army}효과로 체력 손실{times}";
                case ETrigger.UnitTick:
                    return $"{(isSelf ? "이곳 " : $"{part.TrimEnd()}의 ")}병사마다 {every:0.#}초마다";
                case ETrigger.UnitHalved:
                    return $"{units} 체력 절반 이하";
                case ETrigger.UnitHurt:
                    return $"{units} 피해 {every:0} 받음";
                case ETrigger.UnitsLost:
                    return $"{source}병사 {every * 10f:0}% 쓰러질 때마다";
                case ETrigger.SquadLost:
                    return $"{source}분대 전멸{times}";
                case ETrigger.DuelEnded:
                    return "대결 끝";
                case ETrigger.Charged:
                    return ability.IsForReinforced ? "돌격할 때, 지원군은 나올 때" : "돌격할 때";
                case ETrigger.Reinforced:
                    return "지원군이 나올 때";
                case ETrigger.SelfDestructed:
                    return $"{(isSelf ? string.Empty : $"{units} ")}적에게 부딪히면 자폭";
                case ETrigger.Clashed:
                    return $"{units} 첫 충돌";
                case ETrigger.AirKilled:
                    return $"적 공중군 처치{times}";
                case ETrigger.Killed:
                    return $"{who}적 처치{times}";
                case ETrigger.DiceRolled:
                    return $"우리 주사위{times}";
                default:
                    return $"{units} 사망{times}";
            }
        }

        /// <summary>대결마다 발동 횟수 제한을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>문구, 제한이 없으면 빈 글</returns>
        private static string Limit(TriggerAbility ability)
        {
            if (ability.MaxTimes == 0 || (ability.Trigger == ETrigger.Timer && ability.MaxTimes == 1)) return string.Empty;
            string who = ability.LimitBy switch
            {
                ECountBy.Part => "기물마다",
                ECountBy.Target => "적마다",
                ECountBy.Unit => "병사마다",
                _ => "최대",
            };
            return $" ({who} {ability.MaxTimes}번)";
        }

        #endregion

        #region 누구에게 무엇을 하는지

        /// <summary>판마다 쌓이는 효과면 문구 뒤에 지금 값을 붙인다.</summary>
        /// <param name="text">효과 문구</param>
        /// <param name="effect">효과</param>
        /// <param name="power">수치 배율</param>
        /// <param name="placed">능력을 가진 놓인 기물, 놓기 전이면 null</param>
        /// <returns>예: "공격력 +2% (판마다 누적, 지금 +6%)"</returns>
        private static string WithValue(string text, TriggerEffect effect, double power, PlacedPart placed)
        {
            string now = placed != null ? effect.DescribeValue(power, placed) : string.Empty;
            if (now.Length == 0) return text;
            return text.EndsWith(")") ? $"{text.Substring(0, text.Length - 1)}, 지금 {now})" : $"{text} (지금 {now})";
        }

        /// <summary>효과 하나를 누가 받는지까지 붙여 쓴다.</summary>
        /// <param name="ability">능력</param>
        /// <param name="effect">효과</param>
        /// <param name="owner">능력을 가진 기물, 모르면 null</param>
        /// <param name="power">수치 배율</param>
        /// <returns>예: "★ 포탑 공격력 +5%"</returns>
        private static string EffectText(TriggerAbility ability, TriggerEffect effect, PieceData owner, double power)
        {
            string target = IsForArmy(ability, effect) ? ARMY : effect.IsTargetShown ? TargetText(ability) : string.Empty;
            string attacker = effect.IsOpponentTargeted && (ability.Trigger == ETrigger.Struck || ability.Trigger == ETrigger.ThornsDealt) ? "공격자에게 " : string.Empty;
            return $"{target}{effect.CountText}{attacker}{effect.Short(power)}";
        }

        /// <summary>병사를 고르지 않아 우리 병사들이 나눠 받는 효과인지 확인한다.</summary>
        /// <param name="ability">능력</param>
        /// <param name="effect">효과</param>
        /// <returns>우리 병사들이 나눠 받는지</returns>
        private static bool IsForArmy(TriggerAbility ability, TriggerEffect effect)
        {
            return effect.IsArmyShared && !ability.IsUnitTargeted;
        }

        /// <summary>효과를 받는 기물을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>문구 뒤에 빈칸을 붙인 글, 자기 자신이면 빈 글</returns>
        private static string TargetText(TriggerAbility ability)
        {
            if (ability.IsUnitTargeted) return ability.UnitPick.Describe(ability.TargetArea == ENeighborArea.Self ? "이곳" : $"{EquipmentText.AreaName(ability.TargetArea)} 막사의");
            if (ability.IsSourceTargeted) return "그 기물 ";
            if (ability.TargetArea == ENeighborArea.Self) return string.Empty;
            return $"{EquipmentText.AreaName(ability.TargetArea)} {PartFilter.Describe(ability.TargetKinds, ability.TargetTags)}{(ability.IsSingleTarget ? " 하나" : string.Empty)} ";
        }

        /// <summary>능력이 범위가 아니라 발동시킨 기물에 걸리는지 확인한다 (그 기물이나 병사가 받음).</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>발동시킨 기물에 걸리는지</returns>
        public static bool TargetsTriggerPart(TriggerAbility ability)
        {
            return ability.IsSourceTargeted || ability.IsUnitTargeted;
        }

        #endregion
    }
}
