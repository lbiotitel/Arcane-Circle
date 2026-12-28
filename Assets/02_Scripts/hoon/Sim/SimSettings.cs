using System;
using System.Collections.Generic;
using RunSystem;
using UnityEngine;

namespace Sim
{
    // 시뮬레이션 한 번의 설정: 봇 성향(여럿이면 섞어 서로 붙는다), 돌릴 종족과 종족·성향마다 런 수, 한 프레임에 흐를 게임 시간
    [Serializable]
    public class SimSettings
    {
        [SerializeField] private List<EBotStyle> styles = new List<EBotStyle> { EBotStyle.Grade };
        [SerializeField] private List<EFaction> factions = new List<EFaction>();
        [SerializeField] private int runsPerFaction = 10;
        [SerializeField] private float stepSeconds = 1f / 30f;   // 한 프레임에 흐를 게임 시간 (초), 화면과 상관없이 이만큼씩 진행한다
        [SerializeField] private int seed = 1;
        [SerializeField] private string outputPath = "";   // 기록 파일 경로, 비면 성향마다의 에디터 시뮬 파일
        [SerializeField] private string valuesPath = "";   // 배운 가치 봇이 읽을 가치표 파일, 배운 가치 성향이 없으면 비어도 된다

        public List<EBotStyle> Styles => styles;
        public List<EFaction> Factions => factions;
        public int RunsPerFaction { get => runsPerFaction; set => runsPerFaction = value; }
        public float StepSeconds { get => stepSeconds; set => stepSeconds = value; }
        public int Seed { get => seed; set => seed = value; }
        public string OutputPath { get => outputPath; set => outputPath = value; }
        public string ValuesPath { get => valuesPath; set => valuesPath = value ?? ""; }
        public int TotalRuns => factions.Count * runsPerFaction * Mathf.Max(1, styles.Count);

        /// <summary>몇 번째 런의 봇 성향을 정한다 (런마다 번갈아 바꿔 성향끼리 같은 봇 풀에서 만나게 한다).</summary>
        /// <param name="runIndex">0부터 센 런 번호</param>
        /// <returns>봇 성향, 성향이 비었으면 등급 우선</returns>
        public EBotStyle StyleOf(int runIndex)
        {
            return styles.Count == 0 ? EBotStyle.Grade : styles[runIndex % styles.Count];
        }

        /// <summary>몇 번째 런의 종족을 정한다 (성향을 한 바퀴 돈 뒤 다음 종족이라 성향마다 종족이 고르다).</summary>
        /// <param name="runIndex">0부터 센 런 번호</param>
        /// <returns>종족</returns>
        public EFaction FactionOf(int runIndex)
        {
            return factions[runIndex / Mathf.Max(1, styles.Count) % factions.Count];
        }
    }
}
