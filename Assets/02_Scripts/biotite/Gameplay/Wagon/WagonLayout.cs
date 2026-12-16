using System.Collections.Generic;
using System;
using Items;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 마차 조립 모델: 기본 차대와 판자가 바닥층, 나머지는 바닥 위에 겹치지 않게 놓고(같은 기물 위면 레벨업, 성은 마차에 하나만), 기물마다 걸린 규칙을 계산한다 (y는 뒤쪽)
    public class WagonLayout
    {
        public const int MAX_LEVEL = 5;   // 겹쳐 올릴 수 있는 최대 레벨

        private readonly HashSet<Vector2Int> chassis = new HashSet<Vector2Int>();   // 뗄 수 없는 기본 바닥
        private readonly List<PlacedPart> placed = new List<PlacedPart>();
        private readonly List<StoredPart> storage = new List<StoredPart>();

        public Vector2Int GridSize { get; }
        public Vector2Int DriverCell { get; }   // 처음 차대의 가운데 칸, 모형 위치의 기준
        public IReadOnlyCollection<Vector2Int> Chassis => chassis;
        public IReadOnlyList<PlacedPart> Placed => placed;
        public IReadOnlyList<StoredPart> Storage => storage;

        private static readonly ETrait[] FirstTraits = { ETrait.WideReach, ETrait.LevelUp, ETrait.PowerUp };   // 다른 규칙의 범위·수치를 바꿔 먼저 거는 동작
        private readonly List<EquipmentStat> ruleBuffer = new List<EquipmentStat>();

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
            foreach (PlacedPart part in new List<PlacedPart>(placed))
            {
                foreach (PieceRule rule in part.Data.Rules)
                {
                    if (!(rule is TransformRule transform) || part.Growth <= transform.Rounds) continue;
                    WagonPartData result = transform.Result != null ? transform.Result : pick(transform.RandomGrade);
                    if (result != null) Replace(part, null, result);
                    break;
                }
            }
            foreach (FusionRecipe recipe in recipes) while (TryFuse(recipe)) { }
            NotifyChanged();
        }

        /// <summary>그 합체의 재료가 맞닿아 있으면 하나로 합친다.</summary>
        /// <param name="recipe">합체</param>
        /// <returns>합쳤는지</returns>
        private bool TryFuse(FusionRecipe recipe)
        {
            foreach (PlacedPart part in placed)
            {
                if (part.IsLocked || part.Data != recipe.First) continue;
                foreach (PlacedPart other in placed)
                {
                    if (other == part || other.IsLocked || other.Data != recipe.Second || !IsInArea(part, other, ENeighborArea.Adjacent)) continue;
                    Replace(part, other, recipe.Result);
                    return true;
                }
            }
            return false;
        }

        /// <summary>기물을 빼고 그 자리에 새 기물을 놓는다 (레벨은 낮은 쪽을 따르고, 자리가 안 맞으면 창고로 보낸다).</summary>
        /// <param name="part">바뀔 기물</param>
        /// <param name="other">같이 쓸 재료, 없으면 null</param>
        /// <param name="result">새 기물</param>
        private void Replace(PlacedPart part, PlacedPart other, WagonPartData result)
        {
            placed.Remove(part);
            if (other != null) placed.Remove(other);
            PlacedPart made = new PlacedPart(result, part.Position, part.Rotation) { Level = other != null ? Mathf.Min(part.Level, other.Level) : part.Level };
            foreach (EquipmentStat stat in part.Boosts.Run) made.Boosts.AddRun(stat);
            if (other != null) foreach (EquipmentStat stat in other.Boosts.Run) made.Boosts.AddRun(stat);
            foreach (PlacedPart spot in new[] { part, other })
            {
                for (int i = 0; spot != null && i < 4; i++)
                {
                    if (!CanPlace(result, spot.Position, spot.Rotation + i)) continue;
                    made.Position = spot.Position;
                    made.Rotation = (spot.Rotation + i) % 4;
                    placed.Add(made);
                    return;
                }
            }
            storage.Add(new StoredPart(made));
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

        /// <summary>그 스탯이 마차나 공격이 아니라 기물 몸에 남는 것인지 확인한다 (최대 체력·가시·폭발 피해).</summary>
        /// <param name="type">스탯</param>
        /// <returns>기물에 남는지</returns>
        public static bool IsPartStat(EStatType type)
        {
            return type == EStatType.MaxHp || type == EStatType.Thorns || type == EStatType.BlastDamage;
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
                part.Model = null;
            }
            foreach (ETrait trait in FirstTraits) ApplyTraits(rule => rule.Trait == trait);
            foreach (PlacedPart part in placed) if (HasTrait(part.Data, ETrait.Mimic)) part.Model = FindModel(part);
            ApplyTraits(rule => Array.IndexOf(FirstTraits, rule.Trait) < 0);
            foreach (PlacedPart part in placed) RefreshPartStats(part);
        }

        /// <summary>조건에 맞는 특수 동작 규칙을 받을 기물에 건다.</summary>
        /// <param name="match">걸 규칙인지 확인하는 함수</param>
        private void ApplyTraits(Predicate<TraitRule> match)
        {
            foreach (PlacedPart giver in placed)
            {
                if (giver.IsBroken) continue;
                foreach (PieceRule rule in RulesOf(giver))
                {
                    if (!(rule is TraitRule trait) || !match(trait)) continue;
                    double value = trait.Evaluate(this, giver);
                    if (value == 0d && trait.IsCounted) continue;
                    foreach (PlacedPart receiver in placed) if (rule.Affects(giver, receiver)) receiver.Traits.Add(trait, value, giver);
                }
            }
        }

        /// <summary>규칙·강화에서 기물 몸에 남는 스탯을 모아 최대 체력·가시·폭발 피해를 정한다.</summary>
        /// <param name="part">놓인 기물</param>
        private void RefreshPartStats(PlacedPart part)
        {
            ruleBuffer.Clear();
            GetReceivedBonuses(part, ruleBuffer);
            part.Boosts.AppendTo(ruleBuffer);
            foreach (EquipmentStat stat in part.Data.Stats) if (stat.Type != EStatType.MaxHp) ruleBuffer.Add(Scale(stat, part.Power));
            double bonus = 0d;
            double rate = 1d;
            double thorns = 0d;
            double thornsRate = 1d;
            double blast = 1d;
            foreach (EquipmentStat stat in ruleBuffer)
            {
                bool flat = stat.ModType == EStatModType.Flat;
                if (stat.Type == EStatType.MaxHp && flat) bonus += stat.Value;
                else if (stat.Type == EStatType.MaxHp) rate += stat.Value;
                else if (stat.Type == EStatType.Thorns && flat) thorns += stat.Value;
                else if (stat.Type == EStatType.Thorns) thornsRate += stat.Value;
                else if (stat.Type == EStatType.BlastDamage) blast += stat.Value;
            }
            part.HpBonus = bonus;
            part.HpRate = Math.Max(0.1d, rate);
            part.Thorns = thorns * thornsRate;
            part.BlastRate = Math.Max(0d, blast);
        }

        /// <summary>따라 할 기물을 찾는다: 맞닿은 기물 중 가장 비싼 것 (성·판자와 따라 하는 기물은 제외, 막사는 막사만 따라 한다).</summary>
        /// <param name="part">따라 하는 기물</param>
        /// <returns>따라 할 기물, 없으면 null</returns>
        private PlacedPart FindModel(PlacedPart part)
        {
            PlacedPart model = null;
            foreach (PlacedPart other in placed)
            {
                if (other.Data.Kind == EWagonPartKind.Plank || other.Data.Kind == EWagonPartKind.Castle || HasTrait(other.Data, ETrait.Mimic)) continue;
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

        /// <summary>기물이 그 동작을 거는 규칙을 가졌는지 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <param name="trait">특수 동작</param>
        /// <returns>가졌는지</returns>
        private static bool HasTrait(WagonPartData data, ETrait trait)
        {
            foreach (PieceRule rule in data.Rules) if (rule is TraitRule item && item.Trait == trait) return true;
            return false;
        }

        /// <summary>그 기물을 target 위에 겹쳐 레벨을 올릴 수 있는지 확인한다.</summary>
        /// <param name="data">겹칠 기물</param>
        /// <param name="target">밑에 있는 놓인 기물, 없으면 null</param>
        /// <returns>겹칠 수 있는지 (같은 기물, 판자 아님, 최대 레벨 아님)</returns>
        public bool CanMerge(WagonPartData data, PlacedPart target)
        {
            return target != null && target.Data == data && data.Kind != EWagonPartKind.Plank && target.Level < MAX_LEVEL;
        }

        /// <summary>그 기물과 합칠 수 있는 놓인 기물을 모은다 (같은 기물이거나 합체 재료).</summary>
        /// <param name="data">합칠 기물</param>
        /// <param name="recipes">합체 목록</param>
        /// <returns>합칠 수 있는 놓인 기물</returns>
        public List<PlacedPart> GetMergeable(WagonPartData data, IReadOnlyList<FusionRecipe> recipes)
        {
            List<PlacedPart> result = new List<PlacedPart>();
            foreach (PlacedPart part in placed)
            {
                bool mergeable = CanMerge(data, part);
                foreach (FusionRecipe recipe in recipes) mergeable |= recipe.Matches(data, part.Data);
                if (mergeable) result.Add(part);
            }
            return result;
        }

        /// <summary>창고 기물을 같은 놓인 기물 위에 겹쳐 레벨과 강화를 더한다 (최대 레벨까지).</summary>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <param name="target">밑에 있는 놓인 기물</param>
        /// <returns>올렸는지</returns>
        public bool TryMergeFromStorage(int storageIndex, PlacedPart target)
        {
            if (storageIndex < 0 || storageIndex >= storage.Count || !CanMerge(storage[storageIndex].Data, target)) return false;
            StoredPart stored = storage[storageIndex];
            storage.RemoveAt(storageIndex);
            Absorb(target, stored.Level, stored.Boosts);
            NotifyChanged();
            return true;
        }

        /// <summary>놓인 기물을 같은 놓인 기물 위로 옮겨 합치고 레벨과 판 끝까지 남는 강화를 더한다 (최대 레벨까지).</summary>
        /// <param name="part">옮길 기물</param>
        /// <param name="target">밑에 있는 놓인 기물</param>
        /// <returns>합쳤는지</returns>
        public bool TryMergePlaced(PlacedPart part, PlacedPart target)
        {
            if (part == target || !placed.Contains(part) || !CanMerge(part.Data, target)) return false;
            placed.Remove(part);
            Absorb(target, part.Level, part.Boosts.Run);
            NotifyChanged();
            return true;
        }

        /// <summary>겹친 기물의 레벨(최대 레벨까지)과 강화를 밑의 기물에 더한다 (행운 규칙이 있으면 하나 더 오를 수 있다).</summary>
        /// <param name="target">밑에 있는 놓인 기물</param>
        /// <param name="level">겹친 기물 레벨</param>
        /// <param name="boosts">겹친 기물의 강화</param>
        private void Absorb(PlacedPart target, int level, IReadOnlyList<EquipmentStat> boosts)
        {
            if (UnityEngine.Random.value < SumTrait(ETrait.MergeLuck)) level++;
            target.Level = Mathf.Min(MAX_LEVEL, target.Level + level);
            foreach (EquipmentStat stat in boosts) target.Boosts.AddRun(stat);
        }

        /// <summary>놓인 성을 찾는다.</summary>
        /// <returns>성, 없으면 null</returns>
        public PlacedPart GetCastle()
        {
            return placed.Find(part => part.Data.Kind == EWagonPartKind.Castle);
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
            PlacedPart replaced = data.Kind == EWagonPartKind.Castle && ignore == null ? GetCastle() : null;   // 새 성을 놓으면 창고로 돌아갈 성
            if (replaced != null && replaced.Data == data) return false;   // 같은 성은 겹쳐서 레벨만 올린다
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
                if (occupant != null && occupant != ignore && occupant != replaced) return false;
            }
            return !plank || touchesDeck;
        }

        /// <summary>창고의 기물을 레벨·성장·강화를 지켜 격자에 놓는다.</summary>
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
            if (data.Kind == EWagonPartKind.Castle) ReturnCastle();
            PlacedPart part = new PlacedPart(data, position, rotation) { Level = stored.Level, Growth = stored.Growth };
            foreach (EquipmentStat stat in stored.Boosts) part.Boosts.AddRun(stat);
            placed.Add(part);
            NotifyChanged();
            return true;
        }

        /// <summary>창고를 거치지 않고 기물을 그 자리·레벨과 쌓인 상태로 놓는다.</summary>
        /// <param name="piece">놓을 기물</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="level">레벨</param>
        /// <param name="growth">성장 횟수 (1보다 작으면 1)</param>
        /// <param name="keptShield">다음 대결로 가져갈 보호막</param>
        /// <param name="boosts">판이 끝날 때까지 남는 강화, 없으면 null</param>
        /// <returns>놓았는지</returns>
        public bool TryRestore(WagonPartData piece, Vector2Int position, int rotation, int level, int growth = 1, double keptShield = 0d, IReadOnlyList<EquipmentStat> boosts = null)
        {
            if (!CanPlace(piece, position, rotation)) return false;
            if (piece.Kind == EWagonPartKind.Castle && GetCastle() != null) return false;
            PlacedPart part = new PlacedPart(piece, position, rotation) { Level = Mathf.Clamp(level, 1, MAX_LEVEL), Growth = Mathf.Max(1, growth), KeptShield = keptShield };
            if (boosts != null) foreach (EquipmentStat stat in boosts) part.Boosts.AddRun(stat);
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

        /// <summary>놓인 기물을 떼어 레벨·성장·강화를 지킨 채 창고로 돌려보낸다.</summary>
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

        /// <summary>기물 스탯을 레벨과 능력 수치 증가에 맞춰 모은다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우고 채운다)</param>
        public void GetPieceStats(PlacedPart part, List<EquipmentStat> result)
        {
            result.Clear();
            foreach (EquipmentStat stat in part.Data.Stats) result.Add(Scale(stat, part.Power));
        }

        /// <summary>능력으로 쌓인 강화와 레벨 공격력(포탑·성·막사는 레벨마다 +50%)을 더한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendBoostStats(PlacedPart part, List<EquipmentStat> result)
        {
            part.Boosts.AppendTo(result);
            if (part.EffectiveLevel <= 1) return;
            EWagonPartKind kind = part.Data.Kind;
            if (kind == EWagonPartKind.Turret || kind == EWagonPartKind.Castle || kind == EWagonPartKind.Barracks) result.Add(new EquipmentStat(EStatType.Attack, EStatModType.PercentAdd, part.LevelScale - 1d));
        }

        /// <summary>그 기물이 남은 기물의 규칙에서 받는 스탯을 모은다 (자기 규칙도 포함).</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="result">받는 스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedBonuses(PlacedPart part, List<EquipmentStat> result)
        {
            foreach (PlacedPart giver in placed)
            {
                if (giver.IsBroken) continue;
                foreach (PieceRule rule in RulesOf(giver))
                {
                    if (!(rule is StatRule stat) || !rule.Affects(giver, part)) continue;
                    EquipmentStat line = stat.Evaluate(this, giver);
                    if (line.Value != 0d) result.Add(line);
                }
            }
        }

        /// <summary>놓인 기물이 이번 판에 주는 골드를 더한다 (레벨을 반영하고, 부서지면 안 주는 기물은 뺀다).</summary>
        /// <returns>골드 (반올림)</returns>
        public double GetRoundGold()
        {
            double gold = 0d;
            foreach (PlacedPart part in placed) if (!part.IsBroken || !part.Data.GoldNeedsIntact) gold += part.Data.RoundGold * part.LevelScale + part.Traits.Sum(ETrait.RoundGold);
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

        /// <summary>칸이 준 기물의 보너스 범위 안에 있는지 확인한다.</summary>
        /// <param name="giver">보너스를 주는 기물</param>
        /// <param name="cell">격자 칸</param>
        /// <param name="area">범위 (자기 자신·마차 전체 제외)</param>
        /// <returns>범위 안인지</returns>
        public static bool ReachesCell(PlacedPart giver, Vector2Int cell, ENeighborArea area)
        {
            if (area == ENeighborArea.Adjacent && giver.Traits.Has(ETrait.WideReach)) area = ENeighborArea.Around;
            foreach (Vector2Int offset in giver.Cells)
            {
                Vector2Int from = giver.Position + offset;
                int dx = Mathf.Abs(cell.x - from.x);
                int dy = Mathf.Abs(cell.y - from.y);
                bool hit = area switch
                {
                    ENeighborArea.Around => dx <= 1 && dy <= 1,
                    ENeighborArea.Row => cell.y == from.y,
                    ENeighborArea.OnTop => dx + dy == 0,
                    ENeighborArea.Front => cell.x == from.x && cell.y < from.y,
                    _ => dx + dy == 1,
                };
                if (hit) return true;
            }
            return false;
        }

        /// <summary>놓인 성을 떼어 레벨·강화를 지킨 채 창고로 돌려보낸다.</summary>
        private void ReturnCastle()
        {
            PlacedPart castle = GetCastle();
            if (castle == null) return;
            placed.Remove(castle);
            storage.Add(new StoredPart(castle));
        }

        /// <summary>스탯 값에 배율을 곱한 새 줄을 만든다.</summary>
        /// <param name="stat">원래 스탯</param>
        /// <param name="scale">배율</param>
        /// <returns>곱한 스탯</returns>
        private static EquipmentStat Scale(EquipmentStat stat, double scale)
        {
            return new EquipmentStat(stat.Type, stat.ModType, stat.Value * scale);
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
