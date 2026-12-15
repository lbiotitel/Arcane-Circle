namespace WagonSystem
{
    // 카드 능력을 "언제 누구에게 무엇을" 한 줄 문구로 바꾼다
    public static class AbilityText
    {
        /// <summary>능력 한 줄을 쓴다.</summary>
        /// <param name="ability">카드 능력</param>
        /// <param name="level">부품 레벨</param>
        /// <returns>예: "우리 병사 10명이 죽을 때마다 주변 8칸 포탑 공격력 +5%"</returns>
        public static string Line(CardAbility ability, int level)
        {
            if (ability.Effect == null) return "효과 없음";
            return $"{Condition(ability, level)} {TargetText(ability)}{ability.Effect.Describe(1d + 0.5d * (level - 1))}{Limit(ability)}";
        }

        /// <summary>언제 발동하는지만 쓴다.</summary>
        /// <param name="ability">카드 능력</param>
        /// <param name="level">부품 레벨</param>
        /// <returns>예: "우리 병사 10명이 죽을 때마다"</returns>
        public static string Condition(CardAbility ability, int level)
        {
            return TriggerText(ability, ability.GetEvery(level));
        }

        /// <summary>누구에게 무엇을 하는지만 쓴다 (상태이상은 이름만 쓰고 설명은 따로 보여 준다).</summary>
        /// <param name="ability">카드 능력</param>
        /// <param name="level">부품 레벨</param>
        /// <returns>예: "주변 8칸 포탑 공격력 +5%"</returns>
        public static string ShortEffect(CardAbility ability, int level)
        {
            if (ability.Effect == null) return "효과 없음";
            string effect = ability.Effect is StatusEffect status ? $"{WithParticle(status.Name, "을", "를")} 건다" : ability.Effect.Describe(1d + 0.5d * (level - 1));
            return $"{TargetText(ability)}{effect}{Limit(ability)}";
        }

        /// <summary>대결마다 발동 횟수 제한을 쓴다.</summary>
        /// <param name="ability">카드 능력</param>
        /// <returns>문구, 제한이 없으면 빈 글</returns>
        private static string Limit(CardAbility ability)
        {
            return ability.MaxTimes > 0 ? $" (대결마다 {ability.MaxTimes}번)" : string.Empty;
        }

        /// <summary>받침에 맞는 조사를 붙인다.</summary>
        /// <param name="word">한글로 끝나는 낱말</param>
        /// <param name="closed">받침이 있을 때 조사</param>
        /// <param name="open">받침이 없을 때 조사</param>
        /// <returns>조사를 붙인 글</returns>
        private static string WithParticle(string word, string closed, string open)
        {
            return word + ((word[word.Length - 1] - '가') % 28 > 0 ? closed : open);
        }

        /// <summary>언제 발동하는지 쓴다.</summary>
        /// <param name="ability">카드 능력</param>
        /// <param name="every">몇 번째 사건마다인지</param>
        /// <returns>문구</returns>
        private static string TriggerText(CardAbility ability, int every)
        {
            string kinds = ability.TriggerKinds.Count == 0 ? "부품" : EquipmentText.KindNames(ability.TriggerKinds);
            string subject = WithParticle(kinds, "이", "가");
            string source = ability.TriggerSide switch
            {
                ETriggerSide.Enemy => "적",
                ETriggerSide.Both => "어느 편이든",
                _ => ability.TriggerArea == ENeighborArea.All ? "우리" : EquipmentText.AreaName(ability.TriggerArea),
            };
            bool self = ability.TriggerSide == ETriggerSide.Ours && ability.TriggerArea == ENeighborArea.Self;
            switch (ability.Trigger)
            {
                case ETrigger.DuelStart:
                    return "대결 시작 시";
                case ETrigger.Fired:
                    if (self) return every > 1 ? $"{every}번째 공격마다" : "공격할 때마다";
                    return $"{source} {subject} {(every > 1 ? $"{every}번 " : string.Empty)}공격할 때마다";
                case ETrigger.Broken:
                    return self ? "부서질 때" : $"{source} {(every > 1 ? $"{kinds} {every}개가" : subject)} {(ability.MaxTimes == 1 ? "부서지면" : "부서질 때마다")}";
                case ETrigger.Hit:
                    if (self) return every > 1 ? $"{every}번째 명중마다" : "맞힌 적에게";
                    return $"{source} {subject} {(every > 1 ? $"{every}번 맞힐 때마다" : "맞힌 적에게")}";
                case ETrigger.StatusApplied:
                    return $"{(self ? string.Empty : $"{source} {subject} ")}상태이상을 {(every > 1 ? $"{every}번 " : string.Empty)}걸 때마다";
                default:
                    return $"{(self ? "이곳의" : source)} 병사{(every > 1 ? $" {every}명이" : "가")} 죽을 때마다";
            }
        }

        /// <summary>효과를 받는 부품을 쓴다.</summary>
        /// <param name="ability">카드 능력</param>
        /// <returns>문구 뒤에 빈칸을 붙인 글, 자기 자신이면 빈 글</returns>
        private static string TargetText(CardAbility ability)
        {
            if (ability.TargetArea == ENeighborArea.Self) return string.Empty;
            string kinds = ability.TargetKinds.Count == 0 ? "부품" : EquipmentText.KindNames(ability.TargetKinds);
            return $"{EquipmentText.AreaName(ability.TargetArea)} {kinds} ";
        }
    }
}
