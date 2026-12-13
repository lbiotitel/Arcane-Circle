using System;
using Maps;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MapEditor
{
    // 테마로 방 몇 개를 미리보기 장면에 지어 두고 길 위 1인칭 시점으로 그린다
    public class MapThemePreview : IDisposable
    {
        private const float EYE_HEIGHT = 1.5f;   // 플레이어 눈높이 (m)

        private readonly PreviewRenderUtility utility;
        private GameObject builderObject;   // 레이아웃·빌더를 붙인 임시 오브젝트, 지은 방이 자식으로 붙는다
        private MapWorldLayout layout;
        private int roomCount;

        public MapThemeData Theme { get; private set; }                                   // 지금 지어 둔 테마
        public float Length => layout != null ? layout.RoomLength * roomCount : 0f;      // 지은 통로 길이 (m)

        /// <summary>어두운 배경과 약한 조명을 가진 미리보기 장면을 만든다.</summary>
        public MapThemePreview()
        {
            utility = new PreviewRenderUtility();
            utility.camera.fieldOfView = 60f;
            utility.camera.nearClipPlane = 0.05f;
            utility.camera.farClipPlane = 200f;
            utility.camera.clearFlags = CameraClearFlags.SolidColor;
            utility.camera.backgroundColor = new Color(0.05f, 0.07f, 0.06f);
            utility.lights[0].intensity = 0.8f;
            utility.lights[0].transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            utility.lights[1].intensity = 0.3f;
            utility.ambientColor = new Color(0.3f, 0.35f, 0.3f);
        }

        /// <summary>지은 방과 미리보기 장면을 정리한다.</summary>
        public void Dispose()
        {
            DestroyRooms();
            utility.Cleanup();
        }

        /// <summary>이전 방을 지우고 테마로 방을 새로 지어 미리보기 장면에 넣는다.</summary>
        /// <param name="theme">지을 테마, null이면 지우기만 한다</param>
        /// <param name="rooms">지을 방 수 (출발 구간 포함)</param>
        public void Rebuild(MapThemeData theme, int rooms)
        {
            DestroyRooms();
            Theme = theme;
            roomCount = rooms;
            if (theme == null) return;
            builderObject = new GameObject("ThemePreview") { hideFlags = HideFlags.HideAndDontSave };
            layout = builderObject.AddComponent<MapWorldLayout>();
            MapCorridorBuilder builder = builderObject.AddComponent<MapCorridorBuilder>();
            SerializedObject serialized = new SerializedObject(builder);
            serialized.FindProperty("layout").objectReferenceValue = layout;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            builder.Build(0, rooms, theme);
            foreach (Transform child in builderObject.GetComponentsInChildren<Transform>(true)) child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            utility.AddSingleGO(builderObject);
        }

        /// <summary>출발점에서 distance만큼 앞으로 간 길 위 눈높이에서 정면을 본 모습을 rect에 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="distance">출발점에서 앞으로 간 거리 (m)</param>
        public void Draw(Rect rect, float distance)
        {
            if (Event.current.type != EventType.Repaint || layout == null) return;
            utility.BeginPreview(rect, GUIStyle.none);
            utility.camera.transform.SetPositionAndRotation(layout.GetRoomStart(0) + layout.Facing * new Vector3(0f, EYE_HEIGHT, distance), layout.Facing);
            utility.camera.Render();
            GUI.DrawTexture(rect, utility.EndPreview(), ScaleMode.StretchToFill, false);
        }

        /// <summary>지어 둔 방과 임시 오브젝트를 지운다.</summary>
        private void DestroyRooms()
        {
            if (builderObject != null) Object.DestroyImmediate(builderObject);
            builderObject = null;
            layout = null;
        }
    }
}
