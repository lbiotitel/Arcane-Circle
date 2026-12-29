using System;
using System.Collections.Generic;
using System.IO;
using RunSystem;
using UISystem;
using UnityEditor;
using UnityEngine;
using CastleSystem;

namespace PieceEditor
{
    // 적 배치 에디터: 왼쪽에서 배치를 고르고, 가운데 격자에 오른쪽 기물을 놓아 짠 뒤 JSON 파일로 저장한다
    public class EnemyCastleWindow : EditorWindow
    {
        private const string FILE_PATH = "Assets/04_Data/EnemyCastles.json";
        private const string MAP_PATH = "Assets/05_ScriptableObjects/Run/RunMap_Default.asset";   // 본편이 쓰는 판 규칙

        private const float LIST_WIDTH = 230f;
        private const float PALETTE_WIDTH = 250f;
        private const float CELL = 46f;          // 격자 한 칸 크기
        private const float PIECE_SIZE = 54f;     // 기물 그림 크기
        private const int PALETTE_COLUMNS = 4;

        private readonly List<PieceData> pieces = new List<PieceData>();
        private CastleData castleData;
        private RunMapData map;   // 자동 채우기 예산
        private EnemyCastleBuilder builder;

        private CastleSnapshotBook book = new CastleSnapshotBook();
        private bool unsaved;   // 파일에 쓰지 않은 변경이 있는지
        private CastleSnapshot selected;
        private CastleLayout layout;   // 고른 배치를 펼친 조립 모델
        private int lost;             // 고른 배치에서 놓지 못한 기물 수

        private PieceData brush;   // 놓을 기물, 없으면 기물 고르기
        private int brushRotation;
        private PlacedPart picked;     // 격자에서 고른 기물

        private static readonly string[] paletteTypes = { "타워", "건물", "유닛" };   // EquipmentText.PieceTypeName과 같은 이름

        private string[] factionNames;
        private int listFaction = -1;      // 목록에 보일 종족, -1은 전체
        private int paletteType;           // 기물 칸에 보일 종류 (paletteTypes 번호)
        private Vector2 listScroll;
        private Vector2 boardScroll;
        private Vector2 paletteScroll;

        #region 창 열기와 저장

        /// <summary>적 배치 에디터 창을 연다.</summary>
        [MenuItem("Tools/Arcane Circle/Enemy Castle Editor")]
        private static void Open()
        {
            GetWindow<EnemyCastleWindow>("Enemy Castle Editor").minSize = new Vector2(980f, 620f);
        }

        /// <summary>기물·격자 규격·배치 파일을 읽는다.</summary>
        private void OnEnable()
        {
            factionNames = Array.ConvertAll((EFaction[])Enum.GetValues(typeof(EFaction)), EquipmentText.FactionName);
            pieces.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:PieceData")) pieces.Add(AssetDatabase.LoadAssetAtPath<PieceData>(AssetDatabase.GUIDToAssetPath(guid)));
            pieces.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Price.CompareTo(b.Price));
            castleData = LoadFirst<CastleData>();
            map = AssetDatabase.LoadAssetAtPath<RunMapData>(MAP_PATH);
            List<FactionData> factions = new List<FactionData>();
            foreach (string guid in AssetDatabase.FindAssets("t:FactionData")) factions.Add(AssetDatabase.LoadAssetAtPath<FactionData>(AssetDatabase.GUIDToAssetPath(guid)));
            builder = new EnemyCastleBuilder(pieces, castleData, map, factions);
            saveChangesMessage = "저장하지 않은 적 배치가 있습니다. 저장할까요?";
            Load();
        }

        /// <summary>그 타입의 첫 에셋을 읽는다.</summary>
        /// <returns>에셋, 없으면 null</returns>
        private static T LoadFirst<T>() where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        /// <summary>파일의 배치를 모두 읽는다.</summary>
        private void Load()
        {
            book = File.Exists(FILE_PATH) ? JsonUtility.FromJson<CastleSnapshotBook>(File.ReadAllText(FILE_PATH)) ?? new CastleSnapshotBook() : new CastleSnapshotBook();
            SetUnsaved(false);
            Select(book.Castles.Count > 0 ? book.Castles[0] : null);
        }

        /// <summary>판 번호순으로 놓아 파일에 쓴다.</summary>
        public override void SaveChanges()
        {
            book.Castles.Sort((a, b) => a.Round != b.Round ? a.Round.CompareTo(b.Round) : a.Faction.CompareTo(b.Faction));
            File.WriteAllText(FILE_PATH, JsonUtility.ToJson(book, true));
            AssetDatabase.ImportAsset(FILE_PATH);
            SetUnsaved(false);
            base.SaveChanges();
        }

