using System.Collections.Generic;
using System.Linq;
using System;
using Items;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 조립 모델: 기본 차대와 판자가 바닥층, 나머지는 바닥 위에 겹치지 않게 놓고(성은 마차에 하나만), 기물마다 걸린 규칙을 계산한다 (y는 뒤쪽)
    public class WagonLayout
    {
        private const double MAX_EVASION = 0.75d;   // 기물 하나의 회피 최대

        private readonly HashSet<Vector2Int> chassis = new HashSet<Vector2Int>();   // 뗄 수 없는 기본 바닥
        private readonly List<PlacedPart> placed = new List<PlacedPart>();
        private readonly List<StoredPart> storage = new List<StoredPart>();

        public Vector2Int GridSize { get; }
        public Vector2Int DriverCell { get; }   // 처음 차대의 가운데 칸, 모형 위치의 기준
        public IReadOnlyCollection<Vector2Int> Chassis => chassis;
        public IReadOnlyList<PlacedPart> Placed => placed;
        public IReadOnlyList<StoredPart> Storage => storage;

        private static readonly ETrait[] FirstTraits = { ETrait.WideReach, ETrait.PowerUp };   // 다른 규칙의 범위·수치를 바꿔 먼저 거는 동작
        private readonly List<StatModifier> ruleBuffer = new List<StatModifier>();

        public WagonLayout Rival { get; private set; }   // 대결 상대, 대결 중이 아니면 null

        public event Action OnChanged;   // 놓기·옮기기·떼기·창고 추가로 내용이 바뀜

        /// <summary>격자 크기와 기본 차대, 가운데 칸을 받아 만든다.</summary>
        /// <param name="gridSize">격자 가로·세로 칸 수</param>
        /// <param name="chassisRect">기본 차대 칸 범위</param>
        /// <param name="driverCell">가운데 칸 (차대 안)</param>
        public WagonLayout(Vector2Int gridSize, RectInt chassisRect, Vector2Int driverCell)
        {
            GridSize = gridSize;
            DriverCell = driverCell;
            foreach (Vector2Int cell in chassisRect.allPositionsWithin) chassis.Add(cell);
        }

        /// <summary>칸이 기본 차대인지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>차대인지</returns>
        public bool IsChassis(Vector2Int cell)
        {
            return chassis.Contains(cell);
        }

        /// <summary>창고에 기물을 넣는다.</summary>
        /// <param name="data">넣을 기물</param>
        public void AddToStorage(WagonPartData data)
        {
            storage.Add(new StoredPart(data));
            NotifyChanged();
        }

        /// <summary>격자와 창고를 비우고 시작 기물을 창고에 넣는다.</summary>
        /// <param name="startParts">창고에 넣을 시작 기물</param>
        public void Reset(IEnumerable<WagonPartData> startParts)
        {
            placed.Clear();
            storage.Clear();
            foreach (WagonPartData data in startParts) storage.Add(new StoredPart(data));
            NotifyChanged();
        }

        /// <summary>한 판이 끝나면 부서진 표시를 지우고 판마다 쌓이는 기물의 횟수를 하나씩 올린다.</summary>
        public void Grow()
        {
            foreach (PlacedPart part in placed)
            {
                part.IsBroken = false;
                if (HasGrowing(part.Data)) part.Growth++;
            }
            NotifyChanged();
        }

        /// <summary>때가 된 기물을 변하게 하고, 맞닿은 채 남은 재료를 합체한다 (잠근 기물은 합체하지 않는다).</summary>
        /// <param name="recipes">합체 목록</param>
        /// <param name="pick">그 등급의 무작위 기물을 뽑는 함수</param>
        public void Evolve(IReadOnlyList<FusionRecipe> recipes, Func<EItemGrade, WagonPartData> pick)
        {
            HashSet<PlacedPart> made = new HashSet<PlacedPart>();   // 이번에 생긴 기물, 다음 판에야 다시 합체한다
            foreach (PlacedPart part in new List<PlacedPart>(placed))
            {
                foreach (PieceEffect effect in part.Data.Rules.SelectMany(rule => rule.Effects))
                {
                    if (!(effect is TransformEffect transform) || part.Growth <= transform.Rounds) continue;
                    WagonPartData result = transform.Result != null ? transform.Result : pick(transform.RandomGrade);
                    if (result != null) made.Add(Replace(new List<PlacedPart> { part }, result));
                    break;
                }
            }
            List<PlacedPart> group = new List<PlacedPart>();
            foreach (FusionRecipe recipe in OrderRecipes(recipes))
            {
                group.Clear();
                while (FindGroup(recipe, made, group))
                {
                    made.Add(Replace(group, recipe.Result));
                    group.Clear();
                }
            }
            NotifyChanged();
        }

        /// <summary>지금 대결을 마치면 합체될 재료 묶음을 찾는다 (놓인 기물은 바꾸지 않는다).</summary>
        /// <param name="recipes">합체 목록</param>
        /// <returns>합체될 묶음들</returns>
        public List<List<PlacedPart>> GetFusionGroups(IReadOnlyList<FusionRecipe> recipes)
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
                foreach (PlacedPart part in placed)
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
            foreach (PlacedPart member in group) if (IsTouching(member, part)) return true;
            return false;
        }

        /// <summary>두 기물이 상하좌우로 맞닿았는지 확인한다 (범위를 넓히는 특성은 보지 않는다).</summary>
        /// <param name="a">기물</param>
        /// <param name="b">다른 기물</param>
        /// <returns>맞닿았는지</returns>
        public static bool IsTouching(PlacedPart a, PlacedPart b)
        {
            foreach (Vector2Int from in a.Cells)
                foreach (Vector2Int to in b.Cells)
                {
                    Vector2Int gap = a.Position + from - (b.Position + to);
                    if (Mathf.Abs(gap.x) + Mathf.Abs(gap.y) == 1) return true;
                }
            return false;
        }

        /// <summary>재료를 빼고 그 자리 중 들어가는 곳에 새 기물을 놓는다 (자리가 안 맞으면 창고로 보낸다).</summary>
        /// <param name="parts">바뀔 재료</param>
        /// <param name="result">새 기물</param>
        /// <returns>마차에 놓인 새 기물, 창고로 갔으면 null</returns>
        private PlacedPart Replace(List<PlacedPart> parts, WagonPartData result)
        {
            foreach (PlacedPart part in parts) placed.Remove(part);
            PlacedPart made = new PlacedPart(result, parts[0].Position, parts[0].Rotation);
            foreach (PlacedPart part in parts) foreach (StatModifier stat in part.Boosts.Run) made.Boosts.AddRun(stat);
            foreach (PlacedPart spot in parts)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (!CanPlace(result, spot.Position, spot.Rotation + i)) continue;
                    made.Position = spot.Position;
                    made.Rotation = (spot.Rotation + i) % 4;
                    placed.Add(made);
                    return made;
                }
            }
            storage.Add(new StoredPart(made));
            return null;
        }

        /// <summary>합체하지 않게 잠그거나 푼다.</summary>
        /// <param name="part">놓인 기물</param>
        public void ToggleLock(PlacedPart part)
        {
            part.IsLocked = !part.IsLocked;
        }

        /// <summary>대결 상대를 정하고 상대를 보는 규칙을 다시 계산한다.</summary>
        /// <param name="rival">상대 마차, 대결이 끝났으면 null</param>
        public void SetRival(WagonLayout rival)
        {
            Rival = rival;
            RefreshRules();
        }

        /// <summary>부서지지 않은 기물 수를 센다.</summary>
        /// <returns>판자를 뺀 기물 수</returns>
        public int CountIntact()
        {
            int count = 0;
            foreach (PlacedPart part in placed) if (!part.IsBroken && part.Data.Kind != EWagonPartKind.Plank) count++;
            return count;
        }

        /// <summary>범위 안 기물이 모두 다른지 확인한다.</summary>
        /// <param name="giver">기준 기물 (자기도 센다)</param>
        /// <param name="area">범위</param>
        /// <returns>같은 기물이 없는지</returns>
        public bool IsUnique(PlacedPart giver, ENeighborArea area)
        {
            HashSet<WagonPartData> seen = new HashSet<WagonPartData>();
            foreach (PlacedPart part in placed)
            {
                if (part.Data.Kind == EWagonPartKind.Plank || part.IsBroken || (part != giver && !IsInArea(giver, part, area))) continue;
                if (!seen.Add(part.Data)) return false;
            }
            return true;
        }

        /// <summary>남은 기물이 마차 전체에 주는 그 동작의 값을 더한다.</summary>
        /// <param name="trait">특수 동작</param>
        /// <returns>합</returns>
        public double SumTrait(ETrait trait)
        {
            double sum = 0d;
            foreach (PlacedPart part in placed) if (!part.IsBroken) sum += part.Traits.Sum(trait);
            return sum;
        }

        /// <summary>그 스탯이 마차나 공격이 아니라 기물 몸에 남는 것인지 확인한다 (최대 체력·가시·폭발 피해·회피).</summary>
        /// <param name="type">스탯</param>
        /// <returns>기물에 남는지</returns>
        public static bool IsPartStat(EStatType type)
        {
            return type == EStatType.MaxHp || type == EStatType.Thorns || type == EStatType.BlastDamage || type == EStatType.Evasion;
        }

        /// <summary>규칙을 다시 계산한 뒤 바뀌었다고 알린다.</summary>
        private void NotifyChanged()
        {
            RefreshRules();
            OnChanged?.Invoke();
        }

        /// <summary>기물마다 걸린 특수 동작과 최대 체력·가시·폭발 피해를 다시 계산한다.</summary>
        public void RefreshRules()
        {
            foreach (PlacedPart part in placed)
            {
                part.Layout = this;
                part.Traits.Clear();
                part.ClearEffects();
                part.Model = null;
            }
            foreach (ETrait trait in FirstTraits) ApplyTraits(effect => effect.Trait == trait);
            foreach (PlacedPart part in placed) if (HasTrait(part.Data, ETrait.Mimic)) part.Model = FindModel(part);
            ApplyTraits(effect => Array.IndexOf(FirstTraits, effect.Trait) < 0);
            ApplyEffects();
            foreach (PlacedPart part in placed) RefreshPartStats(part);
        }

        /// <summary>조건에 맞는 특수 동작 효과를 받을 기물에 건다.</summary>
        /// <param name="match">걸 효과인지 확인하는 함수</param>
        private void ApplyTraits(Predicate<TraitEffect> match)
        {
            foreach (PlacedPart giver in placed)
            {
                if (giver.IsBroken) continue;
                foreach ((PieceRule rule, PieceEffect effect) in EffectsOf(giver))
                {
                    if (!(effect is TraitEffect trait) || !match(trait)) continue;
                    double value = trait.Evaluate(rule, this, giver);
                    if (value == 0d && rule.IsCounted) continue;
                    foreach (PlacedPart receiver in placed) if (rule.Affects(giver, receiver)) receiver.Traits.Add(trait, value, giver);
                }
            }
        }

        /// <summary>규칙마다 받을 기물을 찾아 효과를 건다 (셀 것이 하나도 없는 규칙은 뺀다).</summary>
        private void ApplyEffects()
        {
            foreach (PlacedPart giver in placed)
            {
                if (giver.IsBroken) continue;
                foreach (PieceRule rule in RulesOf(giver))
                {
                    double scale = giver.Power * rule.GetAmount(this, giver);
                    if (scale == 0d) continue;
                    foreach (PlacedPart receiver in placed)
                    {
                        if (!rule.Affects(giver, receiver)) continue;
                        foreach (PieceEffect effect in rule.Effects) receiver.AddEffect(effect, scale);
                    }
                }
            }
        }

        /// <summary>규칙·강화에서 기물 몸에 남는 스탯을 모아 최대 체력·가시·폭발 피해·회피를 정한다.</summary>
        /// <param name="part">놓인 기물</param>
        private void RefreshPartStats(PlacedPart part)
        {
            ruleBuffer.Clear();
            GetReceivedBonuses(part, ruleBuffer);
            part.Boosts.AppendTo(ruleBuffer);
            foreach (StatModifier stat in part.Data.Stats) if (stat.Type != EStatType.MaxHp) ruleBuffer.Add(Scale(stat, part.Power));
            double bonus = 0d;
            double rate = 1d;
            double thorns = 0d;
            double thornsRate = 1d;
            double blast = 1d;
            double evasion = 0d;
            foreach (StatModifier stat in ruleBuffer)
            {
                bool flat = stat.ModType == EStatModType.Flat;
                if (stat.Type == EStatType.MaxHp && flat) bonus += stat.Value;
                else if (stat.Type == EStatType.MaxHp) rate += stat.Value;
                else if (stat.Type == EStatType.Thorns && flat) thorns += stat.Value;
                else if (stat.Type == EStatType.Thorns) thornsRate += stat.Value;
                else if (stat.Type == EStatType.BlastDamage) blast += stat.Value;
                else if (stat.Type == EStatType.Evasion) evasion += stat.Value;
            }
            part.HpBonus = bonus;
            part.HpRate = Math.Max(0.1d, rate);
            part.Thorns = thorns * thornsRate;
            part.BlastRate = Math.Max(0d, blast);
            part.Evasion = Math.Clamp(evasion, 0d, MAX_EVASION);
        }

        /// <summary>따라 할 기물을 찾는다: 맞닿은 기물 중 가장 비싼 것 (타워·판자와 따라 하는 기물은 제외, 막사는 막사만 따라 한다).</summary>
        /// <param name="part">따라 하는 기물</param>
        /// <returns>따라 할 기물, 없으면 null</returns>
        private PlacedPart FindModel(PlacedPart part)
        {
            PlacedPart model = null;
            foreach (PlacedPart other in placed)
            {
                if (other.Data.Kind == EWagonPartKind.Plank || other.Data.IsTower || HasTrait(other.Data, ETrait.Mimic)) continue;
                if (part.Data.Kind == EWagonPartKind.Barracks && other.Data.Kind != EWagonPartKind.Barracks) continue;
                if (IsInArea(part, other, ENeighborArea.Adjacent) && (model == null || other.Data.Price > model.Data.Price)) model = other;
            }
            return model;
        }

        /// <summary>그 기물이 쓰는 규칙을 모은다 (따라 하는 기물이면 그 규칙까지).</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>규칙들</returns>
        private static IEnumerable<PieceRule> RulesOf(PlacedPart part)
        {
            foreach (PieceRule rule in part.Data.Rules) yield return rule;
            if (part.Model != null) foreach (PieceRule rule in part.Model.Data.Rules) yield return rule;
        }

        /// <summary>그 기물이 쓰는 효과를 담은 규칙과 함께 모은다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>규칙과 효과들</returns>
        private static IEnumerable<(PieceRule rule, PieceEffect effect)> EffectsOf(PlacedPart part)
        {
            foreach (PieceRule rule in RulesOf(part)) foreach (PieceEffect effect in rule.Effects) yield return (rule, effect);
        }

        /// <summary>기물이 그 동작을 거는 효과를 가졌는지 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <param name="trait">특수 동작</param>
        /// <returns>가졌는지</returns>
        private static bool HasTrait(WagonPartData data, ETrait trait)
        {
            foreach (PieceRule rule in data.Rules) foreach (PieceEffect effect in rule.Effects) if (effect is TraitEffect item && item.Trait == trait) return true;
            return false;
        }

        /// <summary>그 기물과 맞닿으면 합체하는 놓인 기물(합체 재료 짝)을 모은다.</summary>
        /// <param name="data">짝을 찾을 기물</param>
        /// <param name="recipes">합체 목록</param>
        /// <param name="except">빼고 볼 놓인 기물 (끄는 기물 자신), 없으면 null</param>
        /// <returns>합체 짝인 놓인 기물</returns>
        public List<PlacedPart> GetFusable(WagonPartData data, IReadOnlyList<FusionRecipe> recipes, PlacedPart except = null)
        {
            List<PlacedPart> result = new List<PlacedPart>();
            foreach (PlacedPart part in placed)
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

        /// <summary>칸이 바닥(기본 차대나 판자)인지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <param name="ignore">없는 셈 칠 판자, 없으면 null</param>
        /// <returns>바닥인지</returns>
        public bool IsDeck(Vector2Int cell, PlacedPart ignore = null)
        {
            if (chassis.Contains(cell)) return true;
            foreach (PlacedPart part in placed)
            {
                if (part != ignore && part.Data.Kind == EWagonPartKind.Plank && part.Covers(cell)) return true;
            }
            return false;
        }

        /// <summary>칸을 차지한 윗층 기물(판자가 아닌 기물)을 찾는다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>기물, 없으면 null</returns>
        public PlacedPart GetTopAt(Vector2Int cell)
        {
            foreach (PlacedPart part in placed)
            {
                if (part.Data.Kind != EWagonPartKind.Plank && part.Covers(cell)) return part;
            }
            return null;
        }

        /// <summary>칸의 윗층 기물, 없으면 그 칸의 판자를 찾는다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>기물, 없으면 null</returns>
        public PlacedPart GetPartAt(Vector2Int cell)
        {
            PlacedPart top = GetTopAt(cell);
            if (top != null) return top;
            foreach (PlacedPart part in placed) if (part.Covers(cell)) return part;
            return null;
        }

        /// <summary>그 자리에 놓으면 모든 칸이 바닥 밖인지 확인한다 (놓인 기물을 꺼내려는 것으로 본다).</summary>
        /// <param name="data">기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">없는 셈 칠 판자, 없으면 null</param>
        /// <returns>모두 바닥 밖인지</returns>
        public bool IsOffDeck(WagonPartData data, Vector2Int position, int rotation, PlacedPart ignore = null)
        {
            foreach (Vector2Int offset in data.GetCells(rotation)) if (IsDeck(position + offset, ignore)) return false;
            return true;
        }

        /// <summary>기물을 그 자리·회전으로 놓을 수 있는지 확인한다.</summary>
        /// <param name="data">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">옮기는 중인 자기 자리, 없으면 null</param>
        /// <returns>놓을 수 있는지</returns>
        public bool CanPlace(WagonPartData data, Vector2Int position, int rotation, PlacedPart ignore = null)
        {
            if (ignore != null && !CanLift(ignore)) return false;
            bool plank = data.Kind == EWagonPartKind.Plank;
            bool touchesDeck = false;
            foreach (Vector2Int offset in data.GetCells(rotation))
            {
                Vector2Int cell = position + offset;
                if (!InGrid(cell)) return false;
                if (plank)
                {
                    if (IsDeck(cell, ignore)) return false;
                    if (TouchesDeck(cell, ignore)) touchesDeck = true;
                    continue;
                }
                if (!IsDeck(cell)) return false;
                PlacedPart occupant = GetTopAt(cell);
                if (occupant != null && occupant != ignore) return false;
            }
            return !plank || touchesDeck;
        }

        /// <summary>창고의 기물을 성장·강화를 지켜 격자에 놓는다.</summary>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <returns>놓았는지</returns>
        public bool TryInstall(int storageIndex, Vector2Int position, int rotation)
        {
            if (storageIndex < 0 || storageIndex >= storage.Count) return false;
            StoredPart stored = storage[storageIndex];
            WagonPartData data = stored.Data;
            if (!CanPlace(data, position, rotation)) return false;
            storage.RemoveAt(storageIndex);
            PlacedPart part = new PlacedPart(data, position, rotation) { Growth = stored.Growth };
            foreach (StatModifier stat in stored.Boosts) part.Boosts.AddRun(stat);
            placed.Add(part);
            NotifyChanged();
            return true;
        }

        /// <summary>창고를 거치지 않고 기물을 그 자리와 쌓인 상태로 놓는다.</summary>
        /// <param name="piece">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="growth">성장 횟수 (1보다 작으면 1)</param>
        /// <param name="keptShield">다음 대결로 가져갈 보호막</param>
        /// <param name="boosts">판이 끝날 때까지 남는 강화, 없으면 null</param>
        /// <returns>놓았는지</returns>
        public bool TryRestore(WagonPartData piece, Vector2Int position, int rotation, int growth = 1, double keptShield = 0d, IReadOnlyList<StatModifier> boosts = null)
        {
            if (!CanPlace(piece, position, rotation)) return false;
            PlacedPart part = new PlacedPart(piece, position, rotation) { Growth = Mathf.Max(1, growth), KeptShield = keptShield };
            if (boosts != null) foreach (StatModifier stat in boosts) part.Boosts.AddRun(stat);
            placed.Add(part);
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 다른 자리·회전으로 옮긴다.</summary>
        /// <param name="part">옮길 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <returns>옮겼는지</returns>
        public bool TryMove(PlacedPart part, Vector2Int position, int rotation)
        {
            if (!placed.Contains(part) || !CanPlace(part.Data, position, rotation, part)) return false;
            part.Position = position;
            part.Rotation = rotation;
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 떼어 성장·강화를 지킨 채 창고로 돌려보낸다.</summary>
        /// <param name="part">뗄 기물</param>
        /// <returns>뗐는지 (위에 기물이 있거나 바닥이 끊기는 판자면 false)</returns>
        public bool TryUninstall(PlacedPart part)
        {
            if (!placed.Contains(part) || !CanLift(part)) return false;
            placed.Remove(part);
            storage.Add(new StoredPart(part));
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 창고로 보내지 않고 없앤다.</summary>
        /// <param name="part">없앨 기물</param>
        /// <returns>없앴는지 (들 수 없는 판자면 false)</returns>
        public bool TryRemove(PlacedPart part)
        {
            if (!placed.Contains(part) || !CanLift(part)) return false;
            placed.Remove(part);
            NotifyChanged();
            return true;
        }

        /// <summary>창고 기물을 없앤다.</summary>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <returns>없앴는지</returns>
        public bool TryRemoveStored(int storageIndex)
        {
            if (storageIndex < 0 || storageIndex >= storage.Count) return false;
            storage.RemoveAt(storageIndex);
            NotifyChanged();
            return true;
        }

        /// <summary>기물을 들어 올릴 수 있는지 확인한다. 판자는 위에 기물이 없고, 빼도 바닥이 차대와 이어져 있어야 한다.</summary>
        /// <param name="part">들 기물</param>
        /// <returns>들 수 있는지</returns>
        public bool CanLift(PlacedPart part)
        {
            if (part.Data.Kind != EWagonPartKind.Plank) return true;
            foreach (Vector2Int offset in part.Cells)
            {
                if (GetTopAt(part.Position + offset) != null) return false;
            }
            return StaysConnected(part);
        }

        /// <summary>기물 스탯을 능력 수치 증가에 맞춰 모은다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우고 채운다)</param>
        public void GetPieceStats(PlacedPart part, List<StatModifier> result)
        {
            result.Clear();
            foreach (StatModifier stat in part.Data.Stats) result.Add(Scale(stat, part.Power));
        }

        /// <summary>능력으로 쌓인 강화를 더한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendBoostStats(PlacedPart part, List<StatModifier> result)
        {
            part.Boosts.AppendTo(result);
        }

        /// <summary>그 기물이 남은 기물의 규칙에서 받는 스탯을 모은다 (자기 규칙도 포함, 병사만 받는 것은 뺀다).</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="result">받는 스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedBonuses(PlacedPart part, List<StatModifier> result)
        {
            CollectRuleStats(part, false, result);
        }

        /// <summary>막사가 병사에게 줄 스탯을 모은다: 막사에 쌓인 강화와 규칙에서, 건물 몸에만 쓰는 것은 뺀다.</summary>
        /// <param name="part">막사 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetUnitBonuses(PlacedPart part, List<StatModifier> result)
        {
            List<StatModifier> boosts = new List<StatModifier>();
            part.Boosts.AppendTo(boosts);
            foreach (StatModifier boost in boosts) if (!IsPartStat(boost.Type) || boost.Type == EStatType.MaxHp) result.Add(boost);
            CollectRuleStats(part, true, result);
        }

        /// <summary>남은 기물의 규칙 중 그 기물에 걸리는 것마다 효과가 주는 스탯을 모은다.</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="toUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        private void CollectRuleStats(PlacedPart part, bool toUnit, List<StatModifier> result)
        {
            foreach (PlacedPart giver in placed)
            {
                if (giver.IsBroken) continue;
                foreach (PieceRule rule in RulesOf(giver))
                {
                    if (!rule.Affects(giver, part)) continue;
                    foreach (PieceEffect effect in rule.Effects) effect.CollectStats(rule, this, giver, toUnit, result);
                }
            }
        }

        /// <summary>남은 다른 기물이 그 기물에 거는 규칙을 모은다.</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="result">준 기물과 규칙을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedRules(PlacedPart part, List<(PlacedPart giver, PieceRule rule)> result)
        {
            foreach (PlacedPart giver in placed)
            {
                if (giver.IsBroken || giver == part) continue;
                foreach (PieceRule rule in RulesOf(giver)) if (rule.Affects(giver, part)) result.Add((giver, rule));
            }
        }

        /// <summary>놓인 기물이 이번 판에 주는 골드를 더한다 (부서지면 안 주는 기물은 뺀다).</summary>
        /// <returns>골드 (반올림)</returns>
        public double GetRoundGold()
        {
            double gold = 0d;
            foreach (PlacedPart part in placed) if (!part.IsBroken || !part.Data.GoldNeedsIntact) gold += part.Growth % part.Data.GoldEvery == 0 ? part.Data.RoundGold : 0d;
            return Math.Round(gold);
        }

        /// <summary>받는 기물이 준 기물의 보너스 범위 안에 있는지 확인한다.</summary>
        /// <param name="giver">보너스를 주는 기물</param>
        /// <param name="receiver">받는 기물</param>
        /// <param name="area">범위</param>
        /// <returns>범위 안인지</returns>
        public static bool IsInArea(PlacedPart giver, PlacedPart receiver, ENeighborArea area)
        {
            if (area == ENeighborArea.All) return true;
            if (area == ENeighborArea.Self || giver == receiver) return area == ENeighborArea.Self && giver == receiver;
            foreach (Vector2Int offset in receiver.Cells) if (ReachesCell(giver, receiver.Position + offset, area)) return true;
            return false;
        }

        /// <summary>칸이 준 기물의 보너스 범위 안에 있는지 확인한다 (같은 줄·앞쪽은 기물의 회전을 따라 돈다).</summary>
        /// <param name="giver">보너스를 주는 기물</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="area">범위 (자기 자신·마차 전체 제외)</param>
        /// <returns>범위 안인지</returns>
        public static bool ReachesCell(PlacedPart giver, Vector2Int cell, ENeighborArea area)
        {
            if (area == ENeighborArea.Adjacent && giver.Traits.Has(ETrait.WideReach)) area = ENeighborArea.Around;
            foreach (Vector2Int offset in giver.Cells)
            {
                Vector2Int local = ToLocal(cell - giver.Position - offset, giver.Rotation);
                int dx = Mathf.Abs(local.x);
                int dy = Mathf.Abs(local.y);
                bool hit = area switch
                {
                    ENeighborArea.Around => dx <= 1 && dy <= 1,
                    ENeighborArea.Row => dy == 0,
                    ENeighborArea.OnTop => dx + dy == 0,
                    ENeighborArea.Front => dx == 0 && local.y < 0,
                    _ => dx + dy == 1,
                };
                if (hit) return true;
            }
            return false;
        }

        /// <summary>격자에서의 칸 차이를 돌리기 전 기물 기준으로 바꾼다.</summary>
        /// <param name="offset">격자에서의 칸 차이</param>
        /// <param name="rotation">시계 방향 90° 단계</param>
        /// <returns>기물 기준 칸 차이 (y가 작을수록 기물 앞)</returns>
        private static Vector2Int ToLocal(Vector2Int offset, int rotation)
        {
            for (int i = 0; i < rotation; i++) offset = new Vector2Int(offset.y, -offset.x);
            return offset;
        }

        /// <summary>스탯 값에 배율을 곱한 새 줄을 만든다.</summary>
        /// <param name="stat">원래 스탯</param>
        /// <param name="scale">배율</param>
        /// <returns>곱한 스탯</returns>
        private static StatModifier Scale(StatModifier stat, double scale)
        {
            return new StatModifier(stat.Type, stat.ModType, stat.Value * scale);
        }

        /// <summary>기물에 판마다 쌓이는 규칙이나 능력이 있는지 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <returns>있는지</returns>
        private static bool HasGrowing(WagonPartData data)
        {
            foreach (PieceRule rule in data.Rules) if (rule.CountsRounds) return true;
            foreach (PieceAbility ability in data.Abilities) foreach (AbilityEffect effect in ability.Effects) if (effect.CountsRounds) return true;
            return false;
        }

        /// <summary>칸이 격자 안인지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>안인지</returns>
        private bool InGrid(Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.x < GridSize.x && cell.y < GridSize.y;
        }

        /// <summary>칸의 상하좌우에 바닥이 있는지 확인한다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <param name="ignore">없는 셈 칠 판자</param>
        /// <returns>맞닿는지</returns>
        private bool TouchesDeck(Vector2Int cell, PlacedPart ignore)
        {
            return IsDeck(cell + Vector2Int.up, ignore) || IsDeck(cell + Vector2Int.down, ignore) || IsDeck(cell + Vector2Int.left, ignore) || IsDeck(cell + Vector2Int.right, ignore);
        }

        /// <summary>판자를 빼도 남은 판자가 모두 차대와 이어져 있는지 넓이 우선으로 확인한다.</summary>
        /// <param name="removed">뺄 판자</param>
        /// <returns>이어져 있는지</returns>
        private bool StaysConnected(PlacedPart removed)
        {
            HashSet<Vector2Int> deck = new HashSet<Vector2Int>(chassis);
            foreach (PlacedPart part in placed)
            {
                if (part == removed || part.Data.Kind != EWagonPartKind.Plank) continue;
                foreach (Vector2Int offset in part.Cells) deck.Add(part.Position + offset);
            }
            HashSet<Vector2Int> reached = new HashSet<Vector2Int>(chassis);
            Queue<Vector2Int> queue = new Queue<Vector2Int>(chassis);
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = cell + step;
                    if (deck.Contains(next) && reached.Add(next)) queue.Enqueue(next);
                }
            }
            return reached.Count == deck.Count;
        }
    }
}
