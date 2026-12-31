using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CastleSystem;

namespace UISystem
{
    // 3D 성 조립판, 화면 좌표를 격자 칸으로 바꾸고 바닥 높이에 격자 타일, 기물 사이 효과 표시, 끄는 기물의 유령(복셀 모형, 없으면 상자)을 그린다
    public class CastleBoardView : MonoBehaviour
    {
        private const float TILE_HEIGHT = 0.02f;   // 타일 두께 (m)
        private const float GHOST_HEIGHT = 0.5f;   // 모형 없는 기물의 유령 상자 높이 (m)
        private const float HELD_LIFT = 0.4f;      // 격자 밖에서 든 기물이 바닥에서 뜨는 높이 (m)
        private const float PLATE_HEIGHT = 0.04f;  // 모형 아래 깔리는 칸 판 두께 (m)

        [SerializeField] private CastleController castleController;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Material boardMaterial;   // 반투명 무광 재질, 색은 칸마다 입힌다

        [SerializeField] private Color deckColor = new Color(1f, 1f, 1f, 0.05f);
        private readonly List<Renderer> tiles = new List<Renderer>();
        private Transform tileRoot;

        [SerializeField] private Color cursorColor = new Color(1f, 1f, 1f, 0.55f);   // 패드로 고른 칸
        private Renderer cursorTile;   // 처음 고를 때 만든다

        [SerializeField] private Color reachColor = new Color(0.4f, 1f, 0.45f, 0.35f);      // 효과가 닿는 칸
        [SerializeField] private Color receiverColor = new Color(0.05f, 0.85f, 0.15f, 1f);    // 효과를 받는 기물
        [SerializeField] private Color giverColor = new Color(0.05f, 0.35f, 1f, 1f);     // 효과를 주는 기물
        [SerializeField] private Color sourceColor = Color.white;                           // 마우스를 올렸거나 끄는 기물
        [SerializeField] private Color fusionColor = new Color(1f, 0.75f, 0.1f, 1f);   // 맞닿으면 합체하는 짝 기물
        private readonly List<PlacedPart> fusable = new List<PlacedPart>();                // 금색으로 보일 합체 짝
        [SerializeField] private Material outlineMaterial;
        private readonly List<PieceOutline> outlines = new List<PieceOutline>();
        private int outlineCount;   // 켜진 아웃라인 수

        [SerializeField] private StarView starView;   // 볼 기물의 별 칸에 띄우는 별 그림

        [SerializeField] private Color validColor = new Color(0.4f, 1f, 0.45f, 0.45f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.45f);
        private readonly List<Renderer> ghostCells = new List<Renderer>();
        private Transform ghostRoot;

        [SerializeField] private Color invalidModelTint = new Color(1f, 0.45f, 0.45f, 1f);   // 못 놓는 자리일 때 모형에 곱하는 색
        private GameObject ghostModelSource;   // 지금 띄운 모형의 프리팹
        private GameObject ghostModel;
        private Renderer[] ghostModelRenderers;

        private CastleLayout layout;
        private MaterialPropertyBlock block;

        #region 준비와 정리

        /// <summary>그릴 조립 모델을 받아 차체 아래에 타일·유령 부모와 격자 타일을 만든다.</summary>
        /// <param name="target">성 조립 모델</param>
        public void Bind(CastleLayout target)
        {
            layout = target;
            block = new MaterialPropertyBlock();
            tileRoot = CreateRoot("BoardTiles");
            ghostRoot = CreateRoot("BoardGhost");
            for (int y = 0; y < layout.GridSize.y; y++)
            {
                for (int x = 0; x < layout.GridSize.x; x++)
                {
                    tiles.Add(CreateBox(tileRoot, Vector3.zero, new Vector3(CastleGrid.CELL_SIZE * 0.9f, TILE_HEIGHT, CastleGrid.CELL_SIZE * 0.9f)));
                }
            }
            SetVisible(false);
        }

        /// <summary>타일 없이 기물을 가리키기만 할 조립 모델을 받는다.</summary>
        /// <param name="target">구경하는 성의 조립 모델</param>
        public void Watch(CastleLayout target)
        {
            layout = target;
        }

