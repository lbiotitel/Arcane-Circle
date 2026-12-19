using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 종족의 이동 요새를 조립하고 간 거리만큼 걷게 한다 (타이틀 배경과 종족 선택이 함께 쓴다)
    public class FortressModel : MonoBehaviour
    {
        private const float RAIL_INSET = 0.5f - 1f / 12f;   // 칸 가운데에서 난간까지 거리 (칸)
        private const float TOWER_SCALE = 2.2f;             // 타워만 보이니 크게 세우는 비율

        private static readonly Vector2Int DeckSize = new Vector2Int(3, 4);   // 바닥 가로·세로 칸 수

        private FortressData fortress;
        private Transform body;
        private FortressDrive drive;
        private float traveled;   // 지금까지 간 거리 (m)

        /// <summary>종족의 요새를 빈 바닥으로 조립한다.</summary>
        /// <param name="faction">요새를 보일 종족</param>
        public void Build(FactionData faction)
        {
            fortress = faction.Fortress;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            BuildDeck();
            BuildFortress();
        }

        /// <summary>바닥 가운데에 타워를 크게 세운다.</summary>
        /// <param name="model">타워 모형</param>
        public void PlaceTower(GameObject model)
        {
            Transform tower = Spawn(model, Vector3.up * fortress.DeckTop, 0f);
            tower.localScale *= TOWER_SCALE;
        }

        /// <summary>간 거리만큼 다리를 움직이고 걸음에 맞춰 몸통을 오르내린다.</summary>
        /// <param name="step">이번에 간 거리 (m)</param>
        public void Advance(float step)
        {
            traveled += step;
            drive.Advance(step);
            float bounce = Mathf.Abs(Mathf.Sin(traveled / (fortress.CycleLength * 0.5f) * Mathf.PI)) * fortress.BodyBounce;
            body.localPosition = Vector3.up * (bounce + drive.Lift);
        }

        /// <summary>바닥 칸을 깔고 앞을 뺀 바깥 변에 난간을 두른다.</summary>
        private void BuildDeck()
        {
            Vector2 center = (Vector2)(DeckSize - Vector2Int.one) * 0.5f;
            float bottom = fortress.DeckTop - FortressData.HeightOf(fortress.DeckModel);
            for (int x = 0; x < DeckSize.x; x++)
            {
                for (int y = 0; y < DeckSize.y; y++)
                {
                    Vector3 cell = new Vector3(x - center.x, 0f, y - center.y);
                    Spawn(fortress.DeckModel, cell * RunnerWagon.CELL_SIZE + Vector3.up * bottom, 0f);
                    if (fortress.RailModel == null) continue;
                    if (x == 0) SpawnRail(cell + Vector3.left * RAIL_INSET, 90f);
                    if (x == DeckSize.x - 1) SpawnRail(cell + Vector3.right * RAIL_INSET, 90f);
                    if (y == 0) SpawnRail(cell + Vector3.back * RAIL_INSET, 0f);
                }
            }
        }

        /// <summary>바닥 윗면에 난간 하나를 세운다.</summary>
        /// <param name="cell">난간 자리 (칸 단위)</param>
        /// <param name="angle">돌릴 각도 (도)</param>
        private void SpawnRail(Vector3 cell, float angle)
        {
            Spawn(fortress.RailModel, cell * RunnerWagon.CELL_SIZE + Vector3.up * fortress.DeckTop, angle);
        }

        /// <summary>바닥 아래 몸통과 앞뒤 장식, 다리나 바퀴를 단다.</summary>
        private void BuildFortress()
        {
            Vector2 half = (Vector2)DeckSize * (RunnerWagon.CELL_SIZE * 0.5f);
            float bottom = fortress.DeckTop - FortressData.HeightOf(fortress.DeckModel) - FortressData.HeightOf(fortress.HullModel);
            Spawn(fortress.HullModel, Vector3.up * bottom, 0f);
            if (fortress.FrontModel != null) Spawn(fortress.FrontModel, new Vector3(0f, bottom, half.y - FortressData.BoundsOf(fortress.FrontModel).min.z), 0f);
            if (fortress.BackModel != null) Spawn(fortress.BackModel, new Vector3(0f, bottom, -half.y - FortressData.BoundsOf(fortress.BackModel).max.z), 0f);
            GameObject root = new GameObject("Drive");
            root.transform.SetParent(body, false);
            drive = FortressDrive.Attach(root, fortress);
            drive.Init(fortress, transform, Rect.MinMaxRect(-half.x, -half.y, half.x, half.y), 0f);
        }

        /// <summary>몸통 아래에 모형 하나를 세운다.</summary>
        /// <param name="model">모형</param>
        /// <param name="position">몸통 로컬 위치 (m)</param>
        /// <param name="angle">돌릴 각도 (도)</param>
        /// <returns>세운 모형</returns>
        private Transform Spawn(GameObject model, Vector3 position, float angle)
        {
            Transform spawned = Instantiate(model, body).transform;
            spawned.localPosition = position;
            spawned.localRotation = Quaternion.Euler(0f, angle, 0f);
            return spawned;
        }
    }
}
