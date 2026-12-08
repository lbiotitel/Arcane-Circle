using System;
using Items;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ItemEditor
{
    // 플레이어 1인칭 카메라에서 본 것처럼 아이템 프리팹을 든 모습으로 그린다
    public class ItemPreview : IDisposable
    {
        private const float CAMERA_FOV = 60f;   // 플레이어 Main Camera와 같은 시야각

        public static readonly Vector3 DefaultHoldPoint = new Vector3(0.4f, -0.3f, 0.8f);   // 씬의 HoldPoint 로컬 위치

        private readonly PreviewRenderUtility utility;
        private GameObject sourcePrefab;   // 지금 인스턴스를 만든 프리팹
        private GameObject instance;

        public Vector3 HoldPoint { get; set; } = DefaultHoldPoint;   // 카메라 기준 HoldPoint 위치

        /// <summary>원점에서 정면을 보는 카메라와 조명을 가진 미리보기 장면을 만든다.</summary>
        public ItemPreview()
        {
            utility = new PreviewRenderUtility();
            Camera camera = utility.camera;
            camera.fieldOfView = CAMERA_FOV;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100f;
            camera.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.22f, 0.22f, 0.25f);
            utility.lights[0].intensity = 1.2f;
            utility.lights[0].transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            utility.lights[1].intensity = 0.6f;
            utility.ambientColor = new Color(0.35f, 0.35f, 0.35f);
        }

        /// <summary>미리보기 장면과 인스턴스를 정리한다.</summary>
        public void Dispose()
        {
            DestroyInstance();
            utility.Cleanup();
        }

        /// <summary>데이터의 프리팹을 HoldPoint + 든 모습 위치에 두고 rect에 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="data">그릴 아이템 데이터, 없으면 빈 화면</param>
        public void Draw(Rect rect, ItemData data)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            SyncInstance(data != null ? data.Prefab : null);
            if (instance != null)
            {
                instance.transform.SetPositionAndRotation(HoldPoint + data.HoldPosition, data.HoldRotation);
            }
            utility.BeginPreview(rect, GUIStyle.none);
            utility.camera.Render();
            Texture texture = utility.EndPreview();
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
        }

        /// <summary>프리팹이 바뀌었으면 기존 인스턴스를 지우고 새로 만든다.</summary>
        /// <param name="prefab">그릴 프리팹</param>
        private void SyncInstance(GameObject prefab)
        {
            if (prefab == sourcePrefab && (prefab == null || instance != null))
            {
                return;
            }
            DestroyInstance();
            sourcePrefab = prefab;
            if (prefab != null)
            {
                instance = utility.InstantiatePrefabInScene(prefab);
            }
        }

        /// <summary>미리보기 인스턴스를 지운다.</summary>
        private void DestroyInstance()
        {
            if (instance != null)
            {
                Object.DestroyImmediate(instance);
            }
            instance = null;
            sourcePrefab = null;
        }
    }
}
