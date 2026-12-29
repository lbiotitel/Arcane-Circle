using System.Collections.Generic;
using UnityEngine;
using CastleSystem;

namespace UISystem
{
    // 대결을 마치면 합체될 재료끼리 금색 호와 불티로 잇는다
    public class FusionLinkView : MonoBehaviour
    {
        private const float LINK_HEIGHT = 0.6f;   // 호 양 끝의 바닥 위 높이 (m)
        private const float ARC_HEIGHT = 0.3f;    // 호 가운데가 더 솟는 높이 (m)
        private const int ARC_POINTS = 9;         // 호를 그리는 점 수

        [SerializeField] private CastleController castleController;
        [SerializeField] private LineRenderer linePrefab;   // 호 하나, 색은 프리팹 색을 깜빡인다
        [SerializeField] private ParticleSystem sparks;     // 호 위에서 피어오르는 불티 (월드 공간)

        [SerializeField, Min(0f)] private float sparkRate = 14f;   // 호 하나가 1초에 뿜는 불티 수
        [SerializeField, Min(0f)] private float pulseSpeed = 3f;   // 밝기가 오르내리는 빠르기
        [SerializeField, Range(0f, 1f)] private float minAlpha = 0.45f;

        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private readonly List<(Vector3 from, Vector3 to)> arcs = new List<(Vector3 from, Vector3 to)>();
        private readonly Vector3[] points = new Vector3[ARC_POINTS];
        private float sparkBudget;   // 아직 못 뿜은 불티 몫

        /// <summary>묶음 안에서 맞닿은 재료 짝마다 호를 그린다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="groups">합체될 묶음들</param>
        public void Show(CastleLayout layout, List<List<PlacedPart>> groups)
        {
            arcs.Clear();
            foreach (List<PlacedPart> group in groups)
                for (int i = 0; i < group.Count; i++)
                    for (int j = i + 1; j < group.Count; j++)
                        if (PieceArea.IsTouching(group[i], group[j])) arcs.Add((CenterOf(layout, group[i]), CenterOf(layout, group[j])));
            while (lines.Count < arcs.Count) lines.Add(Instantiate(linePrefab, castleController.ModelRoot, false));
            for (int i = 0; i < lines.Count; i++)
            {
                bool used = i < arcs.Count;
                lines[i].gameObject.SetActive(used);
                if (!used) continue;
                for (int p = 0; p < ARC_POINTS; p++) points[p] = Arc(arcs[i], p / (ARC_POINTS - 1f));
                lines[i].positionCount = ARC_POINTS;
                lines[i].SetPositions(points);
            }
            if (arcs.Count == 0) Hide();
        }

        /// <summary>호와 불티를 모두 지운다.</summary>
        public void Hide()
        {
            arcs.Clear();
            foreach (LineRenderer line in lines) if (line != null) line.gameObject.SetActive(false);   // 씬을 닫을 때는 먼저 파괴됐을 수 있다
            if (sparks != null) sparks.Clear();
            sparkBudget = 0f;
        }

        /// <summary>호 밝기를 깜빡이고 호 위 무작위 점에서 불티를 뿜는다.</summary>
        private void Update()
        {
            if (arcs.Count == 0) return;
            Color color = linePrefab.startColor;
            color.a *= Mathf.Lerp(minAlpha, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));
            for (int i = 0; i < arcs.Count; i++) lines[i].startColor = lines[i].endColor = color;
            sparkBudget += sparkRate * arcs.Count * Time.deltaTime;
            ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (; sparkBudget >= 1f; sparkBudget -= 1f)
            {
                int index = Random.Range(0, arcs.Count);
                emit.position = castleController.ModelRoot.TransformPoint(Arc(arcs[index], Random.value));
                sparks.Emit(emit, 1);
            }
        }

        /// <summary>기물 가운데 위, 호 끝이 놓일 자리를 구한다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <returns>차체 기준 위치</returns>
        private Vector3 CenterOf(CastleLayout layout, PlacedPart part)
        {
            Vector2 center = part.Position + (Vector2)(part.Size - Vector2Int.one) * 0.5f;
            return CastleGrid.CellToLocal(layout, center, CastleGrid.GROUND_TOP + LINK_HEIGHT);
        }

        /// <summary>호 위의 한 점을 구한다 (가운데가 가장 높다).</summary>
        /// <param name="arc">호의 양 끝</param>
        /// <param name="t">0~1 위치</param>
        /// <returns>차체 기준 위치</returns>
        private static Vector3 Arc((Vector3 from, Vector3 to) arc, float t)
        {
            return Vector3.Lerp(arc.from, arc.to, t) + Vector3.up * (ARC_HEIGHT * 4f * t * (1f - t));
        }
    }
}
