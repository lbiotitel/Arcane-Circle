using System;
using System.Collections.Generic;
using Pvp;
using RunStates;
using StateMachineSystem;
using UISystem;
using UnityEngine;

namespace RunSystem
{
    // 실시간 모드(시제품): 한 방의 봇들과 준비 시간 안에 성을 짓고 겨뤄 마지막까지 살아남는다
    public class RealtimeMode : RunMode
    {
        [SerializeField, Min(2)] private int memberCount = 6;      // 방 인원 (나 포함), 2면 1:1
        [SerializeField, Min(5f)] private float prepSeconds = 45f;   // 준비 시간 (초)

        [SerializeField] private int[] marketRounds = { 3, 7, 11 };   // 준비 전에 공동 시장이 열리는 판

        [SerializeField] private int[] edictRounds = { 1, 5, 9 };   // 준비 전에 칙령을 고르는 판

        [SerializeField] private LobbyUI lobbyUI;
        [SerializeField] private EdictUI edictUI;
        [SerializeField] private MarketUI marketUI;
        [SerializeField] private TimelineUI timelineUI;

        /// <summary>방을 만들고 실시간 모드의 상태를 등록한 상태 머신을 만든다 (실험 기록은 서버에 올리지 않는다).</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="quit">정산을 닫으면 부를 콜백</param>
        /// <returns>판 진행 상태 머신</returns>
        public override StateMachine CreateStates(RunContext context, Action quit)
        {
            PvpServer.Offline = true;
            List<EdictData> edicts = Managers.Resource.GetAll<EdictData>();   // 대전쟁 라벨로만 올라온다
            Lobby lobby = new Lobby(context, memberCount, marketRounds, edictRounds, edicts, Environment.TickCount);
            lobbyUI.Show(lobby);
            StateMachine machine = new StateMachine(new EdictState(context, lobby, edictUI));   // 첫 판은 칙령부터 고른다
            machine.AddState(new RealtimePrepState(context, lobby, lobbyUI, prepSeconds));
            machine.AddState(new RealtimeDuelState(context, lobby));
            machine.AddState(new RealtimeResultState(context, lobby));
            machine.AddState(new RealtimeRunEndState(context, lobby, quit));
            machine.AddState(new MarketState(context, lobby, marketUI));
            timelineUI.Show(machine, context.Record, lobby);
            return machine;
        }

        /// <summary>서버 연결을 되돌린다.</summary>
        private void OnDestroy()
        {
            PvpServer.Offline = false;
        }
    }
}
