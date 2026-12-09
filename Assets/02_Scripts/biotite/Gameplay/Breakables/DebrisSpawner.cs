using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Breakables
{
    // 부서진 대상 자리에 실제 메시 조각을 풀에서 꺼내 터뜨린다, 조각 패턴은 메시별로 미리 만들어 둔다
    public class DebrisSpawner : MonoBehaviour
    {
        private static readonly int CrackAmountId = Shader.PropertyToID("_CrackAmount");
        private static readonly int CrackSizeId = Shader.PropertyToID("_CrackSize");
        private static readonly int GoldenId = Shader.PropertyToID("_Golden");

        private const int PATTERN_COUNT = 3;   // 메시마다 만들어 두는 조각 패턴 수

        [SerializeField] private DebrisPiece piecePrefab;
        [SerializeField, Min(0)] private int prewarm = 48;   // 시작할 때 미리 만들어 둘 조각 수
        private ObjectPool<DebrisPiece> pool;
        private readonly List<Collider> pieceColliders = new List<Collider>();   // 만든 조각 전부 (서로·플레이어와 충돌을 끄려고)
        private Collider playerCollider;

        [SerializeField] private Vector2Int pieceCountRange = new Vector2Int(8, 16);   // 조각 수 최소·최대
        [SerializeField] private Vector2 sizeRange = new Vector2(1f, 10f);             // 이 크기 범위에서 조각 수가 최소→최대로 늘어남 (m)
        private readonly Dictionary<Mesh, MeshFracturer.Piece[][]> cache = new Dictionary<Mesh, MeshFracturer.Piece[][]>();

        [SerializeField] private Material innerMaterial;   // 잘린 단면 재질
        [SerializeField] private Material crackMaterial;   // 대상과 같은 균열 덧칠 재질
        private MaterialPropertyBlock crackBlock;
        private readonly Material[] materials = new Material[MeshFracturer.CRACK_SUBMESH + 1];

        [SerializeField, Min(0f)] private float burstSpeed = 6f;     // 중심에서 바깥으로 튀는 속도
        [SerializeField, Min(0f)] private float upSpeed = 3f;        // 위로 더 튀는 속도
        [SerializeField, Min(0f)] private float spinSpeed = 8f;      // 최대 회전 속도
        [SerializeField, Min(0f)] private float lifetime = 1.5f;     // 사라지기 시작할 때까지의 시간 (초)

        /// <summary>조각 풀을 만들고 미리 채운다.</summary>
        private void Awake()
        {
            crackBlock = new MaterialPropertyBlock();
            pool = new ObjectPool<DebrisPiece>(
                CreatePiece,
                piece => piece.gameObject.SetActive(true),
                piece => piece.gameObject.SetActive(false),
                piece => { if (piece != null) Destroy(piece.gameObject); });
            List<DebrisPiece> temp = new List<DebrisPiece>(prewarm);
            for (int i = 0; i < prewarm; i++)
            {
                temp.Add(pool.Get());
            }
            foreach (DebrisPiece piece in temp)
            {
                pool.Release(piece);
            }
        }

        /// <summary>풀을 정리한다.</summary>
        private void OnDestroy()
        {
            pool?.Dispose();
        }

        /// <summary>플레이어를 받아 모든 조각이 플레이어와 부딪히지 않게 한다.</summary>
        /// <param name="player">생성된 플레이어</param>
        public void Init(Player player)
        {
            playerCollider = player != null ? player.GetComponent<CharacterController>() : null;
            if (playerCollider == null) return;
            foreach (Collider pieceCollider in pieceColliders)
            {
                Physics.IgnoreCollision(pieceCollider, playerCollider);
            }
        }

        /// <summary>대상 메시의 조각 패턴이 없으면 미리 만든다.</summary>
        /// <param name="obj">곧 부술 대상</param>
        public void Prepare(BreakableObject obj)
        {
            GetPatterns(obj);
        }

        /// <summary>대상 자리에 조각 패턴 하나를 골라 터뜨린다.</summary>
        /// <param name="obj">부서진 대상 (풀에 돌아가기 전)</param>
        public void Play(BreakableObject obj)
        {
            MeshFracturer.Piece[][] patterns = GetPatterns(obj);
            if (patterns == null) return;
            MeshRenderer source = obj.GetComponentInChildren<MeshRenderer>();
            Transform model = source.transform;

            materials[0] = source.sharedMaterials[0];
            materials[1] = innerMaterial;
            materials[MeshFracturer.CRACK_SUBMESH] = crackMaterial;
            crackBlock.SetFloat(CrackAmountId, 1f);
            crackBlock.SetFloat(CrackSizeId, source.bounds.size.magnitude);
            crackBlock.SetFloat(GoldenId, obj.IsGolden ? 1f : 0f);

            Vector3 origin = source.bounds.center;
            foreach (MeshFracturer.Piece piece in patterns[Random.Range(0, patterns.Length)])
            {
                DebrisPiece debris = pool.Get();
                Vector3 position = model.TransformPoint(piece.Center);
                Vector3 velocity = (position - origin).normalized * burstSpeed * Random.Range(0.7f, 1.3f) + Vector3.up * upSpeed;
                debris.Launch(position, model.rotation, model.lossyScale, piece.Mesh, materials, crackBlock, velocity, Random.insideUnitSphere * spinSpeed, lifetime * Random.Range(0.8f, 1.2f));
            }
        }

        /// <summary>대상 메시의 조각 패턴을 반환한다. 없으면 크기에 맞는 조각 수로 만든다.</summary>
        /// <param name="obj">대상</param>
        /// <returns>조각 패턴 목록, 메시가 없거나 읽을 수 없으면 null</returns>
        private MeshFracturer.Piece[][] GetPatterns(BreakableObject obj)
        {
            MeshFilter filter = obj.GetComponentInChildren<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null) return null;
            if (cache.TryGetValue(mesh, out MeshFracturer.Piece[][] patterns)) return patterns;
            if (!mesh.isReadable)
            {
                Logger.LogWarning($"[DebrisSpawner] {mesh.name} is not readable. Enable Read/Write on its model.");
                cache.Add(mesh, null);
                return null;
            }

            float size = filter.GetComponent<MeshRenderer>().bounds.size.magnitude;
            float t = Mathf.InverseLerp(sizeRange.x, sizeRange.y, size);
            int count = Mathf.RoundToInt(Mathf.Lerp(pieceCountRange.x, pieceCountRange.y, t));
            patterns = new MeshFracturer.Piece[PATTERN_COUNT][];
            for (int i = 0; i < PATTERN_COUNT; i++)
            {
                patterns[i] = MeshFracturer.Fracture(mesh, count);
            }
            cache.Add(mesh, patterns);
            return patterns;
        }

        /// <summary>조각을 이 스포너 아래에 만들고, 다른 조각·플레이어와 부딪히지 않게 한 뒤 반납 이벤트를 연결한다.</summary>
        /// <returns>만든 조각</returns>
        private DebrisPiece CreatePiece()
        {
            DebrisPiece piece = Instantiate(piecePrefab, transform);
            foreach (Collider other in pieceColliders)
            {
                Physics.IgnoreCollision(piece.Collider, other);
            }
            if (playerCollider != null) Physics.IgnoreCollision(piece.Collider, playerCollider);
            pieceColliders.Add(piece.Collider);
            piece.OnFinished += pool.Release;
            return piece;
        }
    }
}