        /// <summary>켜진 아웃라인을 그리고 별을 흔들리는 성의 칸에 맞춘다.</summary>
        private void LateUpdate()
        {
            starView.Follow(this);
            for (int i = 0; i < outlineCount; i++) outlines[i].Draw();
        }

        /// <summary>아웃라인 재질을 지운다.</summary>
        private void OnDestroy()
        {
            foreach (PieceOutline outline in outlines) outline.Dispose();
        }

        #endregion

        #region 바닥 칸 그리기

        /// <summary>효과 표시를 지우고 타일을 땅 자리와 바닥에 맞춰 다시 놓고 칠한 뒤 합체 짝만 금색으로 남긴다.</summary>
        public void Refresh()
        {
            for (int i = 0; tileRoot != null && i < tiles.Count; i++)   // 타일은 성 아래에 있어, 씬이 바뀌며 성이 먼저 사라지면 없다
            {
                Vector2Int cell = new Vector2Int(i % layout.GridSize.x, i / layout.GridSize.x);
                bool deck = layout.Board.IsDeck(cell);
                tiles[i].transform.localPosition = CastleGrid.CellToLocal(layout, cell, CastleGrid.GROUND_TOP + TILE_HEIGHT);   // 땅이 넓어지면 가운데가 바뀐다
                tiles[i].gameObject.SetActive(deck);
                Paint(tiles[i], deckColor);
            }
            foreach (PieceOutline outline in outlines) outline.Hide();
            outlineCount = 0;
            starView.Hide();
            foreach (PlacedPart part in fusable) Outline(part, fusionColor, fusionColor);
        }

        /// <summary>금색으로 보일 합체 짝을 정한다 (다음 Refresh부터 보인다).</summary>
        /// <param name="parts">합체 짝, 없애려면 null</param>
        public void SetFusable(IReadOnlyList<PlacedPart> parts)
        {
            fusable.Clear();
            if (parts != null) fusable.AddRange(parts);
        }

        /// <summary>격자 타일을 보이거나 숨기고, 숨길 때는 유령과 효과 표시도 지운다.</summary>
        /// <param name="visible">보일지</param>
        public void SetVisible(bool visible)
        {
            if (tileRoot == null) return;
            tileRoot.gameObject.SetActive(visible);
            if (visible) return;
            HideGhost();
            Refresh();
        }

        /// <summary>칸의 타일에 색을 입힌다.</summary>
        /// <param name="cell">격자 칸</param>
        /// <param name="color">색</param>
        private void PaintTile(Vector2Int cell, Color color)
        {
            Paint(tiles[cell.y * layout.GridSize.x + cell.x], color);
        }

        /// <summary>목록에 기물이 있는지 확인한다.</summary>
        /// <param name="parts">기물 목록</param>
        /// <param name="target">찾을 기물</param>
        /// <returns>있는지</returns>
        private static bool Contains(IReadOnlyList<PlacedPart> parts, PlacedPart target)
        {
            foreach (PlacedPart part in parts) if (part == target) return true;
            return false;
        }

        /// <summary>화면 좌표를 바닥 평면에 비춰, 감싸는 크기 가운데 기준 왼쪽 위 칸을 구한다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <param name="size">기물 감싸는 크기</param>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <returns>격자 위인지</returns>
        public bool TryGetCell(Vector2 screenPosition, Vector2Int size, out Vector2Int cell)
        {
            cell = default;
            if (!CastleGrid.TryGetCellPoint(layout, castleController.ModelRoot, viewCamera.ScreenPointToRay(screenPosition), out Vector2 point)) return false;
            cell = new Vector2Int(Mathf.FloorToInt(point.x - size.x * 0.5f + 0.5f), Mathf.FloorToInt(point.y - size.y * 0.5f + 0.5f));
            return true;
        }

        /// <summary>마우스 아래 기물을 찾는다.</summary>
        /// <returns>기물, 없거나 마우스가 UI 위면 null</returns>
        public PlacedPart FindHovered()
        {
            bool isOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            return Mouse.current != null && !isOverUi ? FindPart(Mouse.current.position.ReadValue()) : null;
        }

