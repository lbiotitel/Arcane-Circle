using System;
using DG.Tweening;
using UnityEngine;

namespace Breakables
{
    // 풀링되는 파편 하나, 튀어 나가 굴러다니다 수명이 끝나면 작아지며 사라지고 반납을 알린다
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(Rigidbody))]
    public class DebrisPiece : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float shrinkDuration = 0.3f;   // 수명이 끝난 뒤 작아지는 시간 (초)

        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private MeshCollider meshCollider;
        private Rigidbody body;

        public Collider Collider => meshCollider;

        public event Action<DebrisPiece> OnFinished;

        /// <summary>컴포넌트를 찾아 두고 콜라이더를 볼록으로 만든다.</summary>
        private void Awake()
        {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            body = GetComponent<Rigidbody>();
            meshCollider = GetComponent<MeshCollider>();
            if (meshCollider == null) meshCollider = gameObject.AddComponent<MeshCollider>();
            meshCollider.convex = true;
        }

        /// <summary>풀에 돌아갈 때 축소 연출을 멈춘다.</summary>
        private void OnDisable()
        {
            transform.DOKill();
        }

        /// <summary>위치로 순간이동해 메시·재질을 입히고 속도를 줘 날린 뒤 lifetime이 지나면 작아지며 끝낸다.</summary>
        /// <param name="position">시작 위치</param>
        /// <param name="rotation">시작 회전</param>
        /// <param name="scale">크기</param>
        /// <param name="mesh">중심이 원점인 조각 메시</param>
        /// <param name="materials">서브메시 순서대로의 재질 (겉면, 단면, 균열)</param>
        /// <param name="crackBlock">균열 재질 슬롯에 넣을 속성</param>
        /// <param name="velocity">처음 속도</param>
        /// <param name="angularVelocity">처음 회전 속도</param>
        /// <param name="lifetime">사라지기 시작할 때까지의 시간 (초)</param>
        public void Launch(Vector3 position, Quaternion rotation, Vector3 scale, Mesh mesh, Material[] materials, MaterialPropertyBlock crackBlock, Vector3 velocity, Vector3 angularVelocity, float lifetime)
        {
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = scale;
            body.position = position;   // 물리 쪽 위치도 옮겨 이전 위치가 한 프레임 보이지 않게 한다
            body.rotation = rotation;
            meshFilter.sharedMesh = mesh;
            meshCollider.sharedMesh = mesh;
            meshRenderer.sharedMaterials = materials;
            meshRenderer.SetPropertyBlock(crackBlock, MeshFracturer.CRACK_SUBMESH);
            body.linearVelocity = velocity;
            body.angularVelocity = angularVelocity;

            DOTween.Sequence().SetTarget(transform)
                .AppendInterval(lifetime)
                .Append(transform.DOScale(Vector3.zero, shrinkDuration).SetEase(Ease.InBack))
                .OnComplete(() => OnFinished?.Invoke(this));
        }
    }
}
