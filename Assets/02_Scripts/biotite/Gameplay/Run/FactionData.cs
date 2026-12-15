using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 종족 선택 화면에 보일 종족 하나: 이름·설명·문장·왕 그림·패시브·자주 나오는 태그·종족 카드·이동 요새 (색은 FactionStyle)
    [CreateAssetMenu(fileName = "NewFaction", menuName = "Run/Faction Data")]
    public class FactionData : ScriptableObject
    {
        [SerializeField] private EFaction faction;
        [SerializeField] private string displayName;
        [SerializeField] private string summary;                  // 종족 카드에 보일 한 줄
        [SerializeField, TextArea(2, 5)] private string description;   // 골랐을 때 보일 설명
        [SerializeField] private Sprite emblem;                   // 종족 문장, 비워도 됨

        [SerializeField] private List<Sprite> kingFrames = new List<Sprite>();   // 종족 선택 화면에서 움직일 왕 그림, 순서대로

        [SerializeField] private List<CardAbility> passives = new List<CardAbility>();   // 대결 내내 걸리는 종족 패시브
        [SerializeField] private List<ECardTag> favoredTags = new List<ECardTag>();      // 상점에 자주 나오는 태그

        [SerializeField] private List<WagonPartData> cards = new List<WagonPartData>();   // 이 종족 출신 카드 전부 (성 포함)

        [SerializeField] private FortressData fortress;   // 이 종족이 타는 이동 요새, 비우면 바퀴 마차

        public EFaction Faction => faction;
        public string DisplayName => displayName;
        public string Summary => summary;
        public string Description => description;
        public Sprite Emblem => emblem;
        public IReadOnlyList<Sprite> KingFrames => kingFrames;
        public IReadOnlyList<CardAbility> Passives => passives;
        public IReadOnlyList<ECardTag> FavoredTags => favoredTags;
        public IReadOnlyList<WagonPartData> Cards => cards;
        public WagonPartData Castle => cards.Find(card => card.Kind == EWagonPartKind.Castle);
        public FortressData Fortress => fortress;
    }
}
