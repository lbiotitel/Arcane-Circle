using UnityEngine;

namespace Items
{
    // 모든 아이템의 공통 데이터, 종류별 데이터는 이 클래스를 상속해 만든다
    public abstract class ItemData : ScriptableObject
    {
        [SerializeField] private string id;                  // 저장 데이터가 참조하는 고유 키
        [SerializeField] private string displayName;
        [SerializeField] private EItemGrade grade;
        [SerializeField, TextArea] private string description;   // 툴팁에 보일 설명
        [SerializeField, Min(0)] private int price;          // 상점 기본가 (골드)
        [SerializeField] private GameObject prefab;          // 월드에 놓이는 아이템 프리팹
        [SerializeField] private Vector3 holdPosition;       // 들었을 때 HoldPoint 기준 위치
        [SerializeField] private Vector3 holdRotation;       // 들었을 때 HoldPoint 기준 회전 (오일러)

        public string Id => id;
        public string DisplayName => displayName;
        public EItemGrade Grade => grade;
        public string Description => description;
        public int Price => price;
        public GameObject Prefab => prefab;
        public Vector3 HoldPosition => holdPosition;
        public Quaternion HoldRotation => Quaternion.Euler(holdRotation);
    }
}
