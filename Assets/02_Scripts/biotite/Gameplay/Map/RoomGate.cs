using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Maps
{
    // 방 끝을 막는 작은 블록 벽, 열면 가운데부터 양옆으로 밀리며 부서져 사라진다
    public class RoomGate : MonoBehaviour
    {
        private const float SPREAD_DELAY = 0.45f;   // 가운데에서 가장자리까지 부서지기 시작하는 시간 차 (초)
        private const float RANDOM_DELAY = 0.15f;
        private const float BREAK_DURATION = 0.6f;
        private const float PUSH_DISTANCE = 1.2f;   // 블록이 옆으로 밀려나는 거리 (m)
        private const float DROP_DISTANCE = 0.8f;   // 블록이 떨어지는 최대 거리 (m)

        private readonly List<Transform> blocks = new List<Transform>();
        private float halfWidth;
        private bool opened;

        /// <summary>폭·높이를 블록 크기로 나눠 충돌 없는 블록을 쌓는다. 블록마다 무늬 위치를 달리한다.</summary>
        /// <param name="width">벽 폭 (m)</param>
        /// <param name="height">벽 높이 (m)</param>
        /// <param name="blockSize">블록 한 변 (m)</param>
        /// <param name="material">블록 재질 (반복 무늬)</param>
        /// <param name="tileSize">무늬 한 장의 크기 (m)</param>
        /// <param name="random">무늬 위치 난수</param>
        public void Build(float width, float height, float blockSize, Material material, float tileSize, System.Random random)
        {
            halfWidth = width * 0.5f;
            int columns = Mathf.CeilToInt(width / blockSize);
            int rows = Mathf.CeilToInt(height / blockSize);
            float size = width / columns;
            float tiling = size / tileSize;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            for (int x = 0; x < columns; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "GateBlock";
                    ObjectUtility.DestroySafe(cube.GetComponent<Collider>());
                    cube.transform.SetParent(transform, false);
                    cube.transform.localPosition = new Vector3(-halfWidth + (x + 0.5f) * size, (y + 0.5f) * size, 0f);
                    cube.transform.localScale = Vector3.one * size;
                    MeshRenderer meshRenderer = cube.GetComponent<MeshRenderer>();
                    meshRenderer.sharedMaterial = material;
                    block.SetVector("_BaseMap_ST", new Vector4(tiling, tiling, (float)random.NextDouble(), (float)random.NextDouble()));
                    meshRenderer.SetPropertyBlock(block);
                    blocks.Add(cube.transform);
                }
            }
        }

        /// <summary>가운데 블록부터 옆으로 밀리고 떨어지며 작아져 사라지게 한 뒤 벽을 끈다. 이미 열었으면 무시한다.</summary>
        public void Open()
        {
            if (opened) return;
            opened = true;
            float last = 0f;
            foreach (Transform block in blocks)
            {
                Vector3 from = block.localPosition;
                float side = Mathf.Sign(from.x == 0f ? 1f : from.x);
                float delay = Mathf.Abs(from.x) / halfWidth * SPREAD_DELAY + Random.value * RANDOM_DELAY;
                Vector3 to = from + new Vector3(side * PUSH_DISTANCE, -Random.value * DROP_DISTANCE, Random.Range(-0.3f, 0.3f));
                block.DOLocalMove(to, BREAK_DURATION).SetDelay(delay).SetEase(Ease.InQuad).SetLink(block.gameObject);
                block.DOLocalRotate(Random.insideUnitSphere * 90f, BREAK_DURATION).SetDelay(delay).SetLink(block.gameObject);
                block.DOScale(0f, BREAK_DURATION).SetDelay(delay).SetEase(Ease.InBack).SetLink(block.gameObject);
                last = Mathf.Max(last, delay);
            }
            DOVirtual.DelayedCall(last + BREAK_DURATION, () => gameObject.SetActive(false)).SetLink(gameObject);
        }
    }
}
