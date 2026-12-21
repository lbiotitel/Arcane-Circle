using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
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
        [SerializeField] private Sprite emblem;                   // 종족 얼굴 그림

        [SerializeField] private List<Sprite> kingFrames = new List<Sprite>();   // 종족 선택 화면에서 움직일 왕 그림, 순서대로

        [FormerlySerializedAs("passives")]
        [SerializeField] private List<TriggerAbility> traits = new List<TriggerAbility>();   // 기물 없이도 쓰는 종족 특성

        [SerializeField] private List<WagonPartData> starters = new List<WagonPartData>();   // 시작할 때 주는 기물, 첫째가 타워

        [SerializeField] private FortressData fortress;   // 이 종족이 타는 이동 요새, 비우면 바퀴 마차

        public EFaction Faction => faction;
        public string DisplayName => displayName;
        public string Summary => summary;
        public string Description => description;
        public Sprite Emblem => emblem;
        public IReadOnlyList<Sprite> KingFrames => kingFrames;
        public IReadOnlyList<TriggerAbility> Traits => traits;
        public IReadOnlyList<WagonPartData> Starters => starters;
        public FortressData Fortress => fortress;
    }
}
