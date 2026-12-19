using System.Collections.Generic;

namespace WagonSystem
{
    // 기물 능력을 "언제 누구에게 무엇을" 한 줄 문구로 바꾼다
    public static class AbilityText
    {
        private const string SOURCE_OBJECT = "그 기물을 ";   // 받는 쪽에서는 빼는 대상 글
        /// <summary>능력 한 줄을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="owner">능력을 가진 기물, 모르면 null</param>
        /// <returns>예: "병사 사망 ×10: 주변 8칸 포탑 공격력 +5%"</returns>
        public static string Line(PieceAbility ability, WagonPartData owner = null)
        {
            return $"{Condition(ability)}: {ShortEffect(ability, owner)}";
        }

        /// <summary>언제 발동하는지만 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>예: "병사 사망 ×10"</returns>
        public static string Condition(PieceAbility ability)
        {
            return TriggerText(ability, ability.Every);
        }

        /// <summary>누구에게 무엇을 하는지만 쓴다 (상태이상은 이름만 쓰고 설명은 따로 보여 준다).</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="owner">능력을 가진 기물, 모르면 null</param>
        /// <returns>예: "주변 8칸 포탑 공격력 +5%"</returns>
        public static string ShortEffect(PieceAbility ability, WagonPartData owner = null)
        {
            List<string> lines = new List<string>();
            foreach (AbilityEffect effect in ability.Effects) if (effect != null) lines.Add(EffectText(ability, effect, 1d, owner));
            if (lines.Count == 0) return "효과 없음";
            string wait = ability.Delay > 0f ? $"{ability.Delay:0.#}초 뒤 " : string.Empty;
            return $"{ability.Condition.Describe()}{wait}{string.Join(", ", lines)}{Limit(ability)}";
        }

        /// <summary>받침에 맞는 조사를 붙인다.</summary>
        /// <param name="word">한글로 끝나는 낱말</param>
        /// <param name="closed">받침이 있을 때 조사</param>
        /// <param name="open">받침이 없을 때 조사</param>
        /// <returns>조사를 붙인 글</returns>
        public static string WithParticle(string word, string closed, string open)
        {
            return word + ((word[word.Length - 1] - '가') % 28 > 0 ? closed : open);
        }

        /// <summary>효과 하나를 쓰고, 기물에 주는 효과면 누구에게인지 앞에 붙인다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="effect">효과</param>
        /// <param name="scale">수치 배율</param>
        /// <param name="owner">능력을 가진 기물, 모르면 null</param>
        /// <returns>문구</returns>
        private static string EffectText(PieceAbility ability, AbilityEffect effect, double scale, WagonPartData owner)
        {
            if (ability.IsAction) return "부대 출전";
            if (effect is ActivateEffect && ability.TargetArea == ENeighborArea.Self && !ability.TargetsSource && owner is BarracksPieceData { CallsSquads: true }) return effect.Line(scale).Replace("즉시 발동", "부대 즉시 출전");   // 막사가 자기에게 걸면 부대를 부른다
            if (effect is StatusEffect status) return $"{effect.CountText}{(status.HitsTarget && (ability.Trigger == ETrigger.Struck || ability.Trigger == ETrigger.ThornsDealt) ? "공격자에게 " : string.Empty)}{status.Short()}";
            return $"{(HitsParts(effect) ? TargetText(ability) : string.Empty)}{effect.Line(scale)}";
        }

        /// <summary>받는 기물 쪽에서 보는 능력 한 줄을 쓴다 (기물에 거는 효과만, 대상은 뺀다).</summary>
        /// <param name="ability">다른 기물의 능력</param>
        /// <returns>예: "부대 출전: 체력 3% 회복", 기물에 거는 효과가 없으면 빈 글</returns>
        public static string ReceivedLine(PieceAbility ability)
        {
            List<string> lines = new List<string>();
            foreach (AbilityEffect effect in ability.Effects) if (effect != null && (HitsParts(effect) || effect is ReviveEffect)) lines.Add(effect.Line(1d).Replace(SOURCE_OBJECT, string.Empty));
            if (lines.Count == 0) return string.Empty;
            return $"{Condition(ability)}: {ability.Condition.Describe()}{string.Join(", ", lines)}{Limit(ability)}";
        }

        /// <summary>능력이 범위가 아니라 발동시킨 기물에 걸리는지 확인한다 (그 기물 대상이거나 되살림).</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>발동시킨 기물에 걸리는지</returns>
        public static bool TargetsTriggerPart(PieceAbility ability)
        {
            if (ability.TargetsSource) return true;
            foreach (AbilityEffect effect in ability.Effects) if (effect is ReviveEffect) return true;
            return false;
        }

        /// <summary>효과가 적이 아니라 우리 기물에 걸리는지 확인한다.</summary>
        /// <param name="effect">효과</param>
        /// <returns>기물에 걸리는지</returns>
        private static bool HitsParts(AbilityEffect effect)
        {
            return effect is ActivateEffect || effect is BoostEffect || effect is HealthEffect || effect is ShieldEffect || effect is InvincibleEffect || effect is SquadGrowEffect
                || effect is HastenEffect || effect is CritShotsEffect || effect is DiceEffect || effect is SacrificeEffect || effect is SacrificeSummonEffect || effect is ReplayEffect;
        }

