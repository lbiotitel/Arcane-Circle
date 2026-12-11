using UnityEngine;

namespace Maps
{
    // 다음 방 하나를 가리키는 땅에 박힌 나무 표지판, 노드 종류 아이콘을 보이고 마우스를 올리면 테두리를 켠다
    public class RouteSign : MonoBehaviour
    {
        private const float POST_HEIGHT = 1.1f;
        private const float POST_WIDTH = 0.1f;
        private static readonly Vector3 BOARD_SIZE = new Vector3(1f, 0.7f, 0.08f);
        private const float OUTLINE_MARGIN = 0.08f;   // 테두리가 판자 밖으로 나오는 정도 (m)
        private const float ICON_SIZE = 0.5f;         // 아이콘 긴 변 (m)

        private GameObject outline;

        public MapNode Node { get; private set; }

        /// <summary>기둥·판자·테두리·아이콘을 만들고 노드를 기억한다. 판자에만 클릭용 충돌체를 둔다.</summary>
        /// <param name="node">가리킬 노드</param>
        /// <param name="icon">노드 종류 아이콘, 없으면 빈 판자</param>
        /// <param name="woodMaterial">기둥·판자 재질</param>
        /// <param name="outlineMaterial">강조 테두리 재질</param>
        public void Init(MapNode node, Sprite icon, Material woodMaterial, Material outlineMaterial)
        {
            Node = node;
            float boardY = POST_HEIGHT + BOARD_SIZE.y * 0.5f;
            CreateCube("Post", woodMaterial, new Vector3(0f, (POST_HEIGHT + BOARD_SIZE.y * 0.5f) * 0.5f, 0f), new Vector3(POST_WIDTH, POST_HEIGHT + BOARD_SIZE.y * 0.5f, POST_WIDTH), false);
            CreateCube("Board", woodMaterial, new Vector3(0f, boardY, 0f), BOARD_SIZE, true);
            outline = CreateCube("Outline", outlineMaterial, new Vector3(0f, boardY, BOARD_SIZE.z * 0.5f), new Vector3(BOARD_SIZE.x + OUTLINE_MARGIN * 2f, BOARD_SIZE.y + OUTLINE_MARGIN * 2f, BOARD_SIZE.z * 0.5f), false);   // 판자 뒤로 살짝 큰 판
            outline.SetActive(false);
            if (icon != null) CreateIcon(icon, new Vector3(0f, boardY, -BOARD_SIZE.z * 0.5f - 0.01f));
        }

        /// <summary>강조 테두리를 켜거나 끈다.</summary>
        /// <param name="highlighted">강조할지</param>
        public void SetHighlighted(bool highlighted)
        {
            outline.SetActive(highlighted);
        }

        /// <summary>판자 앞면(-z)에 아이콘을 긴 변 ICON_SIZE로 맞춰 붙인다.</summary>
        /// <param name="icon">아이콘</param>
        /// <param name="localPosition">자기 기준 위치</param>
        private void CreateIcon(Sprite icon, Vector3 localPosition)
        {
            SpriteRenderer spriteRenderer = new GameObject("Icon").AddComponent<SpriteRenderer>();
            spriteRenderer.transform.SetParent(transform, false);
            spriteRenderer.transform.localPosition = localPosition;
            spriteRenderer.sprite = icon;
            Vector3 size = icon.bounds.size;
            spriteRenderer.transform.localScale = Vector3.one * (ICON_SIZE / Mathf.Max(size.x, size.y, 0.001f));
        }

        /// <summary>자식 상자를 만든다.</summary>
        /// <param name="cubeName">오브젝트 이름</param>
        /// <param name="material">재질</param>
        /// <param name="localPosition">자기 기준 위치</param>
        /// <param name="size">크기 (m)</param>
        /// <param name="clickable">클릭용 충돌체를 남길지</param>
        /// <returns>만든 오브젝트</returns>
        private GameObject CreateCube(string cubeName, Material material, Vector3 localPosition, Vector3 size, bool clickable)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = cubeName;
            if (!clickable) Destroy(cube.GetComponent<Collider>());
            cube.transform.SetParent(transform, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = size;
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
            return cube;
        }
    }
}
