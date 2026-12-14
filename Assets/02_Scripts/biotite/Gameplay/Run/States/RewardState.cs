using System.Collections.Generic;
using RunSystem;
using StateMachineSystem;
using UnityEngine;
using WagonSystem;

namespace RunStates
{
    // 영주 보상: 시간을 멈추고 그 땅 종족 카드 중 1장을 고르게 한 뒤 다음 지역으로 넘기고 밤이 된다
    public class RewardState : State
    {
        private const int OPTION_COUNT = 3;   // 보여 줄 종족 카드 수

        private readonly RunContext context;
        private readonly List<WagonPartData> options = new List<WagonPartData>();

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public RewardState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>포탑을 멈추고 그 땅 종족 카드를 뽑아 고르게 한다 (없으면 바로 넘긴다).</summary>
        public override void Enter()
        {
            context.Wagon.SetFiring(false);
            RunnerRegion region = context.Route.Current;
            if (region != null) context.Deck.Roll(region.Faction, OPTION_COUNT, options);
            else options.Clear();
            if (options.Count == 0)
            {
                Finish(null);
                return;
            }
            Time.timeScale = 0f;
            context.CardUI.Show(options, Finish);
        }

        /// <summary>시간 배율을 되돌린다.</summary>
        public override void Exit()
        {
            Time.timeScale = 1f;
        }

        /// <summary>고른 카드를 덱에 넣고 다음 지역 적으로 바꾼 뒤 밤으로 넘긴다.</summary>
        /// <param name="card">고른 카드, 없으면 null</param>
        private void Finish(WagonPartData card)
        {
            if (card != null) context.Deck.Add(card);
            context.Route.Advance(context.Spawner.Distance);
            if (context.Route.Current != null) context.Spawner.SetRoster(context.Route.Current.Enemies);
            context.Machine.ChangeState<NightState>();
        }
    }
}
