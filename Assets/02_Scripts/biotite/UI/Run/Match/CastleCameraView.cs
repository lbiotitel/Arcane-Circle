using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 성 하나를 따로 찍는 카메라로 실시간 그림을 만들어 UI에 보여 준다
    public class CastleCameraView : MonoBehaviour
    {
        private const float PITCH = 30f;      // 내려다보는 각도 (도), 판 화면과 같다
        private const float DISTANCE = 45f;   // 성에서 물러나는 거리, 직교라 크기는 바뀌지 않는다 (m)
        private const float PADDING = 1.15f;  // 성 둘레에 남길 여백 배율

        [SerializeField] private RawImage image;

        private Camera shot;
        private RenderTexture texture;
        private CastleController target;
        private Vector3 offset;   // 처음 잡은 성 위치에서 카메라까지, 이후로는 바꾸지 않는다

        /// <summary>성을 비스듬히 내려다보며 찍기 시작한다.</summary>
        /// <param name="castleController">찍을 성</param>
        /// <param name="yaw">도는 각도 (도)</param>
        public void Show(CastleController castleController, float yaw)
        {
            target = castleController;
            if (shot == null) shot = CreateCamera();
            Vector2 size = ((RectTransform)image.transform).rect.size;
            if (texture == null || texture.width != (int)size.x || texture.height != (int)size.y)
            {
                if (texture != null) texture.Release();
                texture = new RenderTexture(Mathf.Max(16, (int)size.x), Mathf.Max(16, (int)size.y), 24);
            }
            shot.targetTexture = texture;
            shot.aspect = size.x / Mathf.Max(1f, size.y);
            shot.enabled = true;
            image.texture = texture;
            Frame(yaw);
        }

        /// <summary>촬영을 끈다.</summary>
        public void Hide()
        {
            target = null;
            if (shot != null) shot.enabled = false;
        }

        /// <summary>성 위치만 따라 평행 이동한다 (거리와 각도는 그대로).</summary>
        private void LateUpdate()
        {
            if (target != null) shot.transform.position = target.transform.position + offset;
        }

        /// <summary>카메라와 그림을 정리한다.</summary>
        private void OnDestroy()
        {
            if (shot != null) Destroy(shot.gameObject);
            if (texture != null) texture.Release();
        }

        /// <summary>성 바닥과 기물의 범위를 한 번 재고 비스듬한 각도에서 꽉 차게 잡는다.</summary>
        /// <param name="yaw">도는 각도 (도)</param>
        private void Frame(float yaw)
        {
            Bounds bounds = new Bounds(target.transform.position, Vector3.one);
            foreach (Renderer part in target.GetComponentsInChildren<Renderer>())
                if (part.enabled && !(part is ParticleSystemRenderer) && !(part is LineRenderer)) bounds.Encapsulate(part.bounds);
            Quaternion rotation = Quaternion.Euler(PITCH, yaw, 0f);
            Vector2 half = MeasureHalf(bounds.extents, rotation);
            shot.orthographicSize = Mathf.Max(half.y, half.x / shot.aspect) * PADDING;
            shot.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * DISTANCE, rotation);
            offset = shot.transform.position - target.transform.position;
        }

        /// <summary>범위 상자가 화면에서 차지하는 가로·세로 절반을 구한다.</summary>
        /// <param name="extents">범위 상자의 절반 크기 (m)</param>
        /// <param name="rotation">카메라 각도</param>
        /// <returns>가로·세로 절반 (m)</returns>
        private static Vector2 MeasureHalf(Vector3 extents, Quaternion rotation)
        {
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            return new Vector2(
                Mathf.Abs(right.x) * extents.x + Mathf.Abs(right.y) * extents.y + Mathf.Abs(right.z) * extents.z,
                Mathf.Abs(up.x) * extents.x + Mathf.Abs(up.y) * extents.y + Mathf.Abs(up.z) * extents.z);
        }

        /// <summary>성만 찍을 카메라를 만든다.</summary>
        /// <returns>꺼 둔 카메라</returns>
        private Camera CreateCamera()
        {
            Camera camera = new GameObject("FortressCamera").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;   // 게임 화면과 같은 색감으로 찍는다
            return camera;
        }
    }
}