        /// <summary>화면 좌표에 보이는 맨 앞 기물을 찾고, 모형에 닿지 않으면 그 바닥 칸의 기물(판자 등)을 찾는다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <returns>기물, 없으면 null</returns>
        public PlacedPart FindPart(Vector2 screenPosition)
        {
            Ray ray = viewCamera.ScreenPointToRay(screenPosition);
            PlacedPart nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (PartBody body in castleController.Bodies)
            {
                if (body.Model == null || !ModelPicker.TryHit(body.Model, ray, out float distance) || distance >= nearestDistance) continue;
                nearest = body.Part;
                nearestDistance = distance;
            }
            if (nearest != null) return nearest;
            return TryGetCell(screenPosition, Vector2Int.one, out Vector2Int cell) ? layout.Board.GetPartAt(cell) : null;
        }

        /// <summary>놓인 기물의 칸과 모형이 화면에서 차지하는 자리를 구한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>화면 좌표 사각형</returns>
        public Rect GetScreenRect(PlacedPart part)
        {
            Bounds area = new Bounds(ToScreen(part.Position), Vector3.zero);
            EncapsulateCells(ref area, part.Position, part.Size);
            PartBody body = castleController.FindBody(part);
            if (body != null && body.Model != null)
            {
                foreach (Renderer model in body.Model.GetComponentsInChildren<Renderer>()) EncapsulateOnScreen(ref area, model.bounds);
            }
            return new Rect(area.min, area.size);
        }

        /// <summary>놓인 기물과 그 별 칸이 화면에서 차지하는 자리를 구한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>화면 좌표 사각형</returns>
        public Rect GetStarRect(PlacedPart part)
        {
            Rect piece = GetScreenRect(part);
            Bounds area = new Bounds(piece.center, piece.size);
            foreach (Vector2Int star in part.Stars) EncapsulateCells(ref area, part.Position + star, Vector2Int.one);
            return new Rect(area.min, area.size);
        }

        /// <summary>칸 묶음의 네 모서리를 화면 자리에 더한다.</summary>
        /// <param name="area">넓힐 화면 자리</param>
        /// <param name="cell">왼쪽 위 칸</param>
        /// <param name="size">감싸는 크기 (칸)</param>
        private void EncapsulateCells(ref Bounds area, Vector2Int cell, Vector2Int size)
        {
            Vector2 first = cell - Vector2.one * 0.5f;   // 칸 좌표는 칸 가운데라 반 칸 바깥이 모서리다
            area.Encapsulate(ToScreen(first));
            area.Encapsulate(ToScreen(first + size));
            area.Encapsulate(ToScreen(first + new Vector2(size.x, 0f)));
            area.Encapsulate(ToScreen(first + new Vector2(0f, size.y)));
        }

        /// <summary>월드 상자의 여덟 모서리를 화면 자리에 더한다.</summary>
        /// <param name="area">넓힐 화면 자리</param>
        /// <param name="box">월드 상자</param>
        private void EncapsulateOnScreen(ref Bounds area, Bounds box)
        {
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector2 corner = viewCamera.WorldToScreenPoint(box.center + Vector3.Scale(box.extents, new Vector3(x, y, z)));
                area.Encapsulate(corner);
            }
        }

        #endregion

        #region 패드로 고른 칸

        /// <summary>고른 칸에 밝은 타일을 얹는다.</summary>
        /// <param name="cell">격자 칸</param>
        public void ShowCursor(Vector2Int cell)
        {
            if (cursorTile == null) cursorTile = CreateBox(tileRoot, Vector3.zero, new Vector3(CastleGrid.CELL_SIZE, TILE_HEIGHT, CastleGrid.CELL_SIZE));
            cursorTile.gameObject.SetActive(true);
            cursorTile.transform.localPosition = CastleGrid.CellToLocal(layout, cell, CastleGrid.GROUND_TOP + TILE_HEIGHT * 2f);
            Paint(cursorTile, cursorColor);
        }

        /// <summary>고른 칸 표시를 끈다.</summary>
        public void HideCursor()
        {
            if (cursorTile != null) cursorTile.gameObject.SetActive(false);
        }

