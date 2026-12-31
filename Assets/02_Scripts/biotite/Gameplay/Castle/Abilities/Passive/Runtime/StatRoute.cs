using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 기물에서 나온 스탯이 어디로 가는지 정한다: 기물 몸에 남는 것, 나머지는 포탑·병사
    public static class StatRoute
    {
        private static readonly HashSet<EStatType> PieceStats = new HashSet<EStatType>   // 포탑·병사로 가지 않고 기물 몸에 남는 스탯
        {
            EStatType.MaxHp, EStatType.Thorns, EStatType.BlastDamage, EStatType.Evasion,
            EStatType.SquadSize, EStatType.ActionSpeed, EStatType.DamageCap, EStatType.ChanceBonus, EStatType.CountCut, EStatType.DeathDouble,
            EStatType.DiceAdvantage, EStatType.DiceReroll, EStatType.ReflectChance, EStatType.ShieldThorns, EStatType.Piercing, EStatType.HoldsFire, EStatType.SquadRate,
            EStatType.BurnStacks, EStatType.HealPower, EStatType.AbilityRepeat,
        };

        /// <summary>포탑·병사로 가지 않고 기물 몸에 남는 스탯인지 확인한다 (가시·회피·부대 인원 등).</summary>
        /// <param name="type">스탯</param>
        /// <returns>기물에 남는지</returns>
        public static bool StaysOnPiece(EStatType type)
        {
            return PieceStats.Contains(type);
        }

        /// <summary>막사에 쌓인 강화가 병사에게 가는지 확인한다 (최대 체력은 병사 체력이 된다).</summary>
        /// <param name="type">스탯</param>
        /// <returns>병사에게 가는지</returns>
        public static bool BoostReachesUnit(EStatType type)
        {
            return !StaysOnPiece(type) || type == EStatType.MaxHp;
        }
    }
}
