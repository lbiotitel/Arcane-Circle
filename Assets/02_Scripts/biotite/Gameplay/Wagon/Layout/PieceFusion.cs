using System;
using System.Collections.Generic;
using Items;
using Stats;

namespace WagonSystem
{
    // 기물의 합체와 변화: 맞닿은 재료를 찾아 바닥판에서 새 기물로 바꾼다
    public class PieceFusion
    {
        private readonly WagonBoard board;

        #region 변화와 합체

        /// <summary>합체를 찾을 바닥판을 받아 만든다.</summary>
        /// <param name="board">바닥판</param>
        public PieceFusion(WagonBoard board)
        {
            this.board = board;
        }

        /// <summary>때가 된 기물을 변하게 하고, 맞닿은 채 남은 재료를 합체한다 (잠근 기물은 합체하지 않는다).</summary>
        /// <param name="recipes">합체 목록</param>
        /// <param name="pick">그 등급의 무작위 기물을 뽑는 함수</param>
        /// <returns>새로 생겼지만 자리가 안 맞아 놓지 못한 기물</returns>
        public List<StoredPart> Evolve(IReadOnlyList<FusionRecipe> recipes, Func<EItemGrade, WagonPartData> pick)
        {
            HashSet<PlacedPart> made = new HashSet<PlacedPart>();   // 이번에 생긴 기물, 다음 판에야 다시 합체한다
            List<StoredPart> homeless = new List<StoredPart>();
            foreach (PlacedPart part in new List<PlacedPart>(board.Placed))
            {
                WagonPartData result = FindTransform(part, pick);
                if (result != null) Replace(new List<PlacedPart> { part }, result, made, homeless);
            }
            List<PlacedPart> group = new List<PlacedPart>();
            foreach (FusionRecipe recipe in OrderRecipes(recipes))
            {
                group.Clear();
                while (FindGroup(recipe, made, group))
                {
                    Replace(group, recipe.Result, made, homeless);
                    group.Clear();
                }
            }
            return homeless;
        }

        /// <summary>때가 되어 변할 기물을 찾는다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="pick">그 등급의 무작위 기물을 뽑는 함수</param>
        /// <returns>변할 기물, 아직이면 null</returns>
        private static WagonPartData FindTransform(PlacedPart part, Func<EItemGrade, WagonPartData> pick)
        {
            foreach (PassiveAbility passive in part.Data.Passives)
                foreach (PassiveEffect effect in passive.Effects)
                {
                    WagonPartData result = effect.TransformInto(part, pick);
                    if (result != null) return result;
                }
            return null;
        }

