using Items;
using UnityEngine;

namespace Skills
{
    // 모든 스킬의 공통 데이터, 발동 형태별 데이터는 이 클래스를 상속해 만든다
    public abstract class SkillData : ScriptableObject
    {
        [SerializeField] private string id;   // 저장 데이터가 참조하는 고유 키
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 4)] private string description;   // 툴팁에 보일 한 줄 설명
        [SerializeField] private EItemGrade grade;
        [SerializeField] private Sprite icon;
        [SerializeField] private EElementType element;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public EItemGrade Grade => grade;
        public Sprite Icon => icon;
        public EElementType Element => element;
    }
}
