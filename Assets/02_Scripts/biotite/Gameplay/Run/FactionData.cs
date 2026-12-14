using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 종족 선택 화면에 보일 종족 하나: 이름·짧은 설명·긴 설명·문장·종족 카드 (색은 FactionStyle)
    [CreateAssetMenu(fileName = "NewFaction", menuName = "Run/Faction Data")]
    public class FactionData : ScriptableObject
    {
        [SerializeField] private EFaction faction;
        [SerializeField] private string displayName;
        [SerializeField] private string summary;                  // 종족 카드에 보일 한 줄
        [SerializeField, TextArea(2, 5)] private string description;   // 골랐을 때 보일 설명
        [SerializeField] private Sprite emblem;                   // 종족 문장, 비워도 됨

        [SerializeField] private List<WagonPartData> cards = new List<WagonPartData>();   // 이 종족 카드 전부, 보일 순서대로

        public EFaction Faction => faction;
        public string DisplayName => displayName;
        public string Summary => summary;
        public string Description => description;
        public Sprite Emblem => emblem;
        public IReadOnlyList<WagonPartData> Cards => cards;
    }
}
