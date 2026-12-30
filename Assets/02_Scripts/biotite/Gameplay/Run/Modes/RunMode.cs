using System;
using StateMachineSystem;
using UnityEngine;

namespace RunSystem
{
    // 게임 모드: 판 진행 상태 한 벌을 만들어 규칙을 정한다, 씬에 붙인 모드를 RunnerController가 쓴다
    public abstract class RunMode : MonoBehaviour
    {
        public virtual bool IsSaved => false;   // 저장·이어하기와 RP가 있는 모드인지

        /// <summary>이 모드의 상태를 모두 등록하고 준비 상태로 들어간 상태 머신을 만든다.</summary>
        /// <param name="context">판 묶음</param>
        /// <param name="quit">정산을 닫으면 부를 콜백 (타이틀로 돌아감)</param>
        /// <returns>판 진행 상태 머신</returns>
        public abstract StateMachine CreateStates(RunContext context, Action quit);
    }
}
