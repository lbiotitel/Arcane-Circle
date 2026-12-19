using RunSystem;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 종족의 이동 요새를 화면 밖 먼 곳에 세워 걷게 하고, 따로 찍은 그림을 UI에 보여 준다
    public class FactionFortressView : MonoBehaviour
    {
        private const float FOV = 45f;
        private const float PADDING = 1.08f;   // 요새 둘레에 남길 여백 배율

        private static readonly Vector3 Stage = new Vector3(1000f, 0f, 0f);             // 다른 카메라에 안 보이는 자리
        private static readonly Quaternion ShotAngle = Quaternion.Euler(12f, 240f, 0f);   // 비스듬한 옆모습, 오른쪽으로 걷는다

        [SerializeField] private RawImage image;
        private Camera shot;
        private RenderTexture texture;

        [SerializeField, Min(0f)] private float walkSpeed = 1.6f;   // 걷는 속도 (m/초)
        private FortressModel model;

        /// <summary>앞 종족의 요새를 치우고 이 종족의 요새를 세워 찍는다.</summary>
        /// <param name="faction">요새를 보일 종족</param>
        /// <param name="background">요새 뒤 바탕색</param>
        public void Show(FactionData faction, Color background)
        {
            if (shot == null) CreateCamera();
            if (model != null) Destroy(model.gameObject);
            model = new GameObject("FactionFortress").AddComponent<FortressModel>();
            model.transform.position = Stage;
            model.Build(faction);
            shot.backgroundColor = background;
            shot.enabled = true;
            Frame();
        }

        /// <summary>요새를 치우고 촬영을 끈다.</summary>
        public void Hide()
        {
            if (model != null) Destroy(model.gameObject);
            model = null;
            if (shot != null) shot.enabled = false;
        }

        /// <summary>요새를 제자리에서 걷게 한다.</summary>
        private void Update()
        {
            if (model != null) model.Advance(walkSpeed * Time.deltaTime);
        }

        /// <summary>요새·카메라와 그림을 정리한다.</summary>
        private void OnDestroy()
        {
            if (model != null) Destroy(model.gameObject);
            if (shot != null) Destroy(shot.gameObject);
            if (texture != null) texture.Release();
        }

        /// <summary>요새의 범위를 재고 여덟 꼭짓점이 모두 들어오는 거리에 카메라를 둔다.</summary>
        private void Frame()
        {
            Bounds bounds = new Bounds(Stage, Vector3.zero);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
                if (!(part is ParticleSystemRenderer)) bounds.Encapsulate(part.bounds);
            float tanY = Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad);
            float tanX = tanY * shot.aspect;
            float distance = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = Vector3.Scale(bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                Vector3 local = Quaternion.Inverse(ShotAngle) * corner;
                distance = Mathf.Max(distance, Mathf.Max(Mathf.Abs(local.x) / tanX, Mathf.Abs(local.y) / tanY) * PADDING - local.z);
            }
            shot.transform.SetPositionAndRotation(bounds.center - ShotAngle * Vector3.forward * distance, ShotAngle);
        }

        /// <summary>그림 칸 크기에 맞춘 카메라와 그림을 만든다.</summary>
        private void CreateCamera()
        {
            Vector2 size = image.rectTransform.rect.size;
            texture = new RenderTexture((int)size.x, (int)size.y, 24) { antiAliasing = 4 };
            image.texture = texture;
            shot = new GameObject("FactionFortressCamera").AddComponent<Camera>();
            shot.clearFlags = CameraClearFlags.SolidColor;
            shot.fieldOfView = FOV;
            shot.nearClipPlane = 0.1f;
            shot.farClipPlane = 100f;
            shot.targetTexture = texture;
            shot.aspect = size.x / size.y;
        }
    }
}
