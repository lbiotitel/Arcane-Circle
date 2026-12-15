using System.Collections.Generic;
using System;
using UnityEngine;

namespace WagonSystem
{
    // 마차 조립 모델: 기본 차대와 판자가 바닥층, 나머지는 바닥 위에 겹치지 않게 놓고(같은 부품 위면 레벨업, 성은 마차에 하나만), 범위별 이웃 보너스를 계산한다 (y는 뒤쪽)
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

        /// <summary>창고에 부품을 넣는다.</summary>
        /// <param name="data">넣을 부품</param>
        public void AddToStorage(WagonPartData data)
        {
            storage.Add(new StoredPart(data));
            OnChanged?.Invoke();
        }

        /// <summary>격자와 창고를 비우고 시작 부품을 창고에 넣는다.</summary>
        /// <param name="startParts">창고에 넣을 시작 부품</param>
        public void Reset(IEnumerable<WagonPartData> startParts)
        {
            placed.Clear();
            storage.Clear();
            foreach (WagonPartData data in startParts) storage.Add(new StoredPart(data));
            OnChanged?.Invoke();
        }

        /// <summary>성장형 보너스가 있는 놓인 부품의 성장 횟수를 하나씩 올린다.</summary>
        public void Grow()
        {
            bool changed = false;
            foreach (PlacedPart part in placed)
            {
                if (!HasGrowing(part.Data)) continue;
                part.Growth++;
                changed = true;
            }
            if (changed) OnChanged?.Invoke();
        }

        /// <summary>그 부품을 target 위에 겹쳐 레벨을 올릴 수 있는지 확인한다.</summary>
        /// <param name="data">겹칠 부품</param>
        /// <param name="target">밑에 있는 놓인 부품, 없으면 null</param>
        /// <returns>겹칠 수 있는지 (같은 부품, 판자 아님, 최대 레벨 아님)</returns>
        public bool CanMerge(WagonPartData data, PlacedPart target)
        {
            return target != null && target.Data == data && data.Kind != EWagonPartKind.Plank && target.Level < MAX_LEVEL;
        }

