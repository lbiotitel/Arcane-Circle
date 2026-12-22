using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 기물에서 나온 스탯이 어디로 가는지 정한다: 기물 몸에 남는 것, 늘 마차로 가는 행동력, 나머지는 포탑·병사나 마차
    public static class StatRoute
    {
        private static readonly HashSet<EStatType> PieceStats = new HashSet<EStatType>   // 마차·포탑·병사로 가지 않고 기물 몸에 남는 스탯
        {
            EStatType.MaxHp, EStatType.Thorns, EStatType.BlastDamage, EStatType.Evasion,
            EStatType.SquadSize, EStatType.SpawnHaste, EStatType.DamageCap, EStatType.ChanceBonus, EStatType.CountCut, EStatType.DeathDouble,
            EStatType.DiceAdvantage, EStatType.DiceReroll, EStatType.ReflectChance, EStatType.ShieldThorns, EStatType.Piercing, EStatType.HoldsFire, EStatType.SpawnsBehind,
            EStatType.BurnStacks, EStatType.HealPower, EStatType.AbilityRepeat,
        };

        /// <summary>마차·포탑·병사로 가지 않고 기물 몸에 남는 스탯인지 확인한다 (가시·회피·부대 인원 등).</summary>
        /// <param name="type">스탯</param>
        /// <returns>기물에 남는지</returns>
        public static bool StaysOnPiece(EStatType type)
        {
            return PieceStats.Contains(type);
        }

        /// <summary>기물 자기 스탯이 마차에 쌓이는지 확인한다 (포탑·막사는 행동력만, 나머지는 몸에 남는 것을 뺀 전부와 최대 체력).</summary>
        /// <param name="piece">기물</param>
        /// <param name="type">스탯</param>
        /// <returns>마차에 쌓이는지</returns>
        public static bool OwnStatReachesWagon(WagonPartData piece, EStatType type)
        {
            if (IsFighter(piece)) return IsEnergy(type);
            return !StaysOnPiece(type) || type == EStatType.MaxHp;
        }

        /// <summary>패시브·강화로 받은 스탯이 마차에 쌓이는지 확인한다 (행동력은 늘, 그 밖은 포탑·막사·타워가 아닌 기물이 받은 것만).</summary>
        /// <param name="piece">받은 기물</param>
        /// <param name="type">스탯</param>
        /// <returns>마차에 쌓이는지</returns>
        public static bool ReceivedStatReachesWagon(WagonPartData piece, EStatType type)
        {
            if (IsEnergy(type)) return true;
            return !IsFighter(piece) && !piece.IsTower && !StaysOnPiece(type);
        }

        /// <summary>포탑 공격에 쓰이는 스탯인지 확인한다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>포탑에 쓰이는지</returns>
        public static bool ReachesTurret(EStatType type)
        {
            return !StaysOnPiece(type);
        }

        /// <summary>막사에 쌓인 강화가 병사에게 가는지 확인한다 (최대 체력은 병사 체력이 된다).</summary>
        /// <param name="type">스탯</param>
        /// <returns>병사에게 가는지</returns>
        public static bool BoostReachesUnit(EStatType type)
        {
            return !StaysOnPiece(type) || type == EStatType.MaxHp;
        }

        /// <summary>어느 기물이 줘도 마차에 쌓이는 행동력 스탯인지 확인한다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>행동력 스탯인지</returns>
        private static bool IsEnergy(EStatType type)
        {
            return type == EStatType.MaxEnergy || type == EStatType.EnergyRegen;
        }

        /// <summary>스탯을 자기 공격이나 병사에 쓰는 포탑·막사인지 확인한다 (타워 제외).</summary>
        /// <param name="piece">기물</param>
        /// <returns>직접 싸우는 기물인지</returns>
        private static bool IsFighter(WagonPartData piece)
        {
            return !piece.IsTower && piece.Kind is EWagonPartKind.Turret or EWagonPartKind.Barracks;
        }
    }
}