        /// <summary>재료를 빼고 그 자리 중 들어가는 곳에 새 기물을 놓는다.</summary>
        /// <param name="parts">바뀔 재료</param>
        /// <param name="result">새 기물</param>
        /// <param name="made">놓은 새 기물을 담을 목록</param>
        /// <param name="homeless">자리가 안 맞은 새 기물을 담을 목록</param>
        private void Replace(List<PlacedPart> parts, WagonPartData result, HashSet<PlacedPart> made, List<StoredPart> homeless)
        {
            StatBoosts merged = new StatBoosts();   // 재료를 내리면 통장이 없어지니 먼저 모은다
            foreach (PlacedPart part in parts) foreach (StatModifier stat in board.EffectBank.Of(part).StatBoosts.RunBoosts) merged.AddRunBoost(stat);
            foreach (PlacedPart part in parts) board.Remove(part);
            PlacedPart created = new PlacedPart(result, parts[0].Position, parts[0].Rotation);
            foreach (PlacedPart spot in parts)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!board.CanPlace(result, spot.Position, spot.Rotation + i)) continue;
                    created.Position = spot.Position;
                    created.Rotation = (spot.Rotation + i) % 4;
                    board.Add(created);
                    foreach (StatModifier stat in merged.RunBoosts) board.EffectBank.Of(created).StatBoosts.AddRunBoost(stat);
                    made.Add(created);
                    return;
                }
            }
            homeless.Add(new StoredPart(created, merged.RunBoosts));
        }

        #endregion

        #region 합체할 수 있는 기물

        /// <summary>지금 대결을 마치면 합체될 재료 묶음을 찾는다 (놓인 기물은 바꾸지 않는다).</summary>
        /// <param name="recipes">합체 목록</param>
        /// <returns>합체될 묶음들</returns>
        public List<List<PlacedPart>> GetGroups(IReadOnlyList<FusionRecipe> recipes)
        {
            List<List<PlacedPart>> groups = new List<List<PlacedPart>>();
            HashSet<PlacedPart> used = new HashSet<PlacedPart>();   // 이미 묶음에 든 기물은 다시 쓰지 않는다
            foreach (FusionRecipe recipe in OrderRecipes(recipes))
            {
                List<PlacedPart> group = new List<PlacedPart>();
                while (FindGroup(recipe, used, group))
                {
                    groups.Add(group);
                    used.UnionWith(group);
                    group = new List<PlacedPart>();
                }
            }
            return groups;
        }

        /// <summary>그 기물과 맞닿으면 합체하는 놓인 기물(합체 재료 짝)을 모은다.</summary>
        /// <param name="data">짝을 찾을 기물</param>
        /// <param name="recipes">합체 목록</param>
        /// <param name="except">빼고 볼 놓인 기물 (끄는 기물 자신), 없으면 null</param>
        /// <returns>합체 짝인 놓인 기물</returns>
        public List<PlacedPart> GetFusable(WagonPartData data, IReadOnlyList<FusionRecipe> recipes, PlacedPart except = null)
        {
            List<PlacedPart> result = new List<PlacedPart>();
            foreach (PlacedPart part in board.Placed)
            {
                if (part == except) continue;
                foreach (FusionRecipe recipe in recipes)
                {
                    if (!recipe.Matches(data, part.Data)) continue;
                    result.Add(part);
                    break;
                }
            }
            return result;
        }

        #endregion

        #region 재료 묶음 찾기

        /// <summary>합체를 살필 순서로 늘어놓는다 (재료가 많은 조합 먼저).</summary>
        /// <param name="recipes">합체 목록</param>
        /// <returns>순서대로 놓은 합체</returns>
        private static List<FusionRecipe> OrderRecipes(IReadOnlyList<FusionRecipe> recipes)
        {
            List<FusionRecipe> ordered = new List<FusionRecipe>();
            foreach (FusionRecipe recipe in recipes) if (recipe.Materials.Count > 2) ordered.Add(recipe);
            foreach (FusionRecipe recipe in recipes) if (recipe.Materials.Count <= 2) ordered.Add(recipe);
            return ordered;
        }

        /// <summary>그 합체의 재료가 모두 서로 이어져 맞닿은 묶음을 찾는다 (잠근 기물과 이번에 생긴 기물은 뺀다).</summary>
        /// <param name="recipe">합체</param>
        /// <param name="made">이번에 생긴 기물</param>
        /// <param name="group">찾은 재료를 담을 목록 (비어 있어야 한다)</param>
        /// <returns>찾았는지</returns>
        private bool FindGroup(FusionRecipe recipe, HashSet<PlacedPart> made, List<PlacedPart> group)
        {
            if (recipe.Materials.Count == 0) return false;
            List<WagonPartData> left = new List<WagonPartData>(recipe.Materials);
            return FillGroup(left, made, group);
        }

        /// <summary>남은 재료마다 묶음에 맞닿은 기물을 하나씩 골라 넣어 본다 (막히면 되돌린다).</summary>
        /// <param name="left">아직 못 찾은 재료</param>
        /// <param name="made">이번에 생긴 기물</param>
        /// <param name="group">지금까지 고른 재료</param>
        /// <returns>모두 찾았는지</returns>
        private bool FillGroup(List<WagonPartData> left, HashSet<PlacedPart> made, List<PlacedPart> group)
        {
            if (left.Count == 0) return true;
            for (int i = 0; i < left.Count; i++)
            {
                WagonPartData material = left[i];
                foreach (PlacedPart part in board.Placed)
                {
                    if (part.Data != material || part.IsLocked || made.Contains(part) || group.Contains(part) || !TouchesGroup(part, group)) continue;
                    group.Add(part);
                    left.RemoveAt(i);
                    if (FillGroup(left, made, group)) return true;
                    left.Insert(i, material);
                    group.RemoveAt(group.Count - 1);
                }
                if (group.Count == 0) return false;   // 첫 재료는 한 종류로만 시작해도 모두 살핀다
            }
            return false;
        }

        /// <summary>기물이 묶음의 어느 기물과 맞닿는지 확인한다 (묶음이 비었으면 맞닿은 셈).</summary>
        /// <param name="part">볼 기물</param>
        /// <param name="group">지금까지 고른 재료</param>
        /// <returns>맞닿는지</returns>
        private static bool TouchesGroup(PlacedPart part, List<PlacedPart> group)
        {
            if (group.Count == 0) return true;
            foreach (PlacedPart member in group) if (PieceArea.IsTouching(member, part)) return true;
            return false;
        }

        #endregion
    }
}
