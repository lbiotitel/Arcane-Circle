using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 이동 요새를 만든다: 바닥·판자·난간을 깔고 몸통과 앞뒤 장식, 다리나 큰 바퀴, 옆문을 단다 (움직이지 않고 만든 것만 돌려준다)
    public class FortressBuilder
    {
        private const float CELL_SIZE = WagonGrid.CELL_SIZE;
        private const float SIT_CLEARANCE = 0.03f;    // 앉았을 때 몸통과 땅 사이 틈 (m)

        private static readonly Vector2Int[] railSides = { Vector2Int.left, Vector2Int.right, Vector2Int.up };   // 난간을 놓을 변 (좌·우·뒤, 앞은 시야를 위해 비움)
        private const float RAIL_INSET = 0.5f - 1f / 12f;   // 칸 가운데에서 난간까지 거리 (칸)

        private const float GATE_MIN_WIDTH = 0.65f;   // 어깨 사이가 이보다 좁으면 어깨 밑으로 낸다 (m)
        private const float GATE_OVERLAP = 0.1f;      // 어깨 밑 문틀이 어깨에 묻혀도 되는 높이 (m)
        private const float GATE_RAMP = 0.3f;         // 발판이 어깨·바퀴 바깥으로 더 나오는 길이 (m)

        private FortressData data;     // 지금 만드는 요새
        private WagonLayout layout;    // 지금 만드는 조립 모델
        private Transform root;        // 만든 모형의 부모

        /// <summary>조립 모델의 바닥에 맞춰 요새 전체를 만든다 (기물은 만들지 않는다).</summary>
        /// <param name="fortress">요새 겉모습</param>
        /// <param name="wagonLayout">마차 조립 모델</param>
        /// <param name="parent">만든 모형의 부모</param>
        /// <param name="wagon">마차 루트, 발이 디딜 땅의 기준</param>
        /// <param name="frontSide">상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)</param>
        /// <param name="traveled">지금까지 간 거리 (m)</param>
        /// <returns>만든 요새</returns>
        public FortressFrame Build(FortressData fortress, WagonLayout wagonLayout, Transform parent, Transform wagon, float frontSide, float traveled)
        {
            data = fortress;
            layout = wagonLayout;
            root = parent;
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>(layout.Board.Chassis);
            foreach (Vector2Int cell in layout.Board.Chassis) BuildDeckTile(cell);
            List<(PlacedPart part, Transform model)> planks = new List<(PlacedPart part, Transform model)>();
            foreach (PlacedPart part in layout.Placed)
            {
                if (part.Data.Kind != EWagonPartKind.Plank) continue;
                foreach (Vector2Int offset in part.Cells) cells.Add(part.Position + offset);
                BuildPlank(part, planks);
            }
            BuildRails(cells);
            (Rect deck, float reach) = Measure(cells);
            float bottom = data.DeckTop - FortressData.HeightOf(data.DeckModel) - FortressData.HeightOf(data.HullModel);
            BuildHull(deck, bottom);
            return new FortressFrame(deck, reach, bottom - SIT_CLEARANCE, BuildDrive(deck, wagon, traveled), BuildGate(deck, bottom, frontSide), planks);
        }

        /// <summary>바닥 한 칸을 깐다.</summary>
        /// <param name="cell">바닥 칸</param>
        /// <returns>만든 바닥</returns>
        private Transform BuildDeckTile(Vector2Int cell)
        {
            return SpawnTrim(data.DeckModel, CellToLocal(cell, data.DeckTop - FortressData.HeightOf(data.DeckModel)), 0f);
        }

        /// <summary>판자 모형을 차지 칸 가운데에 회전에 맞춰 깔고, 모형이 없으면 칸마다 기본 바닥을 깐다.</summary>
        /// <param name="part">놓인 판자</param>
        /// <param name="planks">만든 판자를 넣을 목록</param>
        private void BuildPlank(PlacedPart part, List<(PlacedPart part, Transform model)> planks)
        {
            GameObject model = part.Data.Model;
            if (model == null)
            {
                foreach (Vector2Int offset in part.Cells) planks.Add((part, BuildDeckTile(part.Position + offset)));
                return;
            }
            Vector2 center = part.Position + new Vector2(part.Size.x - 1, part.Size.y - 1) * 0.5f;
            planks.Add((part, SpawnTrim(model, CellToLocal(center, data.DeckTop - FortressData.HeightOf(model)), 90f * part.Rotation)));
        }

        /// <summary>바닥 바깥 테두리(앞쪽 변 제외)에 난간을 놓는다.</summary>
        /// <param name="cells">바닥 칸 전부</param>
        private void BuildRails(HashSet<Vector2Int> cells)
        {
            foreach (Vector2Int cell in cells)
                foreach (Vector2Int side in railSides)
                    if (!cells.Contains(cell + side)) SpawnTrim(data.RailModel, CellToLocal(cell + (Vector2)side * RAIL_INSET, data.DeckTop), side.x != 0 ? 90f : 0f);
        }

        /// <summary>바닥 바깥 둘레와 마부 자리에서 바닥 끝까지 거리를 잰다.</summary>
        /// <param name="cells">바닥 칸 전부</param>
        /// <returns>둘레 (x는 좌우, y는 앞뒤, m)와 거리 (m)</returns>
        private (Rect deck, float reach) Measure(HashSet<Vector2Int> cells)
        {
            float front = float.MinValue, back = float.MaxValue, left = float.MaxValue, right = float.MinValue, reach = 0f;
            foreach (Vector2Int cell in cells)
            {
                Vector3 local = CellToLocal(cell, 0f);
                front = Mathf.Max(front, local.z);
                back = Mathf.Min(back, local.z);
                left = Mathf.Min(left, local.x);
                right = Mathf.Max(right, local.x);
                reach = Mathf.Max(reach, new Vector2(local.x, local.z).magnitude);
            }
            float half = CELL_SIZE * 0.5f;
            return (Rect.MinMaxRect(left - half, back - half, right + half, front + half), reach + half);
        }

        /// <summary>기본 차대 아래에 몸통을, 바닥 앞뒤 끝에 장식을 단다.</summary>
        /// <param name="deck">바닥 바깥 둘레 (x는 좌우, y는 앞뒤, m)</param>
        /// <param name="bottom">몸통 아래 높이 (m)</param>
        private void BuildHull(Rect deck, float bottom)
        {
            SpawnTrim(data.HullModel, Vector3.up * bottom, 0f);
            if (data.FrontModel != null) SpawnTrim(data.FrontModel, new Vector3(deck.center.x, bottom, deck.yMax - FortressData.BoundsOf(data.FrontModel).min.z), 0f);
            if (data.BackModel != null) SpawnTrim(data.BackModel, new Vector3(deck.center.x, bottom, deck.yMin - FortressData.BoundsOf(data.BackModel).max.z), 0f);
        }

        /// <summary>양옆에 다리나 큰 바퀴, 수정을 단다.</summary>
        /// <param name="deck">바닥 바깥 둘레 (x는 좌우, y는 앞뒤, m)</param>
        /// <param name="wagon">마차 루트</param>
        /// <param name="traveled">지금까지 간 거리 (m)</param>
        /// <returns>요새를 움직이는 것</returns>
        private FortressDrive BuildDrive(Rect deck, Transform wagon, float traveled)
        {
            GameObject item = new GameObject("Drive");
            item.transform.SetParent(root, false);
            FortressDrive drive = FortressDrive.Attach(item, data);
            drive.Init(data, wagon, deck, traveled);
            return drive;
        }

        /// <summary>상대 쪽 옆면 밑, 어깨 사이 가장 넓은 틈에 문을 자리에 맞춰 줄여 세우고 다리 바깥까지 발판을 잇는다.</summary>
        /// <param name="deck">바닥 바깥 둘레 (x는 좌우, y는 앞뒤, m)</param>
        /// <param name="bottom">몸통 아래 높이 (m)</param>
        /// <param name="side">상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)</param>
        /// <returns>만든 문</returns>
        private FortressGate BuildGate(Rect deck, float bottom, float side)
        {
            Bounds shoulder = FortressData.BoundsOf(data.ShoulderModel);
            Vector3 size = FortressData.BoundsOf(data.GateModel).size;
            float spacing = (deck.height - data.ShoulderInset * 2f) / (data.Pairs - 1);
            float gap = spacing - shoulder.size.z;
            bool under = gap < GATE_MIN_WIDTH;   // 어깨 사이가 좁으면 어깨 밑으로 낮게 낸다
            float width = under ? 1f : Mathf.Min(1f, gap / size.x);
            float height = under ? Mathf.Min(1f, (data.HipHeight - shoulder.extents.y - bottom + GATE_OVERLAP) / size.y) : 1f;
            float wall = side * FortressData.BoundsOf(data.HullModel).extents.x;
            float edge = side < 0f ? deck.xMin : deck.xMax;
            float z = deck.center.y + (data.Pairs % 2 == 0 ? 0f : spacing * 0.5f);
            float length = Mathf.Abs(edge - wall) + (data.ThighModel != null ? shoulder.size.x : data.LimbSpan) + GATE_RAMP;

            Transform frame = SpawnTrim(data.GateModel, new Vector3(wall, bottom, z), 90f * side);
            frame.localScale = new Vector3(width, height, 1f);
            Bounds door = FortressData.BoundsOf(data.GateDoorModel);
            Transform doorPivot = AddPivot(frame, "Door", Vector3.up * door.max.y, data.GateDoorModel, Vector3.down * door.max.y);
            Bounds ramp = FortressData.BoundsOf(data.GateRampModel);
            Transform rampPivot = AddPivot(frame, "Ramp", Vector3.zero, data.GateRampModel, Vector3.back * ramp.min.z * (length / ramp.size.z));
            rampPivot.GetChild(0).localScale = new Vector3(1f, 1f, length / ramp.size.z);
            FortressGate gate = frame.gameObject.AddComponent<FortressGate>();
            gate.Init(doorPivot, rampPivot, length);
            return gate;
        }

        /// <summary>문에서 움직일 부분의 축을 만들고 그 아래에 모형을 단다.</summary>
        /// <param name="frame">문틀</param>
        /// <param name="pivotName">이름</param>
        /// <param name="position">문틀 기준 축 위치</param>
        /// <param name="model">모형 프리팹</param>
        /// <param name="offset">축 기준 모형 위치</param>
        /// <returns>축</returns>
        private static Transform AddPivot(Transform frame, string pivotName, Vector3 position, GameObject model, Vector3 offset)
        {
            Transform pivot = new GameObject(pivotName).transform;
            pivot.SetParent(frame, false);
            pivot.localPosition = position;
            Object.Instantiate(model, pivot).transform.localPosition = offset;
            return pivot;
        }

        /// <summary>장식 모형 하나를 만든 모형 아래에 놓는다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <param name="position">차체 로컬 위치</param>
        /// <param name="yaw">y축 회전 (도)</param>
        /// <returns>만든 모형</returns>
        private Transform SpawnTrim(GameObject model, Vector3 position, float yaw)
        {
            Transform instance = Object.Instantiate(model, root).transform;
            instance.localPosition = position;
            instance.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return instance;
        }

        /// <summary>격자 칸을 지금 조립 모델 기준 차체 로컬 위치로 바꾼다.</summary>
        /// <param name="cell">격자 칸 (소수 가능)</param>
        /// <param name="height">높이 (m)</param>
        /// <returns>차체 로컬 위치</returns>
        private Vector3 CellToLocal(Vector2 cell, float height)
        {
            return WagonGrid.CellToLocal(layout, cell, height);
        }
    }
}