        /// <summary>창고 부품을 같은 놓인 부품 위에 겹쳐 레벨과 강화를 더한다 (최대 레벨까지).</summary>
        /// <param name="storageIndex">창고 칸 번호</param>
        /// <param name="target">밑에 있는 놓인 부품</param>
        /// <returns>올렸는지</returns>
        public bool TryMergeFromStorage(int storageIndex, PlacedPart target)
        {
            if (storageIndex < 0 || storageIndex >= storage.Count || !CanMerge(storage[storageIndex].Data, target)) return false;
            StoredPart stored = storage[storageIndex];
            storage.RemoveAt(storageIndex);
            Absorb(target, stored.Level, stored.Boosts);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>놓인 부품을 같은 놓인 부품 위로 옮겨 합치고 레벨과 판 끝까지 남는 강화를 더한다 (최대 레벨까지).</summary>
        /// <param name="part">옮길 부품</param>
        /// <param name="target">밑에 있는 놓인 부품</param>
        /// <returns>합쳤는지</returns>
        public bool TryMergePlaced(PlacedPart part, PlacedPart target)
        {
            if (part == target || !placed.Contains(part) || !CanMerge(part.Data, target)) return false;
            placed.Remove(part);
            Absorb(target, part.Level, part.Boosts.Run);
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>겹친 부품의 레벨(최대 레벨까지)과 강화를 밑의 부품에 더한다.</summary>
        /// <param name="target">밑에 있는 놓인 부품</param>
        /// <param name="level">겹친 부품 레벨</param>
        /// <param name="boosts">겹친 부품의 강화</param>
        private static void Absorb(PlacedPart target, int level, IReadOnlyList<EquipmentStat> boosts)
        {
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

        /// <summary>칸을 차지한 윗층 부품(판자가 아닌 부품)을 찾는다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>부품, 없으면 null</returns>
        public PlacedPart GetTopAt(Vector2Int cell)
        {
            foreach (PlacedPart part in placed)
            {
                if (part.Data.Kind != EWagonPartKind.Plank && part.Covers(cell)) return part;
            }
            return null;
        }

        /// <summary>칸의 윗층 부품, 없으면 그 칸의 판자를 찾는다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <returns>부품, 없으면 null</returns>
        public PlacedPart GetPartAt(Vector2Int cell)
        {
            PlacedPart top = GetTopAt(cell);
            if (top != null) return top;
            foreach (PlacedPart part in placed) if (part.Covers(cell)) return part;
            return null;
        }

        /// <summary>그 자리에 놓으면 모든 칸이 바닥 밖인지 확인한다 (놓인 부품을 꺼내려는 것으로 본다).</summary>
        /// <param name="data">부품</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="ignore">없는 셈 칠 판자, 없으면 null</param>
        /// <returns>모두 바닥 밖인지</returns>
        public bool IsOffDeck(WagonPartData data, Vector2Int position, int rotation, PlacedPart ignore = null)
        {
            foreach (Vector2Int offset in data.GetCells(rotation)) if (IsDeck(position + offset, ignore)) return false;
            return true;
        }

        /// <summary>부품을 그 자리·회전으로 놓을 수 있는지 확인한다.</summary>
        /// <param name="data">놓을 부품</param>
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

        /// <summary>창고의 부품을 레벨·성장·강화를 지켜 격자에 놓는다.</summary>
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
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>창고를 거치지 않고 부품을 그 자리·레벨로 놓는다.</summary>
        /// <param name="card">놓을 카드</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <param name="level">레벨</param>
        /// <returns>놓았는지</returns>
        public bool TryRestore(WagonPartData card, Vector2Int position, int rotation, int level)
        {
            if (!CanPlace(card, position, rotation)) return false;
            if (card.Kind == EWagonPartKind.Castle && GetCastle() != null) return false;
            placed.Add(new PlacedPart(card, position, rotation) { Level = Mathf.Clamp(level, 1, MAX_LEVEL) });
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>놓인 부품을 다른 자리·회전으로 옮긴다.</summary>
        /// <param name="part">옮길 부품</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="rotation">회전 단계</param>
        /// <returns>옮겼는지</returns>
        public bool TryMove(PlacedPart part, Vector2Int position, int rotation)
        {
            if (!placed.Contains(part) || !CanPlace(part.Data, position, rotation, part)) return false;
            part.Position = position;
            part.Rotation = rotation;
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>놓인 부품을 떼어 레벨·성장·강화를 지킨 채 창고로 돌려보낸다.</summary>
        /// <param name="part">뗄 부품</param>
        /// <returns>뗐는지 (위에 부품이 있거나 바닥이 끊기는 판자면 false)</returns>
        public bool TryUninstall(PlacedPart part)
        {
            if (!placed.Contains(part) || !CanLift(part)) return false;
            placed.Remove(part);
            storage.Add(new StoredPart(part));
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>부품을 들어 올릴 수 있는지 확인한다. 판자는 위에 부품이 없고, 빼도 바닥이 차대와 이어져 있어야 한다.</summary>
        /// <param name="part">들 부품</param>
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

        /// <summary>카드 스탯을 레벨에 맞춰 모은다.</summary>
        /// <param name="part">놓인 부품</param>
        /// <param name="result">스탯을 담을 목록 (비우고 채운다)</param>
        public void GetCardStats(PlacedPart part, List<EquipmentStat> result)
        {
            result.Clear();
            foreach (EquipmentStat stat in part.Data.Stats) result.Add(Scale(stat, part.LevelScale));
        }

        /// <summary>능력으로 쌓인 강화와 레벨 공격력(포탑·성·막사는 레벨마다 +50%)을 더한다.</summary>
        /// <param name="part">놓인 부품</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void AppendBoostStats(PlacedPart part, List<EquipmentStat> result)
        {
            part.Boosts.AppendTo(result);
            if (part.Level <= 1) return;
            EWagonPartKind kind = part.Data.Kind;
            if (kind == EWagonPartKind.Turret || kind == EWagonPartKind.Castle || kind == EWagonPartKind.Barracks) result.Add(new EquipmentStat(Stats.EStatType.Attack, Stats.EStatModType.PercentAdd, part.LevelScale - 1d));
        }

        /// <summary>그 부품이 범위 안 이웃에게서 받는 보너스 스탯을 준 부품의 레벨·성장 횟수에 맞춰 모은다 (부서진 부품은 주지 않는다).</summary>
        /// <param name="part">받는 부품</param>
        /// <param name="result">받는 스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedBonuses(PlacedPart part, List<EquipmentStat> result)
        {
            foreach (PlacedPart giver in placed)
            {
                if (giver == part || giver.IsBroken || giver.Data.Kind == EWagonPartKind.Plank) continue;
                foreach (NeighborBonus bonus in giver.Data.NeighborBonuses)
                {
                    if (bonus.TargetKind != part.Data.Kind || !IsInArea(giver, part, bonus.Area)) continue;
                    result.Add(Scale(bonus.Stat, giver.LevelScale * (bonus.Growing ? giver.Growth : 1)));
                }
            }
        }

        /// <summary>놓인 부품이 이번 판에 주는 골드를 더한다 (레벨을 반영하고, 부서지면 안 주는 부품은 뺀다).</summary>
        /// <returns>골드 (반올림)</returns>
        public double GetRoundGold()
        {
            double gold = 0d;
            foreach (PlacedPart part in placed) if (!part.IsBroken || !part.Data.GoldNeedsIntact) gold += part.Data.RoundGold * part.LevelScale;
            return Math.Round(gold);
        }

        /// <summary>받는 부품이 준 부품의 보너스 범위 안에 있는지 확인한다.</summary>
        /// <param name="giver">보너스를 주는 부품</param>
        /// <param name="receiver">받는 부품</param>
        /// <param name="area">범위</param>
        /// <returns>범위 안인지</returns>
        public static bool IsInArea(PlacedPart giver, PlacedPart receiver, ENeighborArea area)
        {
            if (area == ENeighborArea.All) return true;
            if (area == ENeighborArea.Self || giver == receiver) return area == ENeighborArea.Self && giver == receiver;
            foreach (Vector2Int giverOffset in giver.Cells)
            {
                Vector2Int g = giver.Position + giverOffset;
                foreach (Vector2Int receiverOffset in receiver.Cells)
                {
                    Vector2Int r = receiver.Position + receiverOffset;
                    int dx = Mathf.Abs(r.x - g.x);
                    int dy = Mathf.Abs(r.y - g.y);
                    bool hit = area switch
                    {
                        ENeighborArea.Around => dx <= 1 && dy <= 1,
                        ENeighborArea.Row => r.y == g.y,
                        ENeighborArea.Front => r.x == g.x && r.y < g.y,
                        _ => dx + dy == 1,
                    };
                    if (hit) return true;
                }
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

        /// <summary>부품에 성장형 이웃 보너스가 있는지 확인한다.</summary>
        /// <param name="data">부품</param>
        /// <returns>있는지</returns>
        private static bool HasGrowing(WagonPartData data)
        {
            foreach (NeighborBonus bonus in data.NeighborBonuses)
            {
                if (bonus.Growing) return true;
            }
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
