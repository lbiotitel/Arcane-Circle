using UnityEngine;

namespace Relics.UI
{
    // 월드 멀리 떨어진 전용 카메라·조명으로 유물 하나를 RenderTexture에 찍는다 (획득 팝업·살펴보기 공용)
    public class RelicPreviewStage : MonoBehaviour
    {
        private const float STAGE_HEIGHT = -5000f;   // 게임 카메라에 보이지 않을 만큼 먼 높이
        private const float STAGE_SPACING = 50f;     // 무대가 여러 개일 때 서로 비추지 않을 간격
        private const float CAMERA_DISTANCE = 2.2f;
        private const float MODEL_SIZE = 0.85f;
        private const float MAX_PITCH = 60f;

        private static int createdCount;

        private Transform pivot;
        private GameObject model;
        private float yaw;
        private float pitch;

        public RenderTexture Texture { get; private set; }

        /// <summary>카메라·조명·RenderTexture를 가진 무대를 새로 만든다.</summary>
        /// <param name="resolution">RenderTexture 한 변 픽셀 수</param>
        /// <returns>만든 무대</returns>
        public static RelicPreviewStage Create(int resolution)
        {
            GameObject root = new GameObject("RelicPreviewStage");
            root.transform.position = new Vector3(createdCount++ * STAGE_SPACING, STAGE_HEIGHT, 0f);
            RelicPreviewStage stage = root.AddComponent<RelicPreviewStage>();
            stage.Build(resolution);
            return stage;
        }

        /// <summary>유물 모델을 무대 가운데에 놓고 방향을 정면으로 되돌린다.</summary>
        /// <param name="relic">보여 줄 유물</param>
        public void Show(RelicData relic)
        {
            if (model != null)
            {
                Destroy(model);
            }
            yaw = 0f;
            pitch = 0f;
            ApplyRotation();
            model = RelicModel.Spawn(relic.Prefab, pivot, MODEL_SIZE);
        }

        /// <summary>드래그 양만큼 돌린다. 위아래는 MAX_PITCH까지.</summary>
        /// <param name="delta">회전 각도 (x = 좌우, y = 위아래)</param>
        public void Rotate(Vector2 delta)
        {
            yaw -= delta.x;
            pitch = Mathf.Clamp(pitch + delta.y, -MAX_PITCH, MAX_PITCH);
            ApplyRotation();
        }

        /// <summary>RenderTexture를 해제한다.</summary>
        private void OnDestroy()
        {
            if (Texture != null)
            {
                Texture.Release();
                Destroy(Texture);
            }
        }

        /// <summary>회전축·카메라·조명 2개·RenderTexture를 만든다.</summary>
        /// <param name="resolution">RenderTexture 한 변 픽셀 수</param>
        private void Build(int resolution)
        {
            Texture = new RenderTexture(resolution, resolution, 24, RenderTextureFormat.ARGB32);
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);

            Camera cam = new GameObject("PreviewCamera").AddComponent<Camera>();
            cam.transform.SetParent(transform, false);
            cam.transform.localPosition = new Vector3(0f, 0f, -CAMERA_DISTANCE);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = CAMERA_DISTANCE * 3f;
            cam.cameraType = CameraType.Preview;   // 렌더러의 전체 화면 효과(RetroFilter)가 알파를 덮지 않게
            cam.allowHDR = false;                  // HDR 중간 버퍼는 알파를 버려서 배경이 검게 나온다
            cam.allowMSAA = false;
            cam.targetTexture = Texture;

            CreateLight("KeyLight", new Vector3(-1.5f, 1.5f, -2f), 3f);
            CreateLight("RimLight", new Vector3(1.5f, 0.5f, 1.5f), 1.5f);
        }

        /// <summary>무대만 비추는 짧은 범위의 점광원을 만든다.</summary>
        /// <param name="lightName">오브젝트 이름</param>
        /// <param name="localPosition">무대 기준 위치</param>
        /// <param name="intensity">밝기</param>
        private void CreateLight(string lightName, Vector3 localPosition, float intensity)
        {
            Light light = new GameObject(lightName).AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = localPosition;
            light.type = LightType.Point;
            light.range = 6f;
            light.intensity = intensity;
        }

        /// <summary>현재 각도를 회전축에 적용한다.</summary>
        private void ApplyRotation()
        {
            pivot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
