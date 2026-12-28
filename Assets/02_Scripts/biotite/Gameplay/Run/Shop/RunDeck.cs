using Items;
using System.Collections.Generic;
using WagonSystem;

namespace RunSystem
{
    // 이번 판 덱, 시작 기물의 짝과 무작위로 고른 기물을 100개 담고 판마다의 등급 확률로 기물을 뽑는다 (같은 등급이면 모두 같은 확률)
    public class RunDeck
    {
        private static readonly EItemGrade[] Grades = { EItemGrade.Normal, EItemGrade.Rare, EItemGrade.Unique, EItemGrade.Legend, EItemGrade.Mythic };   // 상점에 나오는 등급
        private static readonly int[] GradeCounts = { 30, 30, 20, 13, 7 };   // 한 판에 나올 등급별 기물 수
        private const int FUSION_BUNDLES = 8;   // 재료가 함께 나오게 먼저 고를 합체 수
        private const double FACTION_SHARE = 0.65d;   // 진열 한 칸이 고른 종족 기물일 확률, 나머지는 공용

        private readonly IReadOnlyList<WagonPartData> allPieces;   // 공용·종족 기물 전체
        private readonly RunMapData map;   // 판마다의 등급 확률
        private readonly List<WagonPartData> pieces = new List<WagonPartData>();
        private readonly System.Random random = new System.Random();
        private EFaction faction = EFaction.Common;   // 이번 판에 고른 종족

        public IReadOnlyList<WagonPartData> Pieces => pieces;

        /// <summary>전체 기물을 받는다.</summary>
        /// <param name="allPieces">공용·종족 기물 전체</param>
        /// <param name="map">등급 확률과 합체 목록을 가진 판 규칙</param>
        public RunDeck(IReadOnlyList<WagonPartData> allPieces, RunMapData map)
        {
            this.map = map;
            this.allPieces = allPieces;
        }

        /// <summary>이번 판에 나올 기물을 등급마다 정해진 수만큼 고르고 그 종족의 시작 기물을 돌려준다.</summary>
        /// <param name="faction">고른 종족</param>
        /// <returns>시작 기물 (첫째가 타워)</returns>
        public IReadOnlyList<WagonPartData> Begin(FactionData faction)
        {
            pieces.Clear();
            this.faction = faction.Faction;
            List<WagonPartData> pool = new List<WagonPartData>();
            foreach (WagonPartData piece in allPieces) if (!piece.IsShopExcluded && (piece.Faction == EFaction.Common || piece.Faction == this.faction)) pool.Add(piece);
            PickPool(pool, faction.Starters);
            return faction.Starters;
        }

        /// <summary>등급마다 정해진 수만큼 무작위로 고른다, 시작 기물은 꼭 넣고 합체 재료는 짝이 함께 나오도록 묶음으로 먼저 고른다.</summary>
        /// <param name="pool">상점에 나올 수 있는 기물 전체</param>
        /// <param name="starters">시작 기물</param>
        private void PickPool(List<WagonPartData> pool, IReadOnlyList<WagonPartData> starters)
        {
            int[] left = (int[])GradeCounts.Clone();
            foreach (WagonPartData piece in starters) if (pool.Contains(piece)) TryPick(piece, left);
            List<FusionRecipe> recipes = new List<FusionRecipe>(map.Fusions);
            Shuffle(recipes);
            int bundles = 0;
            foreach (FusionRecipe recipe in recipes)
            {
                if (bundles >= FUSION_BUNDLES) break;
                bool all = true;
                foreach (WagonPartData material in recipe.Materials) all &= pool.Contains(material);
                if (!all) continue;
                foreach (WagonPartData material in recipe.Materials) all &= TryPick(material, left);
                if (all) bundles++;
            }
            Shuffle(pool);
            foreach (WagonPartData piece in pool) TryPick(piece, left);
        }

        /// <summary>그 등급에 자리가 남았으면 기물을 넣는다.</summary>
        /// <param name="piece">기물</param>
        /// <param name="left">등급마다 남은 자리</param>
        /// <returns>들어 있는지</returns>
        private bool TryPick(WagonPartData piece, int[] left)
        {
            if (pieces.Contains(piece)) return true;
            int grade = System.Array.IndexOf(Grades, piece.Grade);
            if (grade < 0 || left[grade] == 0) return false;
            left[grade]--;
            pieces.Add(piece);
            return true;
        }

        /// <summary>목록을 무작위로 섞는다.</summary>
        /// <param name="items">섞을 목록</param>
        private void Shuffle<T>(List<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (items[i], items[other]) = (items[other], items[i]);
            }
        }

        /// <summary>그 등급의 기물을 무작위로 뽑는다.</summary>
        /// <param name="grade">등급</param>
        /// <returns>뽑은 기물, 없으면 null</returns>
        public WagonPartData DrawOf(EItemGrade grade)
        {
            List<WagonPartData> candidates = pieces.FindAll(piece => piece.Grade == grade);
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
        }

        /// <summary>종족 65%·공용 35%로 쪽을 정하고, 그 판의 확률로 등급을 정해 기물 하나를 뽑는다 (기물은 줄지 않는다).</summary>
        /// <param name="round">판 번호</param>
        /// <returns>뽑은 기물, 그 등급 기물이 없으면 null</returns>
        public WagonPartData Draw(int round)
        {
            EItemGrade grade = DrawGrade(round);
            bool own = random.NextDouble() < FACTION_SHARE;
            List<WagonPartData> candidates = pieces.FindAll(piece => piece.Grade == grade && (piece.Faction != EFaction.Common) == own);
            if (candidates.Count == 0) candidates = pieces.FindAll(piece => piece.Grade == grade);   // 그 쪽에 그 등급이 없으면 다른 쪽에서
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
        }

        /// <summary>이번 덱에 없는 것까지 모든 판자 중에서 그 판의 등급 확률대로 하나를 뽑는다.</summary>
        /// <param name="round">판 번호</param>
        /// <returns>뽑은 판자, 나올 수 있는 판자가 없으면 null</returns>
        public WagonPartData DrawPlank(int round)
        {
            double total = 0d;
            WagonPartData picked = null;
            foreach (WagonPartData piece in allPieces)
            {
                if (!piece.IsPlank || piece.IsShopExcluded) continue;
                double chance = map.GradeChance(round, piece.Grade);
                total += chance;
                if (random.NextDouble() * total < chance) picked = piece;
            }
            return picked;
        }

        /// <summary>진열 기물 하나를 할인할지 그 판의 확률로 정한다.</summary>
        /// <param name="round">판 번호</param>
        /// <returns>할인할지</returns>
        public bool RollDiscount(int round)
        {
            return random.NextDouble() < map.DiscountChance(round);
        }

        /// <summary>그 판의 확률로 등급을 정한다.</summary>
        /// <param name="round">판 번호</param>
        /// <returns>등급</returns>
        private EItemGrade DrawGrade(int round)
        {
            double total = 0d;
            foreach (EItemGrade grade in Grades) total += map.GradeChance(round, grade);
            double roll = random.NextDouble() * total;
            foreach (EItemGrade grade in Grades)
            {
                roll -= map.GradeChance(round, grade);
                if (roll < 0d) return grade;
            }
            return EItemGrade.Normal;
        }
    }
}
