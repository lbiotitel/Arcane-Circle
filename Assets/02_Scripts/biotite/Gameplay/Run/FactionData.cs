using System.Collections.Generic;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 종족 선택 화면에 보일 종족 하나: 이름·설명·문장·왕 그림·패시브·종족 기물·이동 요새 (색은 FactionStyle)
    [CreateAssetMenu(fileName = "NewFaction", menuName = "Run/Faction Data")]
    public class FactionData : ScriptableObject
    {
        [SerializeField] private EFaction faction;
        [SerializeField] private string displayName;
        [SerializeField] private string summary;                  // 종족 기물에 보일 한 줄
        [SerializeField, TextArea(2, 5)] private string description;   // 골랐을 때 보일 설명
        [SerializeField] private Sprite emblem;                   // 종족 문장, 비워도 됨

        [SerializeField] private List<Sprite> kingFrames = new List<Sprite>();   // 종족 선택 화면에서 움직일 왕 그림, 순서대로

        [SerializeField] private List<PieceAbility> passives = new List<PieceAbility>();   // 대결 내내 걸리는 종족 패시브

        [SerializeField] private List<WagonPartData> pieces = new List<WagonPartData>();   // 이 종족 출신 기물 전부 (성 포함)

        [SerializeField] private FortressData fortress;   // 이 종족이 타는 이동 요새, 비우면 바퀴 마차

        public EFaction Faction => faction;
        public string DisplayName => displayName;
        public string Summary => summary;
        public string Description => description;
        public Sprite Emblem => emblem;
        public IReadOnlyList<Sprite> KingFrames => kingFrames;
        public IReadOnlyList<PieceAbility> Passives => passives;
        public IReadOnlyList<WagonPartData> Pieces => pieces;
        public WagonPartData Castle => pieces.Find(piece => piece.Kind == EWagonPartKind.Castle);
        public FortressData Fortress => fortress;
    }
}
