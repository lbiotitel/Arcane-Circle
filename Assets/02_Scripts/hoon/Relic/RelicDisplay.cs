using Relics.UI;
using UnityEngine;

namespace Relics
{
    // 진열장 받침대 하나, 유물이 놓이면 F로 살펴볼 수 있다 (비어 있으면 상호작용 없음)
    public class RelicDisplay : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform modelPoint;          // 모델 가운데가 올 위치
        [SerializeField, Min(0.01f)] private float modelSize = 0.35f;   // 모델의 가장 긴 변 (m)
        [SerializeField] private float spinSpeed = 30f;         // 초당 회전 각도
        [SerializeField] private Collider interactCollider;     // 유물이 있을 때만 켜는 상호작용 판정

        private RelicData relic;
        private GameObject model;

        public string PromptText => "살펴보기";

        /// <summary>빈 받침대는 상호작용되지 않게 판정을 끈다.</summary>
        private void Awake()
        {
            interactCollider.enabled = false;
        }

        /// <summary>놓인 모델을 천천히 돌린다.</summary>
        private void Update()
        {
            if (model != null)
            {
                model.transform.RotateAround(modelPoint.position, Vector3.up, spinSpeed * Time.deltaTime);
            }
        }

        /// <summary>유물 모델을 놓고 상호작용을 켠다.</summary>
        /// <param name="data">놓을 유물</param>
        public void Show(RelicData data)
        {
            if (model != null)
            {
                Destroy(model);
            }
            relic = data;
            model = RelicModel.Spawn(data.Prefab, modelPoint, modelSize);
            interactCollider.enabled = true;
        }

        /// <summary>모델을 치우고 빈 받침대로 되돌린다.</summary>
        public void Clear()
        {
            if (model != null)
            {
                Destroy(model);
            }
            relic = null;
            interactCollider.enabled = false;
        }

        /// <summary>이 유물만 크게 띄워 살펴보는 창을 연다.</summary>
        public void Interact()
        {
            if (relic != null)
            {
                Managers.UI.Popup.Open<RelicInspectUI>().Show(relic);
            }
        }
    }
}
