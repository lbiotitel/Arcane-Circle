using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SkillTree.Editor
{
    /// <summary>
    /// Path of Exile 스타일 스킬 트리 편집기.
    /// 조작:
    ///   우클릭(빈 곳)        노드 추가
    ///   좌클릭 / 드래그       선택 / 이동, 빈 곳 드래그 = 박스 선택, Shift+클릭 = 선택 추가/해제
    ///   Ctrl+드래그(노드→노드) 연결 (이미 연결돼 있으면 연결 해제)
    ///   휠 = 줌, 휠클릭/Alt+드래그 = 이동, F = 프레임, Del = 삭제, Ctrl+D = 복제, Ctrl+A = 전체 선택
    /// </summary>
    public class SkillTreeEditorWindow : EditorWindow
    {
        const float InspectorWidth = 340f;
        const float ToolbarHeight = 21f;
        const float GridSize = 20f;
        const float SnapStep = 10f;

        [SerializeField] SkillTreeAsset asset;
        [SerializeField] Vector2 pan;
        [SerializeField] float zoom = 1f;
        [SerializeField] bool snapToGrid = true;
        [SerializeField] bool showLabels = true;
        [SerializeField] float circleRadius = 120f;

        SerializedObject so;
        readonly List<int> selection = new List<int>();   // 선택 순서 유지 (체인 연결용)
        readonly Dictionary<int, SkillTreeNode> lookup = new Dictionary<int, SkillTreeNode>();
        readonly Dictionary<int, Vector2> moveOrigins = new Dictionary<int, Vector2>();
        int selConnA = -1, selConnB = -1;

        enum DragMode { None, Pan, Move, Box, Connect }
        DragMode drag;
        Vector2 dragStartMouse, mouse;
        int connectFrom = -1;
        int hoverNode = -1;
        Vector2 canvasSize;
        bool canvasFocused;
        bool frameOnNextGUI;
        Vector2 inspectorScroll;
        Action pendingAction; // SerializedObject 적용 후 실행할 직접 수정 작업

        GUIStyle labelStyle, tooltipStyle;
        UnityEditor.Editor dataEditor; // 선택 노드의 NodeData 인라인 인스펙터

        // ───────────────────────── 열기 ─────────────────────────

        [MenuItem("Tools/Skill Tree Editor")]
        public static void OpenWindow() => GetWindow<SkillTreeEditorWindow>();

        public static void Open(SkillTreeAsset target)
        {
            var w = GetWindow<SkillTreeEditorWindow>();
            w.SetAsset(target);
            w.frameOnNextGUI = true;
        }

        void OnEnable()
        {
            wantsMouseMove = true;
            minSize = new Vector2(700, 400);
            Undo.undoRedoPerformed += OnUndoRedo;
            UpdateTitle();
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            if (dataEditor != null) DestroyImmediate(dataEditor);
        }

        void OnUndoRedo()
        {
            so?.Update();
            Repaint();
        }

        void SetAsset(SkillTreeAsset a)
        {
            asset = a;
            so = a ? new SerializedObject(a) : null;
            selection.Clear();
            ClearConnSel();
            pan = Vector2.zero;
            zoom = 1f;
            UpdateTitle();
            Repaint();
        }

        void UpdateTitle()
        {
            string t = asset ? asset.name + (EditorUtility.IsDirty(asset) ? " *" : "") : "Skill Tree";
            if (titleContent == null || titleContent.text != t)
                titleContent = new GUIContent(t, EditorGUIUtility.IconContent("d_BlendTree Icon").image);
        }

        // ───────────────────────── 메인 GUI ─────────────────────────

        void OnGUI()
        {
            EnsureStyles();
            DrawToolbar();

            if (asset == null)
            {
                DrawEmptyState();
                return;
            }
            if (so == null || so.targetObject != asset) so = new SerializedObject(asset);
            so.Update();
            RebuildLookup();
            UpdateTitle();

            var canvasRect = new Rect(0, ToolbarHeight, position.width - InspectorWidth, position.height - ToolbarHeight);
            var inspectorRect = new Rect(canvasRect.xMax, ToolbarHeight, InspectorWidth, canvasRect.height);
            canvasSize = canvasRect.size;

            if (frameOnNextGUI && canvasSize.x > 1)
            {
                frameOnNextGUI = false;
                FrameNodes(false);
            }

            GUI.BeginGroup(canvasRect);
            mouse = Event.current.mousePosition;
            HandleCanvasEvents(new Rect(Vector2.zero, canvasSize));
            if (Event.current.type == EventType.Repaint) DrawCanvas();
            GUI.EndGroup();

            if (Event.current.type == EventType.MouseDown && inspectorRect.Contains(Event.current.mousePosition))
                canvasFocused = false;

            EditorGUI.DrawRect(new Rect(inspectorRect.x - 1, inspectorRect.y, 1, inspectorRect.height), new Color(0, 0, 0, 0.6f));
            GUILayout.BeginArea(inspectorRect);
            DrawInspector();
            GUILayout.EndArea();

            if (so.ApplyModifiedProperties()) Repaint();
            if (pendingAction != null)
            {
                var act = pendingAction;
                pendingAction = null;
                act();
                Repaint();
            }
        }

        void EnsureStyles()
        {
            if (labelStyle != null) return;
            labelStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.UpperCenter,
                normal = { textColor = new Color(0.9f, 0.88f, 0.8f) },
                clipping = TextClipping.Overflow,
            };
            tooltipStyle = new GUIStyle(EditorStyles.helpBox)
            {
                richText = true,
                wordWrap = true,
                fontSize = 11,
                padding = new RectOffset(8, 8, 6, 6),
            };
        }

        void RebuildLookup()
        {
            lookup.Clear();
            foreach (var n in asset.nodes) lookup[n.id] = n;
            selection.RemoveAll(id => !lookup.ContainsKey(id));
            if (selConnA >= 0 && !asset.HasConnection(selConnA, selConnB)) ClearConnSel();
        }

        void DrawToolbar()
        {
            GUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUI.BeginChangeCheck();
            var newAsset = (SkillTreeAsset)EditorGUILayout.ObjectField(asset, typeof(SkillTreeAsset), false, GUILayout.Width(220));
            if (EditorGUI.EndChangeCheck()) { SetAsset(newAsset); frameOnNextGUI = true; }

            if (GUILayout.Button("New", EditorStyles.toolbarButton, GUILayout.Width(40))) RequestCreateNewAsset();
            using (new EditorGUI.DisabledScope(asset == null))
            {
                if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(40))) Save();
                GUILayout.Space(8);
                if (GUILayout.Button("Frame (F)", EditorStyles.toolbarButton, GUILayout.Width(65))) FrameNodes(selection.Count > 0);
                snapToGrid = GUILayout.Toggle(snapToGrid, "Snap", EditorStyles.toolbarButton, GUILayout.Width(42));
                showLabels = GUILayout.Toggle(showLabels, "Labels", EditorStyles.toolbarButton, GUILayout.Width(50));
            }
            GUILayout.FlexibleSpace();
            if (asset) GUILayout.Label($"Nodes {asset.nodes.Count}  Links {asset.connections.Count}  Zoom {zoom:0.00}x", EditorStyles.miniLabel);
            GUILayout.EndHorizontal();
        }

        void DrawEmptyState()
        {
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.BeginVertical(GUILayout.Width(320));
            EditorGUILayout.HelpBox("편집할 Skill Tree Asset을 툴바에서 선택하거나 새로 만드세요.", MessageType.Info);
            if (GUILayout.Button("새 Skill Tree 만들기", GUILayout.Height(28))) RequestCreateNewAsset();
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.FlexibleSpace();
        }

        // 저장 대화상자(모달)를 레이아웃 도중에 열면 EndLayoutGroup 에러가 나므로 GUI 처리 이후로 미룬다.
        void RequestCreateNewAsset() => EditorApplication.delayCall += CreateNewAsset;

        void CreateNewAsset()
        {
            var path = EditorUtility.SaveFilePanelInProject("New Skill Tree", "NewSkillTree", "asset", "스킬 트리 에셋 저장 위치");
            if (string.IsNullOrEmpty(path)) return;
            var a = CreateInstance<SkillTreeAsset>();
            a.treeName = Path.GetFileNameWithoutExtension(path);
            a.AddNode(SkillNodeType.Start, Vector2.zero).name = "Start";
            AssetDatabase.CreateAsset(a, path);
            AssetDatabase.SaveAssets();
            SetAsset(a);
            frameOnNextGUI = true;
        }

        void Save()
        {
            AssetDatabase.SaveAssetIfDirty(asset);
            UpdateTitle();
        }

        // ───────────────────────── 좌표 / 히트 테스트 ─────────────────────────

        Vector2 W2C(Vector2 w) => (w + pan) * zoom + canvasSize * 0.5f;
        Vector2 C2W(Vector2 c) => (c - canvasSize * 0.5f) / zoom - pan;
        Vector2 Snap(Vector2 p) => snapToGrid ? new Vector2(Mathf.Round(p.x / SnapStep) * SnapStep, Mathf.Round(p.y / SnapStep) * SnapStep) : p;

        static float Radius(SkillNodeType t) => t switch
        {
            SkillNodeType.Start => 30f,
            SkillNodeType.Minor => 14f,
            SkillNodeType.Notable => 22f,
            SkillNodeType.Keystone => 30f,
            SkillNodeType.Mastery => 24f,
            _ => 14f,
        };

        static Color TypeColor(SkillNodeType t) => t switch
        {
            SkillNodeType.Start => new Color(0.35f, 0.8f, 1f),
            SkillNodeType.Minor => new Color(0.7f, 0.65f, 0.55f),
            SkillNodeType.Notable => new Color(0.95f, 0.75f, 0.3f),
            SkillNodeType.Keystone => new Color(0.85f, 0.35f, 0.9f),
            SkillNodeType.Mastery => new Color(0.4f, 0.9f, 0.5f),
            _ => Color.gray,
        };

        int NodeAt(Vector2 c)
        {
            for (int i = asset.nodes.Count - 1; i >= 0; i--)
            {
                var n = asset.nodes[i];
                float r = Radius(n.type) * zoom + 3f;
                if ((W2C(n.position) - c).sqrMagnitude <= r * r) return n.id;
            }
            return -1;
        }

        SkillConnection ConnectionAt(Vector2 c)
        {
            foreach (var con in asset.connections)
            {
                if (!lookup.TryGetValue(con.a, out var a) || !lookup.TryGetValue(con.b, out var b)) continue;
                if (DistToSegment(c, W2C(a.position), W2C(b.position)) < 6f) return con;
            }
            return null;
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static Rect RectFromPoints(Vector2 a, Vector2 b) =>
            Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

        void ClearConnSel() { selConnA = selConnB = -1; }
        bool IsConnSelected(SkillConnection c) => selConnA >= 0 && c.Connects(selConnA, selConnB);

        // ───────────────────────── 입력 ─────────────────────────

        void HandleCanvasEvents(Rect local)
        {
            var e = Event.current;
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            bool inside = local.Contains(e.mousePosition);
            bool keysOk = canvasFocused && !EditorGUIUtility.editingTextField;

            switch (e.type)
            {
                case EventType.MouseMove:
                {
                    int h = inside ? NodeAt(e.mousePosition) : -1;
                    if (h != hoverNode) { hoverNode = h; Repaint(); }
                    break;
                }
                case EventType.ScrollWheel when inside:
                {
                    var before = C2W(e.mousePosition);
                    zoom = Mathf.Clamp(zoom * (e.delta.y > 0 ? 0.9f : 1.1f), 0.1f, 3f);
                    pan = (e.mousePosition - canvasSize * 0.5f) / zoom - before;
                    e.Use();
                    break;
                }
                case EventType.MouseDown when inside:
                    canvasFocused = true;
                    GUI.FocusControl(null);
                    OnMouseDown(e, controlId);
                    break;
                case EventType.MouseDrag when drag != DragMode.None:
                    OnMouseDrag(e);
                    e.Use();
                    break;
                case EventType.MouseUp when drag != DragMode.None:
                    OnMouseUp(e);
                    e.Use();
                    break;
                case EventType.ContextClick when inside:
                    ShowContextMenu(e.mousePosition);
                    e.Use();
                    break;
                case EventType.KeyDown when keysOk:
                    if (e.keyCode == KeyCode.F) { FrameNodes(selection.Count > 0); e.Use(); }
                    else if (e.keyCode == KeyCode.Escape) { selection.Clear(); ClearConnSel(); e.Use(); }
                    break;
                case EventType.ValidateCommand when keysOk:
                    if (e.commandName is "SoftDelete" or "Delete" or "Duplicate" or "SelectAll" or "FrameSelected") e.Use();
                    break;
                case EventType.ExecuteCommand when keysOk:
                    switch (e.commandName)
                    {
                        case "SoftDelete":
                        case "Delete": DeleteSelection(); e.Use(); break;
                        case "Duplicate": DuplicateSelection(); e.Use(); break;
                        case "SelectAll": selection.Clear(); selection.AddRange(asset.nodes.Select(n => n.id)); e.Use(); break;
                        case "FrameSelected": FrameNodes(selection.Count > 0); e.Use(); break;
                    }
                    break;
            }
        }

        void BeginDrag(DragMode mode, int controlId)
        {
            drag = mode;
            GUIUtility.hotControl = controlId;
        }

        void EndDrag()
        {
            drag = DragMode.None;
            connectFrom = -1;
            GUIUtility.hotControl = 0;
        }

        void OnMouseDown(Event e, int controlId)
        {
            dragStartMouse = e.mousePosition;

            if (e.button == 2 || (e.button == 0 && e.alt))
            {
                BeginDrag(DragMode.Pan, controlId);
                e.Use();
                return;
            }
            if (e.button != 0) return;

            int hit = NodeAt(e.mousePosition);
            if (hit >= 0)
            {
                ClearConnSel();
                if (e.control || e.command)
                {
                    connectFrom = hit;
                    BeginDrag(DragMode.Connect, controlId);
                }
                else if (e.shift)
                {
                    if (!selection.Remove(hit)) selection.Add(hit);
                }
                else
                {
                    if (!selection.Contains(hit)) { selection.Clear(); selection.Add(hit); }
                    moveOrigins.Clear();
                    foreach (var id in selection)
                        if (lookup.TryGetValue(id, out var n)) moveOrigins[id] = n.position;
                    BeginDrag(DragMode.Move, controlId);
                }
                e.Use();
                return;
            }

            var con = ConnectionAt(e.mousePosition);
            if (con != null)
            {
                selection.Clear();
                selConnA = con.a;
                selConnB = con.b;
                e.Use();
                return;
            }

            ClearConnSel();
            if (!e.shift) selection.Clear();
            BeginDrag(DragMode.Box, controlId);
            e.Use();
        }

        void OnMouseDrag(Event e)
        {
            switch (drag)
            {
                case DragMode.Pan:
                    pan += e.delta / zoom;
                    break;
                case DragMode.Move:
                {
                    Undo.RecordObject(asset, "Move Skill Nodes");
                    var delta = (e.mousePosition - dragStartMouse) / zoom;
                    foreach (var kv in moveOrigins)
                        if (lookup.TryGetValue(kv.Key, out var n)) n.position = Snap(kv.Value + delta);
                    EditorUtility.SetDirty(asset);
                    break;
                }
            }
            Repaint();
        }

        void OnMouseUp(Event e)
        {
            switch (drag)
            {
                case DragMode.Connect:
                {
                    int target = NodeAt(e.mousePosition);
                    if (target >= 0 && target != connectFrom)
                    {
                        Undo.RecordObject(asset, "Toggle Skill Connection");
                        if (asset.HasConnection(connectFrom, target)) asset.Disconnect(connectFrom, target);
                        else asset.Connect(connectFrom, target);
                        EditorUtility.SetDirty(asset);
                    }
                    break;
                }
                case DragMode.Box:
                {
                    var r = RectFromPoints(dragStartMouse, e.mousePosition);
                    foreach (var n in asset.nodes)
                        if (r.Contains(W2C(n.position)) && !selection.Contains(n.id)) selection.Add(n.id);
                    break;
                }
            }
            EndDrag();
            Repaint();
        }

        void ShowContextMenu(Vector2 c)
        {
            var menu = new GenericMenu();
            var world = Snap(C2W(c));
            int hit = NodeAt(c);
            var types = (SkillNodeType[])Enum.GetValues(typeof(SkillNodeType));

            if (hit >= 0)
            {
                if (!selection.Contains(hit)) { selection.Clear(); selection.Add(hit); }
                ClearConnSel();
                foreach (var t in types)
                {
                    var tt = t;
                    menu.AddItem(new GUIContent("Change Type/" + t), false, () => SetTypeOfSelection(tt));
                }
                if (selection.Count == 1)
                    foreach (var t in types)
                    {
                        var tt = t;
                        int from = hit;
                        menu.AddItem(new GUIContent("Add Connected Node/" + t), false,
                            () => AddNode(tt, Snap(lookup[from].position + new Vector2(80, 0)), from));
                    }
                if (selection.Count >= 2)
                {
                    menu.AddItem(new GUIContent("Connect Selected (Chain)"), false, ConnectSelectedChain);
                    menu.AddItem(new GUIContent("Connect Selected To First (Star)"), false, ConnectSelectedStar);
                }
                menu.AddItem(new GUIContent("Disconnect All"), false, DisconnectSelection);
                menu.AddSeparator("");
                menu.AddItem(new GUIContent("Duplicate _%d"), false, DuplicateSelection);
                menu.AddItem(new GUIContent("Delete"), false, DeleteSelection);
            }
            else if (ConnectionAt(c) is SkillConnection con)
            {
                selection.Clear();
                selConnA = con.a;
                selConnB = con.b;
                menu.AddItem(new GUIContent("Delete Connection"), false, DeleteSelection);
            }
            else
            {
                foreach (var t in types)
                {
                    var tt = t;
                    menu.AddItem(new GUIContent("Add Node/" + t), false, () => AddNode(tt, world, -1));
                }
                if (selection.Count == 1)
                {
                    int from = selection[0];
                    foreach (var t in types)
                    {
                        var tt = t;
                        menu.AddItem(new GUIContent("Add Node Connected To Selected/" + t), false, () => AddNode(tt, world, from));
                    }
                }
                menu.AddSeparator("");
                menu.AddItem(new GUIContent("Frame All"), false, () => FrameNodes(false));
            }
            menu.ShowAsContext();
        }

        // ───────────────────────── 편집 동작 ─────────────────────────

        void Modify(string undoName, Action action)
        {
            Undo.RecordObject(asset, undoName);
            action();
            EditorUtility.SetDirty(asset);
            so.Update();
            RebuildLookup();
            Repaint();
        }

        void AddNode(SkillNodeType type, Vector2 worldPos, int connectTo)
        {
            Modify("Add Skill Node", () =>
            {
                var n = asset.AddNode(type, worldPos);
                if (connectTo >= 0) asset.Connect(connectTo, n.id);
                selection.Clear();
                selection.Add(n.id);
            });
        }

        void DeleteSelection()
        {
            if (selConnA >= 0)
            {
                int a = selConnA, b = selConnB;
                Modify("Delete Skill Connection", () => asset.Disconnect(a, b));
                ClearConnSel();
                return;
            }
            if (selection.Count == 0) return;
            var ids = selection.ToList();
            Modify("Delete Skill Nodes", () => { foreach (var id in ids) asset.RemoveNode(id); });
            selection.Clear();
        }

        void DuplicateSelection()
        {
            if (selection.Count == 0) return;
            var ids = selection.ToList();
            Modify("Duplicate Skill Nodes", () =>
            {
                var map = new Dictionary<int, int>();
                foreach (var id in ids)
                {
                    if (!lookup.TryGetValue(id, out var src)) continue;
                    var copy = src.Clone();
                    copy.id = asset.nextId++;
                    copy.position += new Vector2(40, 40);
                    asset.nodes.Add(copy);
                    map[id] = copy.id;
                }
                foreach (var con in asset.connections.ToList())
                    if (map.TryGetValue(con.a, out var na) && map.TryGetValue(con.b, out var nb))
                        asset.Connect(na, nb);
                selection.Clear();
                selection.AddRange(map.Values);
            });
        }

        void SetTypeOfSelection(SkillNodeType t)
        {
            var ids = selection.ToList();
            Modify("Change Skill Node Type", () => { foreach (var id in ids) if (lookup.TryGetValue(id, out var n)) n.type = t; });
        }

        void ConnectSelectedChain()
        {
            var ids = selection.ToList();
            Modify("Connect Skill Nodes", () => { for (int i = 1; i < ids.Count; i++) asset.Connect(ids[i - 1], ids[i]); });
        }

        void ConnectSelectedStar()
        {
            var ids = selection.ToList();
            Modify("Connect Skill Nodes", () => { for (int i = 1; i < ids.Count; i++) asset.Connect(ids[0], ids[i]); });
        }

        void DisconnectSelection()
        {
            var ids = new HashSet<int>(selection);
            Modify("Disconnect Skill Nodes", () => asset.connections.RemoveAll(c => ids.Contains(c.a) || ids.Contains(c.b)));
        }

        /// <summary>선택 노드들을 무게중심 기준 원형으로 배치 (PoE의 원형 클러스터용).</summary>
        void ArrangeSelectionInCircle(float radius)
        {
            var nodes = selection.Where(lookup.ContainsKey).Select(id => lookup[id]).ToList();
            if (nodes.Count < 2) return;
            Modify("Arrange Skill Nodes", () =>
            {
                var center = Vector2.zero;
                foreach (var n in nodes) center += n.position;
                center /= nodes.Count;
                for (int i = 0; i < nodes.Count; i++)
                {
                    float ang = (i / (float)nodes.Count) * Mathf.PI * 2f - Mathf.PI / 2f;
                    nodes[i].position = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
                }
            });
        }

        void FrameNodes(bool selectedOnly)
        {
            if (asset == null || canvasSize.x < 1) return;
            var list = selectedOnly ? selection.Where(lookup.ContainsKey).Select(id => lookup[id]).ToList() : asset.nodes;
            if (list.Count == 0) { pan = Vector2.zero; zoom = 1f; Repaint(); return; }
            var min = list[0].position;
            var max = min;
            foreach (var n in list) { min = Vector2.Min(min, n.position); max = Vector2.Max(max, n.position); }
            var size = max - min + new Vector2(160, 160);
            zoom = Mathf.Clamp(Mathf.Min(canvasSize.x / size.x, canvasSize.y / size.y), 0.1f, 1.5f);
            pan = -(min + max) * 0.5f;
            Repaint();
        }

        // ───────────────────────── 그리기 ─────────────────────────

        void DrawCanvas()
        {
            EditorGUI.DrawRect(new Rect(Vector2.zero, canvasSize), new Color(0.11f, 0.11f, 0.13f));
            DrawGrid(GridSize, 0.04f);
            DrawGrid(GridSize * 5, 0.09f);

            // 원점 표시
            var o = W2C(Vector2.zero);
            Handles.color = new Color(1, 1, 1, 0.15f);
            Handles.DrawLine(new Vector3(o.x - 10, o.y), new Vector3(o.x + 10, o.y));
            Handles.DrawLine(new Vector3(o.x, o.y - 10), new Vector3(o.x, o.y + 10));

            // 연결선
            float lineW = Mathf.Clamp(4f * zoom, 1.5f, 6f);
            foreach (var con in asset.connections)
            {
                if (!lookup.TryGetValue(con.a, out var a) || !lookup.TryGetValue(con.b, out var b)) continue;
                bool sel = IsConnSelected(con);
                bool related = selection.Contains(con.a) || selection.Contains(con.b);
                Handles.color = sel ? new Color(1f, 0.55f, 0.1f) : related ? new Color(0.85f, 0.8f, 0.6f) : new Color(0.45f, 0.42f, 0.38f);
                Handles.DrawAAPolyLine(sel ? lineW + 3f : lineW, W2C(a.position), W2C(b.position));
            }

            if (drag == DragMode.Connect && lookup.TryGetValue(connectFrom, out var from))
            {
                int target = NodeAt(mouse);
                Handles.color = target >= 0 && asset.HasConnection(connectFrom, target) ? new Color(1f, 0.3f, 0.3f) : new Color(1f, 0.9f, 0.3f);
                Handles.DrawAAPolyLine(lineW + 1f, W2C(from.position), mouse);
            }

            foreach (var n in asset.nodes) DrawNode(n);

            if (drag == DragMode.Box)
            {
                var r = RectFromPoints(dragStartMouse, mouse);
                Handles.DrawSolidRectangleWithOutline(r, new Color(0.3f, 0.6f, 1f, 0.12f), new Color(0.4f, 0.7f, 1f, 0.8f));
            }

            if (drag == DragMode.None && hoverNode >= 0 && lookup.TryGetValue(hoverNode, out var hn))
                DrawTooltip(hn);
        }

        void DrawGrid(float spacing, float alpha)
        {
            float s = spacing * zoom;
            if (s < 8f) return;
            var origin = W2C(Vector2.zero);
            Handles.color = new Color(1, 1, 1, alpha);
            for (float x = Mathf.Repeat(origin.x, s); x < canvasSize.x; x += s)
                Handles.DrawLine(new Vector3(x, 0), new Vector3(x, canvasSize.y));
            for (float y = Mathf.Repeat(origin.y, s); y < canvasSize.y; y += s)
                Handles.DrawLine(new Vector3(0, y), new Vector3(canvasSize.x, y));
        }

        // Handles.DrawSolidDisc/DrawWireDisc(thickness)는 GUI 공간에서 깨져 보여서 폴리곤으로 직접 그린다.
        static readonly Vector3[] circleBuf = new Vector3[49];

        static Vector3[] CirclePoints(Vector2 c, float r)
        {
            int seg = circleBuf.Length - 1;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                circleBuf[i] = new Vector3(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r, 0f);
            }
            return circleBuf;
        }

        static void FillCircle(Vector2 c, float r, Color col)
        {
            Handles.color = col;
            Handles.DrawAAConvexPolygon(CirclePoints(c, r));
        }

        static void RingCircle(Vector2 c, float r, float width, Color col)
        {
            Handles.color = col;
            Handles.DrawAAPolyLine(width, CirclePoints(c, r));
        }

        void DrawNode(SkillTreeNode n)
        {
            var c = W2C(n.position);
            float r = Radius(n.type) * zoom;
            if (c.x < -r - 100 || c.y < -r - 40 || c.x > canvasSize.x + r + 100 || c.y > canvasSize.y + r + 40) return;

            bool sel = selection.Contains(n.id);
            bool hover = n.id == hoverNode;
            var col = TypeColor(n.type);
            float ring = Mathf.Max(1.5f, 3f * zoom);

            if (sel) FillCircle(c, r + 5f * Mathf.Max(zoom, 0.5f), new Color(1f, 0.8f, 0.2f, 0.9f));
            FillCircle(c, r, new Color(0.06f, 0.06f, 0.07f));

            if (n.icon != null && n.icon.texture != null)
            {
                var tex = n.icon.texture;
                var tr = n.icon.textureRect;
                var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                float s = r * 1.4f;
                GUI.DrawTextureWithTexCoords(new Rect(c.x - s / 2, c.y - s / 2, s, s), tex, uv);
            }
            else
            {
                FillCircle(c, r * 0.6f, col * new Color(0.45f, 0.45f, 0.45f, 1f));
            }

            var ringCol = hover ? Color.white : col;
            RingCircle(c, r, ring, ringCol);
            switch (n.type)
            {
                case SkillNodeType.Notable:
                    RingCircle(c, r * 0.8f, ring * 0.6f, ringCol);
                    break;
                case SkillNodeType.Keystone:
                    RingCircle(c, r + ring * 1.8f, ring * 0.7f, ringCol);
                    RingCircle(c, r * 0.8f, ring * 0.6f, ringCol);
                    break;
                case SkillNodeType.Mastery:
                    var d = r * 0.85f;
                    Handles.color = ringCol;
                    Handles.DrawAAPolyLine(ring * 0.8f, c + new Vector2(0, -d), c + new Vector2(d, 0), c + new Vector2(0, d), c + new Vector2(-d, 0), c + new Vector2(0, -d));
                    break;
                case SkillNodeType.Start:
                    RingCircle(c, r * 0.7f, ring, ringCol);
                    break;
            }

            bool important = n.type != SkillNodeType.Minor;
            if (showLabels && (zoom >= 0.7f || (important && zoom >= 0.3f)))
            {
                labelStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(10 * zoom), 8, 14);
                labelStyle.fontStyle = important ? FontStyle.Bold : FontStyle.Normal;
                GUI.Label(new Rect(c.x - 90, c.y + r + 3, 180, 20), n.name, labelStyle);
            }
        }

        void DrawTooltip(SkillTreeNode n)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b><size=13>").Append(n.name).Append("</size></b>  <color=#999>#").Append(n.id).Append("</color>\n");
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(TypeColor(n.type))).Append(">").Append(n.type).Append("</color>");
            var d = n.data;
            if (d != null)
            {
                sb.Append("  <color=#999>cost ").Append(d.cost).Append(d.maxRank > 1 ? $" / rank {d.maxRank}" : "").Append("</color>");
                sb.Append("\n<color=#777>").Append(d.GetType().Name).Append(" : ").Append(d.id).Append("</color>");
                var body = d.GetTooltip();
                if (body.Length > 0) sb.Append("\n<color=#8ab4ff>").Append(body).Append("</color>");
            }
            else sb.Append("\n<color=#e08060>NodeData 없음</color>");

            var content = new GUIContent(sb.ToString());
            float w = 240f;
            float h = tooltipStyle.CalcHeight(content, w);
            var p = mouse + new Vector2(18, 18);
            if (p.x + w > canvasSize.x) p.x = mouse.x - w - 10;
            if (p.y + h > canvasSize.y) p.y = mouse.y - h - 10;
            var box = new Rect(p.x, p.y, w, h);
            EditorGUI.DrawRect(box, new Color(0.08f, 0.08f, 0.09f, 0.97f));
            GUI.Box(box, content, tooltipStyle);
        }

        // ───────────────────────── 인스펙터 패널 ─────────────────────────

        void DrawInspector()
        {
            inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll);
            GUILayout.Space(6);
            EditorGUIUtility.labelWidth = 95;

            int index = selection.Count == 1 ? asset.IndexOf(selection[0]) : -1;
            if (index >= 0) DrawNodeInspector(index);
            else if (selection.Count > 1) DrawMultiInspector();
            else if (selConnA >= 0) DrawConnectionInspector();
            else DrawTreeInspector();

            EditorGUILayout.EndScrollView();
        }

        void DrawNodeInspector(int index)
        {
            var node = asset.nodes[index];
            var p = so.FindProperty("nodes").GetArrayElementAtIndex(index);

            EditorGUILayout.LabelField("Skill Node", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(p.FindPropertyRelative("id"));
            foreach (var name in new[] { "name", "type", "position", "icon", "data" })
                EditorGUILayout.PropertyField(p.FindPropertyRelative(name), true);

            EditorGUILayout.Space(8);
            DrawNodeDataSection(node);

            EditorGUILayout.Space(8);
            var neighbors = asset.connections.Where(c => c.Touches(node.id)).Select(c => c.Other(node.id)).ToList();
            EditorGUILayout.LabelField($"Connections ({neighbors.Count})", EditorStyles.boldLabel);
            foreach (var other in neighbors)
            {
                lookup.TryGetValue(other, out var on);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(on != null ? $"#{other}  {on.name}" : $"#{other} (missing)");
                    if (GUILayout.Button("Select", EditorStyles.miniButtonLeft, GUILayout.Width(48)))
                    {
                        int o = other;
                        pendingAction = () => { selection.Clear(); selection.Add(o); };
                    }
                    if (GUILayout.Button("X", EditorStyles.miniButtonRight, GUILayout.Width(22)))
                    {
                        int a = node.id, b = other;
                        pendingAction = () => Modify("Disconnect Skill Nodes", () => asset.Disconnect(a, b));
                    }
                }
            }

            EditorGUILayout.Space(8);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Duplicate")) pendingAction = DuplicateSelection;
                if (GUILayout.Button("Delete")) pendingAction = DeleteSelection;
            }
        }

        /// <summary>선택 노드의 NodeData를 같은 패널에서 바로 편집 / 생성 / 복제.</summary>
        void DrawNodeDataSection(SkillTreeNode node)
        {
            EditorGUILayout.LabelField("Node Data", EditorStyles.boldLabel);
            var data = node.data;
            if (data == null)
            {
                EditorGUILayout.HelpBox("NodeData가 없습니다. 새로 만들거나 위 Data 필드에 기존 에셋을 넣으세요.", MessageType.Info);
                if (GUILayout.Button("Create NodeData")) ShowCreateDataMenu(new List<int> { node.id });
                return;
            }

            int shared = asset.nodes.Count(n => n.data == data);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{data.GetType().Name}" + (shared > 1 ? $"  (노드 {shared}개가 공유)" : ""), EditorStyles.miniLabel);
                if (GUILayout.Button("Ping", EditorStyles.miniButtonLeft, GUILayout.Width(40))) EditorGUIUtility.PingObject(data);
                if (GUILayout.Button(new GUIContent("Make Unique", "이 노드 전용 복사본을 만들어 연결"), EditorStyles.miniButtonRight, GUILayout.Width(85)))
                {
                    int id = node.id;
                    pendingAction = () =>
                    {
                        var copy = NodeDataEditorUtil.Create(asset, data.GetType(), lookup[id].name, data);
                        Modify("Make NodeData Unique", () => lookup[id].data = copy);
                    };
                }
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                UnityEditor.Editor.CreateCachedEditor(data, null, ref dataEditor);
                dataEditor.OnInspectorGUI();
            }
        }

        /// <summary>NodeData 타입(하위 클래스 포함)을 골라 노드마다 새 에셋을 만들어 연결.</summary>
        void ShowCreateDataMenu(List<int> nodeIds)
        {
            var types = NodeDataEditorUtil.NodeDataTypes();
            void CreateFor(Type type)
            {
                var created = new Dictionary<int, NodeData>();
                foreach (var id in nodeIds)
                    if (lookup.TryGetValue(id, out var n))
                        created[id] = NodeDataEditorUtil.Create(asset, type, n.name);
                Modify("Create NodeData", () => { foreach (var kv in created) lookup[kv.Key].data = kv.Value; });
            }

            if (types.Count == 1) { pendingAction = () => CreateFor(types[0]); return; }
            var menu = new GenericMenu();
            foreach (var t in types)
            {
                var tt = t;
                menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(t.Name)), false, () => CreateFor(tt));
            }
            menu.ShowAsContext();
        }

        void DrawMultiInspector()
        {
            EditorGUILayout.LabelField($"{selection.Count} Nodes Selected", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("선택 순서대로 Chain 연결됩니다. Star는 첫 번째 선택 노드를 중심으로 연결합니다.", MessageType.None);

            EditorGUI.BeginChangeCheck();
            var first = lookup[selection[0]];
            var t = (SkillNodeType)EditorGUILayout.EnumPopup("Set Type", first.type);
            if (EditorGUI.EndChangeCheck()) pendingAction = () => SetTypeOfSelection(t);

            // NodeData 일괄 지정 (같은 데이터를 공유)
            var datas = selection.Where(lookup.ContainsKey).Select(id => lookup[id].data).Distinct().ToList();
            EditorGUI.showMixedValue = datas.Count > 1;
            EditorGUI.BeginChangeCheck();
            var newData = (NodeData)EditorGUILayout.ObjectField("Set Data", datas.Count == 1 ? datas[0] : null, typeof(NodeData), false);
            if (EditorGUI.EndChangeCheck())
            {
                var ids = selection.ToList();
                pendingAction = () => Modify("Assign NodeData", () => { foreach (var id in ids) lookup[id].data = newData; });
            }
            EditorGUI.showMixedValue = false;

            var missing = selection.Where(id => lookup.TryGetValue(id, out var n) && n.data == null).ToList();
            using (new EditorGUI.DisabledScope(missing.Count == 0))
                if (GUILayout.Button($"Create NodeData for Each Missing ({missing.Count})"))
                    ShowCreateDataMenu(missing);
            EditorGUILayout.Space(6);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Connect Chain")) pendingAction = ConnectSelectedChain;
                if (GUILayout.Button("Connect Star")) pendingAction = ConnectSelectedStar;
            }
            if (GUILayout.Button("Disconnect All")) pendingAction = DisconnectSelection;

            EditorGUILayout.Space(6);
            using (new EditorGUILayout.HorizontalScope())
            {
                circleRadius = EditorGUILayout.FloatField("Circle Radius", circleRadius);
                if (GUILayout.Button("Arrange", GUILayout.Width(70)))
                {
                    float r = circleRadius;
                    pendingAction = () => ArrangeSelectionInCircle(r);
                }
            }

            EditorGUILayout.Space(6);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Duplicate")) pendingAction = DuplicateSelection;
                if (GUILayout.Button("Delete")) pendingAction = DeleteSelection;
            }
        }

        void DrawConnectionInspector()
        {
            EditorGUILayout.LabelField("Connection", EditorStyles.boldLabel);
            lookup.TryGetValue(selConnA, out var a);
            lookup.TryGetValue(selConnB, out var b);
            EditorGUILayout.LabelField("A", a != null ? $"#{a.id}  {a.name}" : "-");
            EditorGUILayout.LabelField("B", b != null ? $"#{b.id}  {b.name}" : "-");
            if (GUILayout.Button("Delete Connection")) pendingAction = DeleteSelection;
        }

        void DrawTreeInspector()
        {
            EditorGUILayout.LabelField("Skill Tree", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(so.FindProperty("treeName"));
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(so.FindProperty("nextId"));

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Statistics", EditorStyles.boldLabel);
            foreach (SkillNodeType t in Enum.GetValues(typeof(SkillNodeType)))
                EditorGUILayout.LabelField(t.ToString(), asset.nodes.Count(n => n.type == t).ToString());
            EditorGUILayout.LabelField("Connections", asset.connections.Count.ToString());
            EditorGUILayout.LabelField("Node Data", asset.nodes.Where(n => n.data != null).Select(n => n.data).Distinct().Count().ToString());
            EditorGUILayout.LabelField("Total Cost", asset.nodes.Sum(n => n.data ? n.data.cost * n.data.maxRank : 0).ToString());

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);
            DrawValidation();

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Controls", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "우클릭: 노드 추가 / 메뉴\n" +
                "좌클릭·드래그: 선택·이동 (빈 곳 드래그 = 박스 선택)\n" +
                "Shift+클릭: 선택 추가/해제\n" +
                "Ctrl+드래그 (노드→노드): 연결 / 이미 연결 시 해제\n" +
                "휠: 줌,  휠클릭 또는 Alt+드래그: 화면 이동\n" +
                "F: 프레임,  Del: 삭제,  Ctrl+D: 복제,  Ctrl+A: 전체 선택",
                MessageType.None);
        }

        void DrawValidation()
        {
            bool ok = true;
            var starts = asset.nodes.Where(n => n.type == SkillNodeType.Start).Select(n => n.id).ToList();
            if (starts.Count == 0) { EditorGUILayout.HelpBox("Start 노드가 없습니다.", MessageType.Warning); ok = false; }

            var dupIds = asset.nodes.GroupBy(n => n.id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (dupIds.Count > 0) { EditorGUILayout.HelpBox("중복 ID: " + string.Join(", ", dupIds), MessageType.Error); ok = false; }

            int broken = asset.connections.Count(c => !lookup.ContainsKey(c.a) || !lookup.ContainsKey(c.b));
            if (broken > 0)
            {
                ok = false;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox($"존재하지 않는 노드를 가리키는 연결 {broken}개", MessageType.Error);
                    if (GUILayout.Button("Fix", GUILayout.Width(40), GUILayout.Height(38)))
                        pendingAction = () => Modify("Remove Broken Connections",
                            () => asset.connections.RemoveAll(c => !lookup.ContainsKey(c.a) || !lookup.ContainsKey(c.b)));
                }
            }

            // 시작 노드에서 도달 불가능한 노드
            var visited = new HashSet<int>(starts);
            var queue = new Queue<int>(starts);
            var adj = new Dictionary<int, List<int>>();
            foreach (var c in asset.connections)
            {
                if (!adj.TryGetValue(c.a, out var la)) adj[c.a] = la = new List<int>();
                if (!adj.TryGetValue(c.b, out var lb)) adj[c.b] = lb = new List<int>();
                la.Add(c.b);
                lb.Add(c.a);
            }
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (adj.TryGetValue(cur, out var list))
                    foreach (var nb in list)
                        if (visited.Add(nb)) queue.Enqueue(nb);
            }
            var unreachable = asset.nodes.Where(n => !visited.Contains(n.id)).Select(n => n.id).ToList();
            if (unreachable.Count > 0 && starts.Count > 0)
            {
                ok = false;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox($"Start에서 도달할 수 없는 노드 {unreachable.Count}개", MessageType.Warning);
                    if (GUILayout.Button("Select", GUILayout.Width(50), GUILayout.Height(38)))
                        pendingAction = () => { selection.Clear(); selection.AddRange(unreachable); FrameNodes(true); };
                }
            }

            // NodeData 누락 (Start 노드는 데이터가 없어도 됨)
            var noData = asset.nodes.Where(n => n.data == null && n.type != SkillNodeType.Start).Select(n => n.id).ToList();
            if (noData.Count > 0)
            {
                ok = false;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.HelpBox($"NodeData가 없는 노드 {noData.Count}개", MessageType.Warning);
                    if (GUILayout.Button("Select", GUILayout.Width(50), GUILayout.Height(38)))
                        pendingAction = () => { selection.Clear(); selection.AddRange(noData); FrameNodes(true); };
                }
            }

            // 서로 다른 NodeData 에셋이 같은 id를 쓰는 경우
            var dupDataIds = asset.nodes.Where(n => n.data != null).Select(n => n.data).Distinct()
                .GroupBy(d => d.id).Where(g => g.Count() > 1 || string.IsNullOrEmpty(g.Key)).Select(g => string.IsNullOrEmpty(g.Key) ? "(빈 id)" : g.Key).ToList();
            if (dupDataIds.Count > 0)
            {
                ok = false;
                EditorGUILayout.HelpBox("NodeData id 중복/누락: " + string.Join(", ", dupDataIds), MessageType.Error);
            }

            if (ok) EditorGUILayout.HelpBox("문제 없음", MessageType.Info);
        }
    }
}
