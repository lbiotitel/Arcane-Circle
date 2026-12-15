using System.Collections.Generic;
using UnityEngine;

namespace RunSystem
{
    // 판마다 계약한 종족을 뺀 종족 중 몇을 골라 섞은 지역 순서와 이번에 싸울 종족, 싸워 이긴 만큼 나아가 상단을 다 꺾으면 영주 도시에 닿는다
    public class RegionRoute
    {
        private readonly IReadOnlyList<RunnerRegion> regions;
        private readonly float encounterGap;       // 상단 하나를 꺾으면 나아가는 거리 (m)
        private readonly int encountersPerRegion;  // 지역 하나에서 만나는 상단 수
        private readonly int rivalCount;           // 한 판에 나오는 적 종족 수
        private readonly List<RunnerRegion> order = new List<RunnerRegion>();
        private readonly System.Random random = new System.Random();
        private int index;
        private int cleared;      // 이 지역에서 꺾은 상단 수
        private float progress;   // 지금 싸우는 상단을 꺾은 정도 (0~1)

        public RunnerRegion Current => order[index % order.Count];
        public RunnerRegion Enemy { get; private set; }   // 이번에 싸울 종족, 상단은 이번 판 종족 중 무작위이고 영주는 이 땅 종족
        public float Length => encounterGap * encountersPerRegion;
        public float StartDistance => Length * index;   // 지금 지역이 시작된 거리 (m)
        public float Distance => StartDistance + encounterGap * (cleared + progress);   // 지금까지 나아간 거리 (m)
        public bool AtCity => cleared >= encountersPerRegion;   // 상단을 다 꺾어 영주 도시에 닿았는지

        /// <summary>지역 후보와 만남 규칙을 받는다.</summary>
        /// <param name="map">맵 규칙</param>
        public RegionRoute(RunMapData map)
        {
            regions = map.Regions;
            encounterGap = map.EncounterGap;
            encountersPerRegion = map.EncountersPerRegion;
            rivalCount = map.RivalCount;
        }

        /// <summary>계약한 종족을 뺀 지역을 섞어 이번 판에 나올 종족만 남기고 첫 지역을 시작한다.</summary>
        /// <param name="own">계약한 종족, 이 종족의 마차와는 싸우지 않는다</param>
        public void Begin(EFaction own)
        {
            order.Clear();
            foreach (RunnerRegion region in regions) if (region.Faction != own) order.Add(region);
            if (order.Count == 0) order.AddRange(regions);   // 자기 종족 땅만 있는 맵이면 그대로 쓴다
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            if (order.Count > rivalCount) order.RemoveRange(rivalCount, order.Count - rivalCount);
            index = 0;
            cleared = 0;
            progress = 0f;
        }

        /// <summary>이번에 싸울 종족을 고른다. 상단은 이번 판 종족 중 무작위, 영주는 이 땅 종족이다.</summary>
        public void PickEnemy()
        {
            Enemy = AtCity ? Current : order[random.Next(order.Count)];
        }

        /// <summary>지금 상단을 꺾은 정도만큼 나아간다 (적이 체력을 회복해도 뒤로 가지 않는다).</summary>
        /// <param name="value">꺾은 정도 (0~1)</param>
        public void Progress(float value)
        {
            progress = Mathf.Clamp01(Mathf.Max(progress, value));
        }

        /// <summary>상단 하나를 꺾은 것으로 센다.</summary>
        public void ClearEncounter()
        {
            cleared++;
            progress = 0f;
        }

        /// <summary>다음 지역을 시작한다.</summary>
        public void Advance()
        {
            index++;
            cleared = 0;
        }
    }
}
