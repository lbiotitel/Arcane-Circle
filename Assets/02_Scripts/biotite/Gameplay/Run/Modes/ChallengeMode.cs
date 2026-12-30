using System;
using CastleSystem;
using Pvp;
using RunStates;
using StateMachineSystem;
using UnityEngine;

namespace RunSystem
{
    // 도전 모드: 저장된 남의 배치와 싸워 하트를 다 잃기 전에 트로피를 모은다
    public class ChallengeMode : RunMode
    {
        public override bool IsSaved => true;

        /// <summary>저장된 적 배치로 매칭을 준비하고 도전 모드의 상태를 등록한 상태 머신을 만든다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="quit">정산을 닫으면 부를 콜백</param>
        /// <returns>판 진행 상태 머신</returns>
        public override StateMachine CreateStates(RunContext context, Action quit)
        {
            TextAsset enemyCastles = Managers.Resource.Get<TextAsset>(Defines.Resource.Data.ENEMY_CASTLES);   // Enemy Castle Editor에서 고친다
            EnemyMatcher localMatcher = new EnemyMatcher(JsonUtility.FromJson<CastleSnapshotBook>(enemyCastles.text).Castles);
            context.Matcher = new PvpMatcher(localMatcher, context.Pieces, PvpServer.Upload, PvpServer.FindOpponent);
            StateMachine machine = new StateMachine(new PrepState(context));
            machine.AddState(new DuelState(context));
            machine.AddState(new ResultState(context));
            machine.AddState(new RunEndState(context, quit));
            return machine;
        }
    }
}