        /// <summary>칸 가운데가 화면 어디에 보이는지 구한다.</summary>
        /// <param name="cell">격자 칸 (소수 가능)</param>
        /// <returns>화면 좌표</returns>
        public Vector2 ToScreen(Vector2 cell)
        {
            return viewCamera.WorldToScreenPoint(castleController.ModelRoot.TransformPoint(CastleGrid.CellToLocal(layout, cell, CastleGrid.GROUND_TOP)));
        }

        #endregion

        #region 이어진 기물 표시

        /// <summary>효과가 닿는 칸을 칠하고 별을 띄운 뒤 기준 기물은 흰색, 받는 기물과 주는 기물은 각자 색의 아웃라인을 켠다 (둘 다면 번갈아).</summary>
        /// <param name="links">기물의 연결</param>
        /// <param name="source">기준 기물, 끄는 중이면 유령 모형에 켠다</param>
        public void ShowLinks(PieceLinks links, PlacedPart source)
        {
            Refresh();
            foreach (Vector2Int cell in links.Cells) PaintTile(cell, reachColor);
            starView.Show(links.Stars, links.LitStars);
            Outline(source, sourceColor, sourceColor);
            foreach (PlacedPart part in links.Receivers) Outline(part, receiverColor, Contains(links.Givers, part) ? giverColor : receiverColor);
            foreach (PlacedPart part in links.Givers)
            {
                if (part.Data.IsPlank) foreach (Vector2Int offset in part.Cells) PaintTile(part.Position + offset, giverColor);   // 판자는 모형이 없어 바닥을 칠한다
                else if (!Contains(links.Receivers, part)) Outline(part, giverColor, giverColor);
            }
        }

        /// <summary>기물의 3D 모형에 아웃라인을 켠다 (모형이 없으면 넘어간다).</summary>
        /// <param name="part">기물</param>
        /// <param name="main">색</param>
        /// <param name="swap">번갈아 보일 색</param>
        private void Outline(PlacedPart part, Color main, Color swap)
        {
            PartBody body = castleController.FindBody(part);
            Transform model = body != null ? body.transform : !layout.Placed.Contains(part) && ghostModel != null ? ghostModel.transform : null;
            if (model == null) return;
            if (outlines.Count <= outlineCount) outlines.Add(new PieceOutline(outlineMaterial, outlines.Count + 1));
            outlines[outlineCount++].Show(model, main, swap);
        }

        #endregion

        #region 드래그 중인 기물

        /// <summary>기물 모양대로 칸에 유령을 띄우고 놓을 수 있는지에 따라 칠한다. 모형이 있으면 얇은 칸 판 위에 복셀 모형을, 없으면 상자를 띄운다.</summary>
        /// <param name="cells">차지 칸 (왼쪽 위 기준)</param>
        /// <param name="position">왼쪽 위 칸</param>
        /// <param name="valid">놓을 수 있는지</param>
        /// <param name="model">띄울 기물 모형, null이면 상자</param>
        /// <param name="size">감싸는 크기 (칸)</param>
        /// <param name="rotation">회전 (90도 단위)</param>
        public void ShowGhost(IReadOnlyList<Vector2Int> cells, Vector2Int position, bool valid, GameObject model = null, Vector2Int size = default, int rotation = 0)
        {
            float height = model != null ? PLATE_HEIGHT : GHOST_HEIGHT;
            for (int i = 0; i < cells.Count; i++)
            {
                if (ghostCells.Count <= i) ghostCells.Add(CreateBox(ghostRoot, Vector3.zero, Vector3.one));
                ghostCells[i].gameObject.SetActive(true);
                ghostCells[i].transform.localScale = new Vector3(CastleGrid.CELL_SIZE * 0.92f, height, CastleGrid.CELL_SIZE * 0.92f);
                ghostCells[i].transform.localPosition = CastleGrid.CellToLocal(layout, position + cells[i], CastleGrid.GROUND_TOP + height * 0.5f);
                Paint(ghostCells[i], valid ? validColor : invalidColor);
            }
            for (int i = cells.Count; i < ghostCells.Count; i++) ghostCells[i].gameObject.SetActive(false);
            ShowModel(model, CastleGrid.CellToLocal(layout, position + (Vector2)(size - Vector2Int.one) * 0.5f, CastleGrid.GROUND_TOP), rotation, valid);
        }

