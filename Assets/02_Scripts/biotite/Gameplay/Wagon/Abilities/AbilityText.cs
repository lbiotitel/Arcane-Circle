using System.Collections.Generic;

namespace WagonSystem
{
    // 기물 능력을 "언제 누구에게 무엇을" 한 줄 문구로 바꾼다
    public static class AbilityText
    {
        /// <summary>능력 한 줄을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="level">기물 레벨</param>
        /// <returns>예: "우리 병사 10명이 죽을 때마다 주변 8칸 포탑 공격력 +5%"</returns>
        public static string Line(PieceAbility ability, int level)
        {
            return $"{Condition(ability, level)}: {ShortEffect(ability, level)}";
        }

        /// <summary>언제 발동하는지만 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="level">기물 레벨</param>
        /// <returns>예: "우리 병사 10명이 죽을 때마다"</returns>
        public static string Condition(PieceAbility ability, int level)
        {
            return TriggerText(ability, ability.GetEvery(level));
        }

        /// <summary>누구에게 무엇을 하는지만 쓴다 (상태이상은 이름만 쓰고 설명은 따로 보여 준다).</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="level">기물 레벨</param>
        /// <returns>예: "주변 8칸 포탑 공격력 +5%"</returns>
        public static string ShortEffect(PieceAbility ability, int level)
        {
            List<string> lines = new List<string>();
            foreach (AbilityEffect effect in ability.Effects) if (effect != null) lines.Add(EffectText(ability, effect, 1d + 0.5d * (level - 1)));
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
        /// <param name="scale">레벨 배율</param>
        /// <returns>문구</returns>
        private static string EffectText(PieceAbility ability, AbilityEffect effect, double scale)
        {
            if (effect is StatusEffect status) return $"{effect.CountText}{(status.HitsTarget && (ability.Trigger == ETrigger.Struck || ability.Trigger == ETrigger.ThornsDealt) ? "공격자에게 " : string.Empty)}{status.Short()}";
            bool hitsParts = effect is ActivateEffect || effect is BoostEffect || effect is HealthEffect || effect is ShieldEffect || effect is InvincibleEffect || effect is SquadGrowEffect
                || effect is HastenEffect || effect is CritShotsEffect || effect is DiceEffect || effect is SacrificeEffect || effect is ReplayEffect;
            return $"{(hitsParts ? TargetText(ability) : string.Empty)}{effect.Line(scale)}";
        }

        /// <summary>대결마다 발동 횟수 제한을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>문구, 제한이 없으면 빈 글</returns>
        private static string Limit(PieceAbility ability)
        {
            if (ability.MaxTimes == 0) return string.Empty;
            return $" ({(ability.TimesPerPart ? "기물마다" : "대결마다")} {ability.MaxTimes}번)";
        }

        /// <summary>언제 발동하는지 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <param name="every">몇 번째 사건마다인지</param>
        /// <returns>문구</returns>
        private static string TriggerText(PieceAbility ability, float every)
        {
            string hp = ability.Condition.DescribeHp();
            if (hp.Length > 0) return hp;
            bool many = every > 1f;
            string kinds = PartFilter.Describe(ability.TriggerKinds, ability.TriggerTags);
            string subject = WithParticle(kinds, "이", "가");
            string source = ability.TriggerSide switch
            {
                ETriggerSide.Enemy => "적",
                ETriggerSide.Both => "어느 편이든",
                _ => ability.TriggerArea == ENeighborArea.All ? "우리" : EquipmentText.AreaName(ability.TriggerArea),
            };
            bool self = ability.TriggerSide == ETriggerSide.Ours && ability.TriggerArea == ENeighborArea.Self;
            string who = self ? string.Empty : $"{source} {subject} ";
            string times = many ? $"{every:0}번 " : string.Empty;
            string status = ability.FiltersStatus ? StatusStyle.GetName(ability.TriggerStatus) : string.Empty;
            string afflicted = ability.FiltersStatus ? $"{status}에 걸린 적을 " : string.Empty;
            switch (ability.Trigger)
            {
                case ETrigger.DuelStart:
                    return "대결 시작 시";
                case ETrigger.Timer:
                    return ability.MaxTimes == 1 ? $"대결 시작 {every:0.#}초 후" : $"{every:0.#}초마다";
                case ETrigger.Fired:
                    if (self) return many ? $"{every:0}번째 공격마다" : "공격할 때마다";
                    return $"{who}{times}공격할 때마다";
                case ETrigger.Broken:
                    return self ? "부서질 때" : $"{source} {(many ? $"{kinds} {every:0}개가" : subject)} {(ability.MaxTimes == 1 ? "부서지면" : "부서질 때마다")}";
                case ETrigger.Hit:
                    if (ability.FiltersStatus) return $"{who}{afflicted}{times}맞힐 때마다";
                    if (self) return many ? $"{every:0}번째 명중마다" : "맞힌 적에게";
                    return $"{who}{(many ? $"{times}맞힐 때마다" : "맞힌 적에게")}";
                case ETrigger.StatusApplied:
                    return $"{who}{(ability.FiltersStatus ? WithParticle(status, "을", "를") : "상태이상을")} {times}걸 때마다";
                case ETrigger.Struck:
                    return $"{who}{times}맞을 때마다";
                case ETrigger.Hurt:
                    return $"{who}{times}체력을 잃을 때마다";
                case ETrigger.Critical:
                    return self ? $"치명타가 {times}날 때마다" : $"{source} {(ability.TriggerKinds.Count > 0 ? $"{kinds} " : string.Empty)}치명타 {(many ? $"{every:0}번" : "한 번")}마다";
                case ETrigger.Blasted:
                    return $"{source} {WithParticle(kinds, "이", "가")} {times}터질 때마다";
                case ETrigger.Destroyed:
                    return $"{who}적 기물을 {times}부술 때마다";
                case ETrigger.ThornsDealt:
                    return $"{who}가시로 피해를 {times}줄 때마다";
                case ETrigger.Activated:
                    return $"{who}능력을 {times}발동할 때마다";
                case ETrigger.Healed:
                    return "체력 회복 효과가 발동할 때마다";
                case ETrigger.SquadOut:
                    return $"{(self ? string.Empty : $"{source} {(ability.TriggerKinds.Count > 0 ? $"{kinds}의 " : string.Empty)}")}부대가 {times}나올 때마다";
                case ETrigger.UnitSpawned:
                    return $"{(self ? "이곳의" : source)} 병사{(many ? $" {every:0}명이" : "가")} 나올 때마다";
                case ETrigger.ChampionWon:
                    return "우리 투사가 이기면";
                case ETrigger.EnergySpent:
                    return ability.MaxTimes == 1 ? $"행동력을 {every:0} 쓰면" : $"행동력을 {every:0} 쓸 때마다";
                case ETrigger.EnergyFull:
                    return $"행동력이 가득 찬 채 {every:0.#}초가 지나면";
                case ETrigger.Shielded:
                    return $"{(self ? "자기가" : $"{source} {subject}")} 보호막을 {every:0} 얻을 때마다";
                case ETrigger.DamageShared:
                    return $"대신 받은 피해 {every:0}마다";
                default:
                    return $"{(self ? "이곳의" : source)} {(ability.FiltersStatus ? $"{status}에 걸린 " : string.Empty)}병사{(many ? $" {every:0}명이" : "가")} 죽을 때마다";
            }
        }

        /// <summary>효과를 받는 기물을 쓴다.</summary>
        /// <param name="ability">기물 능력</param>
        /// <returns>문구 뒤에 빈칸을 붙인 글, 자기 자신이면 빈 글</returns>
        private static string TargetText(PieceAbility ability)
        {
            if (ability.TargetArea == ENeighborArea.Self) return string.Empty;
            return $"{EquipmentText.AreaName(ability.TargetArea)} {PartFilter.Describe(ability.TargetKinds, ability.TargetTags)}{(ability.TargetsOne ? " 하나" : string.Empty)} ";
        }
    }
}
