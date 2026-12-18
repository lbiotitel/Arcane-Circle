using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PieceEditor
{
    // 기물 모형 프리팹을 칸 안에 그리고 끌면 돌려 보여 준다
    public class PieceModelPreview : IDisposable
    {
        private const float CAMERA_DISTANCE = 10f;   // 카메라와 모형 거리 (m)
        private const float MARGIN = 1.05f;          // 모형 둘레 여백 배율
        private const float DRAG_SPEED = 0.6f;       // 1픽셀 끌 때 도는 각도
        private const float MAX_PITCH = 89f;

        private readonly PreviewRenderUtility utility;
        private GameObject sourcePrefab;   // 지금 인스턴스를 만든 프리팹
        private GameObject instance;
        private Bounds bounds;             // 인스턴스를 감싸는 상자

        private Vector2 angles = new Vector2(28f, 33f);   // 카메라 좌우·위아래 각도, 처음은 기물 그림과 같은 방향

        /// <summary>카메라와 조명을 가진 미리보기 장면을 만든다.</summary>
        public PieceModelPreview()
        {
            utility = new PreviewRenderUtility();
            Camera camera = utility.camera;
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = CAMERA_DISTANCE * 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.22f, 0.22f, 0.25f);
            utility.ambientColor = new Color(0.5f, 0.5f, 0.55f);
            utility.lights[0].intensity = 1.3f;
            utility.lights[1].intensity = 0.35f;
        }

        /// <summary>미리보기 장면과 인스턴스를 정리한다.</summary>
        public void Dispose()
        {
            DestroyInstance();
            utility.Cleanup();
        }

        /// <summary>모형을 칸에 그리고 끌기 입력으로 돌린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="prefab">그릴 모형 프리팹</param>
        public void Draw(Rect rect, GameObject prefab)
        {
            HandleDrag(rect);
            if (Event.current.type != EventType.Repaint) return;
            SyncInstance(prefab);
            Quaternion rotation = Quaternion.Euler(angles.y, angles.x, 0f);
            Camera camera = utility.camera;
            camera.orthographicSize = bounds.extents.magnitude * MARGIN;
            camera.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * CAMERA_DISTANCE, rotation);
            utility.lights[0].transform.rotation = rotation * Quaternion.Euler(15f, -23f, 0f);
            utility.lights[1].transform.rotation = rotation * Quaternion.Euler(-13f, 52f, 0f);
            utility.BeginPreview(rect, GUIStyle.none);
            utility.Render(true);
            GUI.DrawTexture(rect, utility.EndPreview(), ScaleMode.StretchToFill, false);
        }

        /// <summary>칸 안에서 누르고 끌면 카메라 각도를 바꾼다.</summary>
        /// <param name="rect">입력을 받을 영역</param>
        private void HandleDrag(Rect rect)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            switch (current.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!rect.Contains(current.mousePosition)) return;
                    GUIUtility.hotControl = control;
                    current.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) return;
                    angles.x += current.delta.x * DRAG_SPEED;
                    angles.y = Mathf.Clamp(angles.y + current.delta.y * DRAG_SPEED, -MAX_PITCH, MAX_PITCH);
                    current.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) return;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    break;
            }
        }

        /// <summary>프리팹이 바뀌었으면 인스턴스를 새로 만들고 크기를 잰다.</summary>
        /// <param name="prefab">그릴 프리팹</param>
        private void SyncInstance(GameObject prefab)
        {
            if (prefab == sourcePrefab && instance != null) return;
            DestroyInstance();
            sourcePrefab = prefab;
            instance = utility.InstantiatePrefabInScene(prefab);
            instance.transform.position = Vector3.zero;
            bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
        }

        /// <summary>미리보기 인스턴스를 지운다.</summary>
        private void DestroyInstance()
        {
            if (instance != null) Object.DestroyImmediate(instance);
            instance = null;
            sourcePrefab = null;
        }
    }
}
