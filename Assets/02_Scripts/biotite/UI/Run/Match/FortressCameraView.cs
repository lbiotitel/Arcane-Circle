using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 이동요새 하나를 따로 찍는 카메라로 실시간 그림을 만들어 UI에 보여 준다
    public class FortressCameraView : MonoBehaviour
    {
        private const float FOV = 30f;
        private const float PADDING = 1.15f;  // 요새 둘레에 남길 여백 배율

        [SerializeField] private RawImage image;

        private Camera shot;
        private RenderTexture texture;
        private WagonController target;
        private Vector3 offset;   // 처음 잡은 요새 위치에서 카메라까지, 이후로는 바꾸지 않는다

        /// <summary>요새 바로 위에서 내려다보며 찍기 시작한다 (앞이 +x라 우리는 오른쪽, 상대는 왼쪽을 본다).</summary>
        /// <param name="wagonController">찍을 요새</param>
        public void Show(WagonController wagonController)
        {
            target = wagonController;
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
            Frame();
        }

        /// <summary>촬영을 끈다.</summary>
        public void Hide()
        {
            target = null;
            if (shot != null) shot.enabled = false;
        }

        /// <summary>요새 위치만 따라 평행 이동한다 (거리와 각도는 그대로).</summary>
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

        /// <summary>요새 바닥과 기물의 범위를 한 번 재고 바로 위에서 꽉 차게 잡는다.</summary>
        private void Frame()
        {
            Bounds bounds = new Bounds(target.transform.position, Vector3.one);
            foreach (Renderer part in target.GetComponentsInChildren<Renderer>())
                if (part.enabled && !(part is ParticleSystemRenderer) && !(part is LineRenderer)) bounds.Encapsulate(part.bounds);
            shot.fieldOfView = FOV;
            float halfHeight = Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad);
            float distance = Mathf.Max(bounds.extents.z / halfHeight, bounds.extents.x / (halfHeight * shot.aspect)) * PADDING + bounds.extents.y;
            shot.transform.SetPositionAndRotation(bounds.center + Vector3.up * distance, Quaternion.Euler(90f, 0f, 0f));
            offset = shot.transform.position - target.transform.position;
        }

        /// <summary>요새만 찍을 카메라를 만든다.</summary>
        /// <returns>꺼 둔 카메라</returns>
        private Camera CreateCamera()
        {
            Camera camera = new GameObject("FortressCamera").AddComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            return camera;
        }
    }
}
