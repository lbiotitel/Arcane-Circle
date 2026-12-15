using System.Collections.Generic;
using RunSystem;
using StateMachineSystem;
using UnityEngine;
using WagonSystem;

namespace RunStates
{
    // 대결 보상: 시간을 멈추고 이긴 적이 달고 있던 부품 카드 중 1장을 가져오게 한 뒤 길을 나아가고 화물 정리로 넘긴다
    public class RewardState : State
    {
        private const int OPTION_COUNT = 3;   // 보여 줄 카드 수

        private readonly RunContext context;
        private readonly List<WagonPartData> options = new List<WagonPartData>();

        /// <summary>판 묶음을 받는다.</summary>
        /// <param name="context">판 묶음</param>
        public RewardState(RunContext context)
        {
            this.context = context;
        }

        /// <summary>이긴 적이 달고 있던 부품 카드를 뽑아 고르게 한다 (없으면 바로 넘긴다).</summary>
        public override void Enter()
        {
            context.Deck.RollSpoils(context.Duel.EnemyLayout, context.Route.Current.Faction, OPTION_COUNT, options);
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

        /// <summary>고른 카드를 창고와 덱에 넣고, 영주였으면 다음 지역으로, 상단이었으면 길을 나아간 뒤 화물 정리로 넘긴다.</summary>
        /// <param name="card">고른 카드, 없으면 null</param>
        private void Finish(WagonPartData card)
        {
            if (card != null)
            {
                context.Layout.AddToStorage(card);
                context.Deck.Add(card);
            }
            if (context.Route.AtCity)
            {
                context.Route.Advance();
                context.EnterRegion(false);
            }
            else context.Route.ClearEncounter();
            context.Machine.ChangeState<LootState>();
        }
    }
}