        /// <summary>저장할 것이 있는지 표시한다.</summary>
        /// <param name="value">바뀌었는지</param>
        private void SetUnsaved(bool value)
        {
            unsaved = value;
            hasUnsavedChanges = value;
        }

        /// <summary>목록·격자·기물 칸을 나란히 그린다.</summary>
        private void OnGUI()
        {
            if (castleData == null)
            {
                EditorGUILayout.HelpBox("CastleData 에셋을 찾을 수 없습니다.", MessageType.Error);
                return;
            }
            HandleRotateKey();
            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawEditor();
            DrawPalette();
            EditorGUILayout.EndHorizontal();
        }

        #endregion

        #region 성 목록

        /// <summary>저장·추가 버튼과 배치 목록을 그린다.</summary>
        private void DrawList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(LIST_WIDTH));
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(!unsaved)) if (GUILayout.Button("저장")) SaveChanges();
            if (GUILayout.Button("되돌리기") && (!unsaved || EditorUtility.DisplayDialog("되돌리기", "저장하지 않은 변경을 버릴까요?", "버리기", "취소"))) Load();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("새 배치")) AddCastle(new CastleSnapshot { Name = "새 배치", Faction = listFaction > 0 ? (EFaction)listFaction : EFaction.Orc });
            using (new EditorGUI.DisabledScope(selected == null))
            {
                if (GUILayout.Button("복제")) AddCastle(JsonUtility.FromJson<CastleSnapshot>(JsonUtility.ToJson(selected)));
                if (GUILayout.Button("삭제") && EditorUtility.DisplayDialog("배치 삭제", $"'{selected.Name}'을(를) 지울까요?", "삭제", "취소"))
                {
                    book.Castles.Remove(selected);
                    SetUnsaved(true);
                    Select(null);
                }
            }
            EditorGUILayout.EndHorizontal();
            string[] filters = new string[factionNames.Length + 1];
            filters[0] = "모든 종족";
            factionNames.CopyTo(filters, 1);
            listFaction = EditorGUILayout.Popup(listFaction + 1, filters) - 1;
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            foreach (CastleSnapshot castle in book.Castles.ToArray())
            {
                if (listFaction >= 0 && (int)castle.Faction != listFaction) continue;
                string label = $"{castle.Round}판 · {EquipmentText.FactionName(castle.Faction)} · {castle.Name}";
                if (GUILayout.Toggle(castle == selected, label, EditorStyles.miniButton) && castle != selected) Select(castle);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        /// <summary>배치를 골라 격자에 펼친다.</summary>
        /// <param name="castle">배치, 없으면 null</param>
        private void Select(CastleSnapshot castle)
        {
            selected = castle;
            picked = null;
            layout = null;
            if (castle == null) return;
            layout = castleData.CreateLayout(new EffectBank());
            lost = castle.Restore(layout, pieces);
        }

        /// <summary>격자에서 바꾼 조립을 배치에 옮겨 적는다.</summary>
        private void Commit()
        {
            selected.Capture(layout);
            lost = 0;
            SetUnsaved(true);
        }

        /// <summary>배치를 목록에 넣고 고른다.</summary>
        /// <param name="castle">넣을 배치</param>
        private void AddCastle(CastleSnapshot castle)
        {
            book.Castles.Add(castle);
            SetUnsaved(true);
            Select(castle);
        }

        #endregion

        #region 편집 화면

        /// <summary>배치 정보와 격자, 고른 기물을 그린다.</summary>
        private void DrawEditor()
        {
            EditorGUILayout.BeginVertical();
            if (selected == null)
            {
                EditorGUILayout.HelpBox("왼쪽에서 배치를 고르거나 새로 만드세요.", MessageType.Info);
                EditorGUILayout.EndVertical();
                return;
            }
            EditorGUI.BeginChangeCheck();
            selected.Name = EditorGUILayout.TextField("이름", selected.Name);
            selected.Faction = (EFaction)EditorGUILayout.Popup("종족 (성·땅)", (int)selected.Faction, factionNames);
            selected.Round = Mathf.Max(1, EditorGUILayout.IntField("만나는 판", selected.Round));
            if (EditorGUI.EndChangeCheck()) SetUnsaved(true);
            DrawAutoFill();
            if (lost > 0) EditorGUILayout.HelpBox($"없어진 기물이나 놓을 수 없는 자리라 기물 {lost}개가 빠졌습니다. 배치를 고치면 빠진 채로 저장됩니다.", MessageType.Warning);
            EditorGUILayout.LabelField(brush != null ? $"놓기: {brush.DisplayName} · 왼쪽 클릭 놓기, 오른쪽 클릭 떼기, R 회전, Esc 그만" : "왼쪽 클릭 기물 고르기, 오른쪽 클릭 떼기 · 위가 성 앞", EditorStyles.miniLabel);
            DrawDirection();
            boardScroll = EditorGUILayout.BeginScrollView(boardScroll);
            DrawBoard();
            EditorGUILayout.EndScrollView();
            DrawPicked();
            EditorGUILayout.EndVertical();
        }

        /// <summary>쓴 값과, 그 판 예산만큼 배치를 새로 짜는 버튼을 그린다.</summary>
        private void DrawAutoFill()
        {
            double cost = 0d;
            foreach (PlacedPart part in layout.Placed) cost += part.Data.Price;
            double budget = map != null ? map.Budget(selected.Round) : cost;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"기물 {layout.Placed.Count}개 · 값 {cost:0} / 그 판 예산 {budget:0} (시작 기물 제외)");
            if (GUILayout.Button("예산만큼 자동 채우기", GUILayout.Width(150f)) && (layout.Placed.Count == 0 || EditorUtility.DisplayDialog("자동 채우기", "지금 배치를 지우고 새로 짤까요?", "새로 짜기", "취소")))
            {
                layout = builder.Build(selected.Faction, selected.Round, budget);
                picked = null;
                Commit();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>격자 위에 상대가 있는 쪽을 크게 쓰고 좌우를 뒤집는 버튼을 그린다.</summary>
        private void DrawDirection()
        {
            float width = layout.GridSize.x * CELL;
            EditorGUILayout.BeginHorizontal(GUILayout.Width(width));
            EditorGUILayout.LabelField("◀ 플레이어 쪽 (먼저 맞음)", EditorStyles.boldLabel, GUILayout.Width(width - 170f));
            if (GUILayout.Button("좌우 뒤집기", GUILayout.Width(90f))) Flip();
            EditorGUILayout.LabelField("뒤쪽 ▶", EditorStyles.boldLabel, GUILayout.Width(60f));
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>배치의 좌우를 뒤집고, 놓지 못하는 기물이 생기면 그대로 둔다.</summary>
        private void Flip()
        {
            CastleLayout flipped = castleData.CreateLayout(new EffectBank());
            int failed = selected.Restore(flipped, pieces, true);
            if (failed > 0)
            {
                EditorUtility.DisplayDialog("좌우 뒤집기", $"기물 {failed}개를 놓을 수 없어 뒤집지 않았습니다.", "확인");
                return;
            }
            layout = flipped;
            picked = null;
            Commit();
        }

        /// <summary>고른 기물의 이름과 설명을 그린다.</summary>
        private void DrawPicked()
        {
            if (picked == null) return;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(picked.Data.DisplayName, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(EquipmentText.PartSummary(picked.Data), EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();
        }

        /// <summary>놓을 기물을 종류별로 고르는 칸을 그린다.</summary>
        private void DrawPalette()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PALETTE_WIDTH));
            paletteType = EditorGUILayout.Popup("기물 종류", paletteType, paletteTypes);
            paletteScroll = EditorGUILayout.BeginScrollView(paletteScroll);
            List<PieceData> shown = pieces.FindAll(piece => EquipmentText.PieceTypeName(piece) == paletteTypes[paletteType]);
            int rows = Mathf.CeilToInt(shown.Count / (float)PALETTE_COLUMNS);
            Rect area = GUILayoutUtility.GetRect(PALETTE_COLUMNS * PIECE_SIZE, rows * (PIECE_SIZE + 16f), GUILayout.ExpandWidth(false));
            for (int i = 0; i < shown.Count; i++)
            {
                PieceData piece = shown[i];
                Rect rect = new Rect(area.x + i % PALETTE_COLUMNS * PIECE_SIZE, area.y + i / PALETTE_COLUMNS * (PIECE_SIZE + 16f), PIECE_SIZE - 3f, PIECE_SIZE - 3f);
                EditorGUI.DrawRect(rect, piece == brush ? new Color(0.95f, 0.8f, 0.3f) : GradeStyle.GetColor(piece.Grade));
                DrawIcon(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f), piece);
                GUI.Label(new Rect(rect.x, rect.yMax, rect.width + 3f, 16f), piece.DisplayName, EditorStyles.miniLabel);
                if (!GUI.Button(rect, new GUIContent(string.Empty, EquipmentText.PartSummary(piece)), GUIStyle.none)) continue;
                brush = brush == piece ? null : piece;
                brushRotation = 0;
            }
            EditorGUILayout.EndScrollView();
            if (brush != null) EditorGUILayout.LabelField(brush.DisplayName + "\n" + EquipmentText.PartSummary(brush), EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();
        }

        /// <summary>기물 그림을 비율대로 그린다.</summary>
        /// <param name="rect">그릴 자리</param>
        /// <param name="piece">기물</param>
        private static void DrawIcon(Rect rect, PieceData piece)
        {
            if (piece.Icon == null) return;
            Texture2D texture = piece.Icon.texture;
            Rect source = piece.Icon.textureRect;
            GUI.DrawTextureWithTexCoords(rect, texture, new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height));
        }

        #endregion

        #region 바닥판

        /// <summary>격자와 놓인 기물, 놓을 자리 미리보기를 그리고 클릭을 처리한다.</summary>
        private void DrawBoard()
        {
            Vector2Int grid = layout.GridSize;
            Rect board = GUILayoutUtility.GetRect(grid.x * CELL, grid.y * CELL, GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
            for (int y = 0; y < grid.y; y++)
            {
                for (int x = 0; x < grid.x; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Color color = layout.Board.IsChassis(cell) ? new Color(0.42f, 0.32f, 0.22f) : layout.Board.IsDeck(cell) ? new Color(0.55f, 0.43f, 0.28f) : new Color(0.17f, 0.17f, 0.19f);
                    EditorGUI.DrawRect(CellRect(board, cell), color);
                }
            }
            foreach (PlacedPart part in layout.Placed) if (!part.Data.IsPlank) DrawPart(board, part);
            Event current = Event.current;
            if (!board.Contains(current.mousePosition)) return;
            Vector2Int pointed = Vector2Int.FloorToInt((current.mousePosition - board.position) / CELL);
            if (brush != null)
            {
                bool fits = layout.CanPlace(brush, pointed, brushRotation);
                foreach (Vector2Int offset in brush.GetCells(brushRotation)) EditorGUI.DrawRect(CellRect(board, pointed + offset), fits ? new Color(0.3f, 1f, 0.4f, 0.45f) : new Color(1f, 0.3f, 0.3f, 0.45f));
            }
            if (current.type == EventType.MouseDown) HandleClick(pointed, current.button);
            if (current.type == EventType.MouseDown || current.type == EventType.MouseMove) Repaint();
            wantsMouseMove = true;
        }

        /// <summary>놓인 기물의 칸 색·그림을 그린다.</summary>
        /// <param name="board">격자 영역</param>
        /// <param name="part">놓인 기물</param>
        private void DrawPart(Rect board, PlacedPart part)
        {
            Color color = GradeStyle.GetColor(part.Data.Grade);
            foreach (Vector2Int offset in part.Cells) EditorGUI.DrawRect(CellRect(board, part.Position + offset), part == picked ? Color.Lerp(color, Color.white, 0.45f) : color);
            Rect first = CellRect(board, part.Position);
            Rect last = CellRect(board, part.Position + part.Size - Vector2Int.one);
            Rect area = Rect.MinMaxRect(first.xMin, first.yMin, last.xMax, last.yMax);
            float side = Mathf.Min(area.width, area.height) - 4f;
            DrawIcon(new Rect(area.center.x - side * 0.5f, area.center.y - side * 0.5f, side, side), part.Data);
        }

        /// <summary>칸의 사각형을 구한다.</summary>
        /// <param name="board">격자 영역</param>
        /// <param name="cell">칸</param>
        /// <returns>사각형</returns>
        private static Rect CellRect(Rect board, Vector2Int cell)
        {
            return new Rect(board.x + cell.x * CELL, board.y + cell.y * CELL, CELL - 1f, CELL - 1f);
        }

        /// <summary>R 키로 놓을 기물을 돌리고 Esc로 기물 놓기를 그만둔다.</summary>
        private void HandleRotateKey()
        {
            Event current = Event.current;
            if (current.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return;
            if (current.keyCode == KeyCode.R) brushRotation = (brushRotation + 1) % 4;
            else if (current.keyCode == KeyCode.Escape) brush = null;
            else return;
            current.Use();
        }

        /// <summary>오른쪽 클릭은 떼고, 왼쪽 클릭은 든 기물을 놓거나 기물을 고른다.</summary>
        /// <param name="cell">누른 칸</param>
        /// <param name="button">마우스 버튼 번호</param>
        private void HandleClick(Vector2Int cell, int button)
        {
            PlacedPart target = layout.Board.GetPartAt(cell);
            if (button == 1)
            {
                if (target != null && layout.TryUninstall(target))
                {
                    picked = null;
                    Commit();
                }
            }
            else if (button == 0 && brush == null) picked = target;
            else if (button == 0 && TryUseBrush(cell)) Commit();
            Event.current.Use();
        }

        /// <summary>든 기물을 그 칸에 놓는다.</summary>
        /// <param name="cell">누른 칸</param>
        /// <returns>놓았는지</returns>
        private bool TryUseBrush(Vector2Int cell)
        {
            if (!layout.CanPlace(brush, cell, brushRotation)) return false;
            layout.AddToStorage(brush);
            return layout.TryInstall(layout.Storage.Count - 1, cell, brushRotation);
        }

        #endregion
    }
}
