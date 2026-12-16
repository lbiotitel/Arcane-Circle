using Items;
using System.Collections.Generic;
using WagonSystem;

namespace RunSystem
{
    // 이번 판 덱, 자기 종족의 성과 무작위로 고른 기물 100개를 담고 판마다의 등급 확률로 기물을 뽑는다 (같은 등급이면 모두 같은 확률)
    public class RunDeck
    {
        private const int START_RANDOM_PIECES = 2;   // 시작 패에서 성 말고 무작위로 주는 기물 수

        private static readonly EItemGrade[] Grades = { EItemGrade.Normal, EItemGrade.Rare, EItemGrade.Unique, EItemGrade.Legend, EItemGrade.Mythic };   // 상점에 나오는 등급
        private static readonly int[] GradeCounts = { 30, 30, 20, 13, 7 };   // 한 판에 나올 등급별 기물 수
        private const int FUSION_BUNDLES = 8;   // 재료가 함께 나오게 먼저 고를 합체 수

        private readonly IReadOnlyList<WagonPartData> allPieces;   // 공용·종족 기물 전체
        private readonly RunMapData map;   // 판마다의 등급 확률
        private readonly List<WagonPartData> pieces = new List<WagonPartData>();
        private readonly System.Random random = new System.Random();

        public IReadOnlyList<WagonPartData> Pieces => pieces;

        /// <summary>전체 기물을 받는다.</summary>
        /// <param name="allPieces">공용·종족 기물 전체</param>
        /// <param name="map">등급 확률과 합체 목록을 가진 판 규칙</param>
        public RunDeck(IReadOnlyList<WagonPartData> allPieces, RunMapData map)
        {
            this.map = map;
            this.allPieces = allPieces;
        }

        /// <summary>이번 판에 나올 기물을 등급마다 정해진 수만큼 고르고 시작 패(그 종족 성 1개와 무작위 기물)를 돌려준다.</summary>
        /// <param name="faction">고른 종족</param>
        /// <returns>시작 패</returns>
        public List<WagonPartData> Begin(FactionData faction)
        {
            pieces.Clear();
            List<WagonPartData> pool = new List<WagonPartData>();
            List<WagonPartData> hand = new List<WagonPartData>();
            foreach (WagonPartData piece in allPieces)
            {
                if (piece.Kind != EWagonPartKind.Castle)
                {
                    if (!piece.NotSold) pool.Add(piece);
                }
                else if (piece.Faction == faction.Faction) hand.Add(piece);
            }
            PickPool(pool);
            List<WagonPartData> others = pieces.FindAll(piece => map.GradeChance(1, piece.Grade) > 0f);   // 첫 판 상점에 없는 등급은 주지 않는다
            pieces.AddRange(hand);
            while (others.Count > 0 && hand.Count < 1 + START_RANDOM_PIECES)
            {
                int index = random.Next(others.Count);
                hand.Add(others[index]);
                others.RemoveAt(index);
            }
            return hand;
        }

        /// <summary>등급마다 정해진 수만큼 무작위로 고른다, 합체 재료는 짝이 함께 나오도록 묶음으로 먼저 고른다.</summary>
        /// <param name="pool">상점에 나올 수 있는 기물 전체</param>
        private void PickPool(List<WagonPartData> pool)
        {
            int[] left = (int[])GradeCounts.Clone();
            List<FusionRecipe> recipes = new List<FusionRecipe>(map.Fusions);
            Shuffle(recipes);
            int bundles = 0;
            foreach (FusionRecipe recipe in recipes)
            {
                if (bundles >= FUSION_BUNDLES) break;
                if (!pool.Contains(recipe.First) || !pool.Contains(recipe.Second)) continue;
                if (TryPick(recipe.First, left) & TryPick(recipe.Second, left)) bundles++;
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

        /// <summary>그 등급의 기물을 무작위로 뽑는다 (성 제외).</summary>
        /// <param name="grade">등급</param>
        /// <returns>뽑은 기물, 없으면 null</returns>
        public WagonPartData DrawOf(EItemGrade grade)
        {
            List<WagonPartData> candidates = pieces.FindAll(piece => piece.Grade == grade && piece.Kind != EWagonPartKind.Castle);
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
        }

        /// <summary>그 판의 확률로 등급을 정하고 그 등급에서 기물 하나를 뽑는다 (기물은 줄지 않는다).</summary>
        /// <param name="round">판 번호</param>
        /// <returns>뽑은 기물, 그 등급 기물이 없으면 null</returns>
        public WagonPartData Draw(int round)
        {
            EItemGrade grade = DrawGrade(round);
            List<WagonPartData> candidates = pieces.FindAll(piece => piece.Grade == grade);
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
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
