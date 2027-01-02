using DG.Tweening;
using UnityEngine;

namespace CastleSystem
{
    // 성이 반격할 때 퍼지는 음파 하나: 나타나면 뿔피리를 불고 화면을 휘는 고리를 퍼뜨린다
    public class Shockwave : MonoBehaviour
    {
        private static readonly int PROGRESS = Shader.PropertyToID("_Progress");

        [SerializeField] private MeshRenderer wave;       // 음파 재질을 입힌 판, 크기가 음파의 지름
        [SerializeField] private float duration = 0.6f;   // 끝까지 퍼지는 시간 (초)
        private Material material;                        // 이 음파만 쓰는 재질

        /// <summary>뿔피리를 불고 고리를 퍼뜨린다.</summary>
        private void Start()
        {
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_WAR_HORN);
            material = wave.material;
            material.SetFloat(PROGRESS, 0f);
            material.DOFloat(1f, PROGRESS, duration).SetEase(Ease.OutQuad).SetLink(gameObject);
        }

        /// <summary>이 음파만 쓰던 재질을 없앤다.</summary>
        private void OnDestroy()
        {
            Destroy(material);
        }
    }
}
