using System;
using System.Collections.Generic;
using RunSystem;
using UnityEngine;

namespace Sim
{
    // 시뮬레이션 한 번의 설정: 봇 성향, 돌릴 종족과 종족마다 런 수, 한 프레임에 흐를 게임 시간
    [Serializable]
    public class SimSettings
    {
        [SerializeField] private EBotStyle style = EBotStyle.Grade;
        [SerializeField] private List<EFaction> factions = new List<EFaction>();
        [SerializeField] private int runsPerFaction = 10;
        [SerializeField] private float stepSeconds = 1f / 30f;   // 한 프레임에 흐를 게임 시간 (초), 화면과 상관없이 이만큼씩 진행한다
        [SerializeField] private int seed = 1;
        [SerializeField] private string outputPath = "";   // 기록 파일 경로, 비면 성향마다의 에디터 시뮬 파일

        public EBotStyle Style { get => style; set => style = value; }
        public List<EFaction> Factions => factions;
        public int RunsPerFaction { get => runsPerFaction; set => runsPerFaction = value; }
        public float StepSeconds { get => stepSeconds; set => stepSeconds = value; }
        public int Seed { get => seed; set => seed = value; }
        public string OutputPath { get => outputPath; set => outputPath = value; }
        public int TotalRuns => factions.Count * runsPerFaction;
    }
}