        /// <summary>격자 밖에서도 든 기물을 포인터 아래에 띄운다 (모형이 없으면 상자).</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <param name="data">든 기물</param>
        /// <param name="rotation">회전 (90도 단위)</param>
        public void ShowHeld(Vector2 screenPosition, PieceData data, int rotation)
        {
            HideGhost();
            float height = CastleGrid.GROUND_TOP + HELD_LIFT;
            Ray ray = viewCamera.ScreenPointToRay(screenPosition);
            if (!new Plane(Vector3.up, ghostRoot.TransformPoint(Vector3.up * height)).Raycast(ray, out float distance)) return;
            Vector3 point = ghostRoot.InverseTransformPoint(ray.GetPoint(distance));
            GameObject model = data.Model;
            ShowModel(model, point, rotation, true);
            if (model != null) return;
            IReadOnlyList<Vector2Int> cells = data.GetCells(rotation);
            Vector2 center = (Vector2)(data.GetSize(rotation) - Vector2Int.one) * 0.5f;
            ShowGhost(cells, Vector2Int.zero, true);
            for (int i = 0; i < cells.Count; i++) ghostCells[i].transform.localPosition = point + CastleGrid.CellToLocal(layout, cells[i], 0f) - CastleGrid.CellToLocal(layout, center, 0f);
        }

        /// <summary>유령 칸과 모형을 모두 숨긴다.</summary>
        public void HideGhost()
        {
            foreach (Renderer cell in ghostCells) cell.gameObject.SetActive(false);
            if (ghostModel != null) ghostModel.SetActive(false);
        }

        /// <summary>기물 모형을 회전해 띄우고, 못 놓는 자리면 붉게 물들인다 (프리팹이 바뀔 때만 새로 만든다).</summary>
        /// <param name="model">모형 프리팹, null이면 숨김</param>
        /// <param name="localPosition">모형 바닥 가운데 (차체 로컬)</param>
        /// <param name="rotation">회전 (90도 단위)</param>
        /// <param name="valid">놓을 수 있는지</param>
        private void ShowModel(GameObject model, Vector3 localPosition, int rotation, bool valid)
        {
            if (model != ghostModelSource)
            {
                if (ghostModel != null) Destroy(ghostModel);
                ghostModelSource = model;
                ghostModel = model != null ? Instantiate(model, ghostRoot) : null;
                ghostModelRenderers = ghostModel != null ? ghostModel.GetComponentsInChildren<Renderer>() : null;
            }
            if (ghostModel == null) return;
            ghostModel.SetActive(true);
            ghostModel.transform.localPosition = localPosition;
            ghostModel.transform.localRotation = Quaternion.Euler(0f, 90f * rotation, 0f);
            foreach (Renderer renderer in ghostModelRenderers) Paint(renderer, valid ? Color.white : invalidModelTint);
        }

        #endregion

        #region 모형 만들기

        /// <summary>차체 아래에 빈 부모를 만든다 (차체와 함께 흔들린다).</summary>
        /// <param name="name">이름</param>
        /// <returns>만든 부모</returns>
        private Transform CreateRoot(string name)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(castleController.ModelRoot, false);
            return root;
        }

        /// <summary>충돌체 없는 반투명 상자를 만든다.</summary>
        /// <param name="parent">부모</param>
        /// <param name="position">차체 로컬 위치</param>
        /// <param name="scale">크기</param>
        /// <returns>상자 렌더러</returns>
        private Renderer CreateBox(Transform parent, Vector3 position, Vector3 scale)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            Renderer renderer = box.GetComponent<Renderer>();
            renderer.sharedMaterial = boardMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>렌더러에 색을 입힌다.</summary>
        /// <param name="renderer">칠할 렌더러</param>
        /// <param name="color">색</param>
        private void Paint(Renderer renderer, Color color)
        {
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
        }

        #endregion
    }
}
