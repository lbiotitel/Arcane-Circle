using UnityEngine;

namespace Breakables
{
    // 파괴의 방에서 부술 대상 하나의 데이터 (모습, 기본 체력, 보상)
    [CreateAssetMenu(fileName = "NewBreakableObjectData", menuName = "Breakables/Breakable Object Data")]
    public class BreakableObjectData : ScriptableObject
    {
        [SerializeField] private string id;                         // 저장 데이터가 참조하는 고유 키
        [SerializeField] private string displayName;
        [SerializeField] private GameObject prefab;                 // 부술 오브젝트 모델
        [SerializeField, Min(1)] private double baseHp = 10;        // 처치 수 보정 전 기본 체력
        [SerializeField, Min(0)] private double goldReward = 1;     // 처치당 골드
        [SerializeField] private Sprite sprite;                     // 스프라이트 적 모습, 비우면 적 프리팹의 기본 스프라이트
        [SerializeField, Min(0)] private float essenceMultiplier = 1f;   // 정수 공식에 곱하는 배율

        public string Id => id;
        public string DisplayName => displayName;
        public GameObject Prefab => prefab;
        public double BaseHp => baseHp;
        public double GoldReward => goldReward;
        public Sprite Sprite => sprite;
        public float EssenceMultiplier => essenceMultiplier;
    }
}