        /// <summary>대결마다 발동 횟수 제한을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>문구, 제한이 없으면 빈 글</returns>
        private static string Limit(PieceAbility ability)
        {
            if (ability.MaxTimes == 0 || (ability.Trigger == ETrigger.Timer && ability.MaxTimes == 1)) return string.Empty;
            return $" ({(ability.TimesPerPart ? "기물마다" : "최대")} {ability.MaxTimes}번)";
        }

        /// <summary>언제 발동하는지 "무엇 ×몇 번"으로 짧게 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="every">몇 번째 사건마다인지</param>
        /// <returns>문구</returns>
        private static string TriggerText(PieceAbility ability, float every)
        {
            string hp = ability.Condition.DescribeHp();
            if (hp.Length > 0) return hp;
            string times = every > 1f ? $" ×{every:0}" : string.Empty;
            bool ours = ability.TriggerSide == ETriggerSide.Ours;
            bool self = ours && ability.TriggerArea == ENeighborArea.Self;
            bool all = ours && ability.TriggerArea == ENeighborArea.All;
            bool filtered = ability.TriggerKinds.Count > 0 || ability.TriggerTags.Count > 0;
            string source = ability.TriggerSide switch
            {
                ETriggerSide.Enemy => "적 ",
                ETriggerSide.Both => "양쪽 ",
                _ => self || all ? string.Empty : $"{EquipmentText.AreaName(ability.TriggerArea)} ",
            };
            string part = $"{(all && !filtered ? "우리 " : source)}{PartFilter.Describe(ability.TriggerKinds, ability.TriggerTags)} ";
            string who = self ? string.Empty : part;
            string units = $"{(self ? "이곳 " : source)}{(ability.FiltersStatus ? $"{StatusStyle.GetName(ability.TriggerStatus)} 걸린 " : string.Empty)}병사";
            string status = ability.FiltersStatus ? StatusStyle.GetName(ability.TriggerStatus) : "상태이상";
            switch (ability.Trigger)
            {
                case ETrigger.DuelStart:
                    return "대결 시작";
                case ETrigger.Timer:
                    return ability.MaxTimes == 1 ? $"{every:0.#}초 후" : $"{every:0.#}초마다";
                case ETrigger.Fired:
                    return $"{who}공격{times}";
                case ETrigger.Broken:
                    return $"{(ability.FiltersStatus ? $"{status} 걸린 " : string.Empty)}{who}파괴{times}";
                case ETrigger.Hit:
                    return $"{who}{(ability.FiltersStatus ? $"{status} 걸린 적 " : string.Empty)}명중{times}";
                case ETrigger.StatusApplied:
                    return $"{(self ? "직접 " : all && !filtered ? string.Empty : who)}{status}{(times.Length > 0 ? times : " 부여")}";
                case ETrigger.Struck:
                    return $"{who}피격{times}";
                case ETrigger.Hurt:
                    return ability.CountsAmount ? $"{who}체력 {every:0} 손실" : $"{who}체력 손실{times}";
                case ETrigger.Critical:
                    return $"{who}치명타{times}";
                case ETrigger.Blasted:
                    return $"{part}폭발{times}";
                case ETrigger.Destroyed:
                    return $"{(all && !filtered ? string.Empty : who)}적 기물 파괴{times}";
                case ETrigger.ThornsDealt:
                    return $"{who}가시 피해{times}";
                case ETrigger.Activated:
                    return $"{who}능력 발동{times}";
                case ETrigger.Healed:
                    return $"체력 회복{times}";
                case ETrigger.SquadOut:
                    return $"{(self ? string.Empty : filtered ? part : source)}부대 출전{times}";
                case ETrigger.UnitSpawned:
                    return $"{units} 등장{times}";
                case ETrigger.ChampionWon:
                    return "투사 승리";
                case ETrigger.EnergySpent:
                    return $"행동력 {every:0} 소모";
                case ETrigger.EnergyFull:
                    return $"행동력 가득 {every:0.#}초";
                case ETrigger.Shielded:
                    return $"{who}보호막 {every:0} 획득";
                case ETrigger.DamageShared:
                    return $"대신 받은 피해 {every:0}";
                case ETrigger.Evaded:
                    return $"{who}회피{times}";
                case ETrigger.Revived:
                    return $"{who}되살아남{times}";
                case ETrigger.Leeched:
                    return ability.CountsAmount ? $"흡혈 {every:0} 회복" : $"흡혈{times}";
                case ETrigger.Restored:
                    return ability.CountsAmount ? $"{who}체력 {every:0} 회복" : $"{who}체력 회복{times}";
                case ETrigger.Drained:
                    return ability.CountsAmount ? $"{who}효과로 체력 {every:0} 손실" : $"{who}효과로 체력 손실{times}";
                case ETrigger.AirKilled:
                    return $"적 공중군 처치{times}";
                case ETrigger.DiceRolled:
                    return $"우리 주사위{times}";
                default:
                    return $"{units} 사망{times}";
            }
        }

        /// <summary>효과를 받는 기물을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>문구 뒤에 빈칸을 붙인 글, 자기 자신이면 빈 글</returns>
        private static string TargetText(PieceAbility ability)
        {
            if (ability.TargetsSource) return "그 기물 ";
            if (ability.TargetArea == ENeighborArea.Self) return string.Empty;
            return $"{EquipmentText.AreaName(ability.TargetArea)} {PartFilter.Describe(ability.TargetKinds, ability.TargetTags)}{(ability.TargetsOne ? " 하나" : string.Empty)} ";
        }
    }
}
