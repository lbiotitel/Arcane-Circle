using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 마법 카드, 놓인 부품 하나에 걸어 스탯과 이웃 보너스 배율을 영구로 준다
    [CreateAssetMenu(fileName = "NewSpellCard", menuName = "Wagon/Spell Card")]
    public class SpellCardData : WagonPartData
    {
        [SerializeField] private List<EWagonPartKind> spellTargets = new List<EWagonPartKind>();   // 걸 수 있는 종류, 비우면 판자 말고 전부
        [SerializeField] private double bonusScale;                                                // 대상의 이웃 보너스에 더할 배율 (0.5 = ×1.5)

        public IReadOnlyList<EWagonPartKind> SpellTargets => spellTargets;
        public double BonusScale => bonusScale;
    }
}
