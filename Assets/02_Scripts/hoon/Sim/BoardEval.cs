using System;
using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace Sim
{
    // 배치 점수: 기물 가치 합 + 이웃 효과 연결 + 맞닿은 합체 짝 + 골드 기물이 남은 판에 줄 골드 + 빈 바닥 칸, 그리고 이 점수가 가장 높은 자리 찾기
    public class BoardEval
    {
        private const int LAST_ROUND = 14;          // 남은 판을 어림할 마지막 판 (트로피 10·하트 5면 최대 14판)
        private const int ROTATIONS = 4;
        private const double CENTER_TIE = 0.001d;   // 점수가 같으면 가운데에 가까운 자리

        private readonly PieceValues values;
        private readonly ScoreWeights weights;
        private readonly HashSet<(WagonPartData, WagonPartData)> fusionPairs = new HashSet<(WagonPartData, WagonPartData)>();   // 맞닿으면 합체가 되는 두 재료
        private readonly Dictionary<WagonPartData, List<int>> rotations = new Dictionary<WagonPartData, List<int>>();          // 기물마다 살펴볼 회전
        private readonly List<(PlacedPart giver, PieceRule rule)> ruleBuffer = new List<(PlacedPart giver, PieceRule rule)>();

        /// <summary>가치표·가중치·합체 목록으로 만든다.</summary>
        /// <param name="values">기물 가치표</param>
        /// <param name="weights">가중치</param>
        /// <param name="recipes">이번 런 합체 목록</param>
        public BoardEval(PieceValues values, ScoreWeights weights, IReadOnlyList<FusionRecipe> recipes)
        {
            this.values = values;
            this.weights = weights;
            foreach (FusionRecipe recipe in recipes)
            {
                foreach (WagonPartData a in recipe.Materials)
                {
                    foreach (WagonPartData b in recipe.Materials)
                    {
                        if (recipe.Matches(a, b))
                        {
                            fusionPairs.Add((a, b));
                        }
                    }
                }
            }
        }

        /// <summary>배치 점수를 매긴다 (배치를 바꾸지 않는다).</summary>
        /// <param name="layout">배치</param>
        /// <param name="round">지금 판</param>
        /// <returns>점수</returns>
        public double Score(WagonLayout layout, int round)
        {
            double sum = 0d;
            foreach (PlacedPart part in layout.Placed)
            {
                sum += values.Of(part.Data);
            }
            return sum + LinkScore(layout) + FusionScore(layout) + EconomyScore(layout, round) + weights.Space * Math.Min(FreeDeckCells(layout), weights.SpaceCap);
        }

        /// <summary>기물을 놓았을 때 점수가 가장 높은 자리를 찾는다 (복사본 배치에 놓아 보고 바로 뗀다).</summary>
        /// <param name="scratch">진짜가 아닌 복사본 배치</param>
        /// <param name="piece">놓을 기물</param>
        /// <param name="round">지금 판</param>
        /// <param name="position">찾은 왼쪽 위 칸</param>
        /// <param name="rotation">찾은 회전</param>
        /// <param name="score">그 자리에 놓은 배치 점수</param>
        /// <returns>놓을 자리가 있는지</returns>
        public bool TryBestSpot(WagonLayout scratch, WagonPartData piece, int round, out Vector2Int position, out int rotation, out double score)
        {
            position = Vector2Int.zero;
            rotation = 0;
            score = double.MinValue;
            double best = double.MinValue;
            foreach (int turn in RotationsOf(piece))
            {
                for (int x = 0; x < scratch.GridSize.x; x++)
                {
                    for (int y = 0; y < scratch.GridSize.y; y++)
                    {
                        Vector2Int cell = new Vector2Int(x, y);
                        if (!scratch.CanPlace(piece, cell, turn) || !scratch.TryRestore(piece, cell, turn))
                        {
                            continue;
                        }
                        PlacedPart added = scratch.Placed[scratch.Placed.Count - 1];
                        double value = Score(scratch, round);
                        scratch.TryRemove(added);
                        double ranked = value - CENTER_TIE * (cell - scratch.DriverCell).sqrMagnitude;
                        if (ranked > best)
                        {
                            best = ranked;
                            score = value;
                            position = cell;
                            rotation = turn;
                        }
                    }
                }
            }
            return best > double.MinValue;
        }

        /// <summary>놓인 기물을 가장 점수가 높은 자리로 옮길 곳을 찾는다 (복사본에서 옮겨 보고 되돌린다).</summary>
        /// <param name="scratch">진짜가 아닌 복사본 배치</param>
        /// <param name="part">옮길 기물 (복사본의 것)</param>
        /// <param name="round">지금 판</param>
        /// <param name="position">찾은 왼쪽 위 칸</param>
        /// <param name="rotation">찾은 회전</param>
        /// <param name="score">그 자리로 옮긴 배치 점수</param>
        /// <returns>지금 자리보다 나은 곳이 있는지</returns>
        public bool TryBetterSpot(WagonLayout scratch, PlacedPart part, int round, out Vector2Int position, out int rotation, out double score)
        {
            Vector2Int home = part.Position;
            int homeTurn = part.Rotation;
            position = home;
            rotation = homeTurn;
            score = Score(scratch, round);
            double best = score - CENTER_TIE * (home - scratch.DriverCell).sqrMagnitude;
            bool found = false;
            foreach (int turn in RotationsOf(part.Data))
            {
                for (int x = 0; x < scratch.GridSize.x; x++)
                {
                    for (int y = 0; y < scratch.GridSize.y; y++)
                    {
                        Vector2Int cell = new Vector2Int(x, y);
                        if ((cell == home && turn == homeTurn) || !scratch.TryMove(part, cell, turn))
                        {
                            continue;
                        }
                        double value = Score(scratch, round);
                        scratch.TryMove(part, home, homeTurn);
                        double ranked = value - CENTER_TIE * (cell - scratch.DriverCell).sqrMagnitude;
                        if (ranked > best + 1e-6d)
                        {
                            best = ranked;
                            score = value;
                            position = cell;
                            rotation = turn;
                            found = true;
                        }
                    }
                }
            }
            return found;
        }

        /// <summary>바닥 칸 중 기물이 놓인 칸과 빈 칸을 센다.</summary>
        /// <param name="layout">배치</param>
        /// <param name="used">기물이 놓인 바닥 칸</param>
        /// <returns>빈 바닥 칸</returns>
        public static int CountDeck(WagonLayout layout, out int used)
        {
            used = 0;
            int free = 0;
            for (int x = 0; x < layout.GridSize.x; x++)
            {
                for (int y = 0; y < layout.GridSize.y; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    if (!layout.IsDeck(cell))
                    {
                        continue;
                    }
                    if (layout.GetTopAt(cell) != null)
                    {
                        used++;
                    }
                    else
                    {
                        free++;
                    }
                }
            }
            return free;
        }

        /// <summary>다른 기물에게서 받는 규칙 수에 가중치를 곱한다.</summary>
        /// <param name="layout">배치</param>
        /// <returns>연결 점수</returns>
        private double LinkScore(WagonLayout layout)
        {
            int links = 0;
            foreach (PlacedPart part in layout.Placed)
            {
                ruleBuffer.Clear();
                layout.GetReceivedRules(part, ruleBuffer);
                links += ruleBuffer.Count;
            }
            return weights.Link * links;
        }

        /// <summary>맞닿은 합체 짝 수에 가중치를 곱한다.</summary>
        /// <param name="layout">배치</param>
        /// <returns>합체 점수</returns>
        private double FusionScore(WagonLayout layout)
        {
            int pairs = 0;
            IReadOnlyList<PlacedPart> placed = layout.Placed;
            for (int i = 0; i < placed.Count; i++)
            {
                for (int j = i + 1; j < placed.Count; j++)
                {
                    if (fusionPairs.Contains((placed[i].Data, placed[j].Data)) && WagonLayout.IsTouching(placed[i], placed[j]))
                    {
                        pairs++;
                    }
                }
            }
            return weights.Fusion * pairs;
        }

        /// <summary>골드 기물이 남은 판에 줄 골드에 가중치를 곱한다.</summary>
        /// <param name="layout">배치</param>
        /// <param name="round">지금 판</param>
        /// <returns>경제 점수</returns>
        private double EconomyScore(WagonLayout layout, int round)
        {
            double gold = 0d;
            foreach (PlacedPart part in layout.Placed)
            {
                gold += part.Data.RoundGold / part.Data.GoldEvery;
            }
            return weights.Economy * gold * Math.Max(0, LAST_ROUND - round);
        }

        /// <summary>비어 있는 바닥 칸을 센다.</summary>
        /// <param name="layout">배치</param>
        /// <returns>빈 바닥 칸</returns>
        private static int FreeDeckCells(WagonLayout layout)
        {
            return CountDeck(layout, out _);
        }

        /// <summary>모양이 서로 다른 회전만 모은다 (규칙이 있는 기물은 앞쪽·같은 줄 범위가 돌아가니 네 방향 모두).</summary>
        /// <param name="piece">기물</param>
        /// <returns>회전 단계 목록</returns>
        private List<int> RotationsOf(WagonPartData piece)
        {
            if (rotations.TryGetValue(piece, out List<int> cached))
            {
                return cached;
            }
            List<int> distinct = new List<int>();
            List<HashSet<Vector2Int>> shapes = new List<HashSet<Vector2Int>>();
            for (int turn = 0; turn < ROTATIONS; turn++)
            {
                HashSet<Vector2Int> shape = new HashSet<Vector2Int>(piece.GetCells(turn));
                if (piece.Rules.Count == 0 && shapes.Exists(other => other.SetEquals(shape)))
                {
                    continue;
                }
                shapes.Add(shape);
                distinct.Add(turn);
            }
            rotations[piece] = distinct;
            return distinct;
        }
    }
}
