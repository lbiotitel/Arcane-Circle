using UnityEngine;

namespace Enemies
{
    // 파괴의 방에서 부술 대상 하나의 데이터 (모습, 기본 체력, 보상)
    [CreateAssetMenu(fileName = "NewEnemyData", menuName = "Enemies/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [SerializeField] private string id;                         // 저장 데이터가 참조하는 고유 키
        [SerializeField] private string displayName;
        [SerializeField] private RuntimeAnimatorController animator;   // Idle·Walk 애니메이션, 비우면 적 프리팹의 기본 컨트롤러

        [SerializeField, Min(1)] private double baseHp = 10;        // 처치 수 보정 전 기본 체력
        [SerializeField, Min(0)] private double goldReward = 1;     // 처치당 골드
        [SerializeField, Min(0)] private float essenceMultiplier = 1f;   // 정수 공식에 곱하는 배율

        public string Id => id;
        public string DisplayName => displayName;
        public RuntimeAnimatorController Animator => animator;
        public double BaseHp => baseHp;
        public double GoldReward => goldReward;
        public float EssenceMultiplier => essenceMultiplier;
    }
}
