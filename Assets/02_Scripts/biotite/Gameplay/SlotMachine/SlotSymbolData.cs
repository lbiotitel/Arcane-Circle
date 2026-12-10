using Currencies;
using UnityEngine;

namespace Slots
{
    // 슬롯머신 릴 심볼 하나 (띠 위 칸, 나올 확률, 2·3개 일치 보상)
    [CreateAssetMenu(fileName = "NewSlotSymbolData", menuName = "Slots/Slot Symbol Data")]
    public class SlotSymbolData : ScriptableObject
    {
        [SerializeField] private string id;                       // 저장 데이터가 참조하는 고유 키
        [SerializeField] private string displayName;
        [SerializeField, Min(0)] private int stripIndex;          // 릴 띠 텍스처에서 위에서부터 몇 번째 칸인지
        [SerializeField, Min(0f)] private float weight = 1f;      // 릴마다 이 심볼이 나올 가중치
        [SerializeField] private bool isRare;                     // 앞 릴들이 이 심볼로 맞으면 리치 연출을 할지

        [SerializeField] private ECurrencyType rewardType;        // 일치하면 줄 재화, None이면 꽝
        [SerializeField, Min(0)] private double pairAmount;       // 2개 일치 보상
        [SerializeField, Min(0)] private double tripleAmount;     // 3개 일치 보상

        public string Id => id;
        public string DisplayName => displayName;
        public int StripIndex => stripIndex;
        public float Weight => weight;
        public bool IsRare => isRare;

        public ECurrencyType RewardType => rewardType;
        public double PairAmount => pairAmount;
        public double TripleAmount => tripleAmount;
    }
}
