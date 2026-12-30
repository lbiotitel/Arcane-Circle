using System.Collections.Generic;
using UnityEngine;
using CastleSystem;

namespace RunSystem
{
    // 종족 선택 화면에 보일 종족 하나: 이름·설명·문장·왕 그림·패시브·종족 기물·땅 (색은 FactionStyle)
    [CreateAssetMenu(fileName = "NewFaction", menuName = "Run/Faction Data")]
    public class FactionData : ScriptableObject
    {
        [SerializeField] private EFaction faction;
        [SerializeField] private string displayName;
        [SerializeField] private string summary;                  // 종족 기물에 보일 한 줄
        [SerializeField, TextArea(2, 5)] private string description;   // 골랐을 때 보일 설명
        [SerializeField] private Sprite emblem;                   // 종족 얼굴 그림

        [SerializeField] private List<Sprite> kingFrames = new List<Sprite>();   // 종족 선택 화면에서 움직일 왕 그림, 순서대로

        [SerializeField] private List<TriggerAbility> traits = new List<TriggerAbility>();   // 기물 없이도 쓰는 종족 특성

        [SerializeField] private List<PieceData> starters = new List<PieceData>();   // 시작할 때 주는 기물, 첫째가 타워

        [SerializeField] private GroundModels ground = new GroundModels();   // 이 종족의 성을 지을 땅
        [SerializeField] private GameObject royalCastle;   // 성벽 뒤에 세울 왕성 모형, 없으면 null
        [SerializeField] private GameObject royalWall;     // 땅을 두를 성벽 모형
        [SerializeField] private List<GameObject> royalWallDamages = new List<GameObject>();   // 체력이 줄 때 바꿔 보일 무너진 성벽, 덜 무너진 순서
        [SerializeField] private MapThemeData theme;       // 이 종족의 배경 (바닥·전장·안개)

        public EFaction Faction => faction;
        public string DisplayName => displayName;
        public string Summary => summary;
        public string Description => description;
        public Sprite Emblem => emblem;
        public IReadOnlyList<Sprite> KingFrames => kingFrames;
        public IReadOnlyList<TriggerAbility> Traits => traits;
        public IReadOnlyList<PieceData> Starters => starters;
        public GroundModels Ground => ground;
        public GameObject RoyalCastle => royalCastle;
        public GameObject RoyalWall => royalWall;
        public IReadOnlyList<GameObject> RoyalWallDamages => royalWallDamages;
        public MapThemeData Theme => theme;
    }
}
