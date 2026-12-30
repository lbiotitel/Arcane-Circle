using System;
using System.Collections.Generic;
using System.Threading;
using CastleSystem;
using Combat;
using Currencies;
using Cysharp.Threading.Tasks;
using RunSystem;
using UISystem;
using UnityEngine;

namespace OnlineSystem
{
    // 구경 무대: 관전용 성 두 채로 남의 성을 맞은편에 세우거나, 사람의 대결은 받은 대로 그리고 봇끼리의 대결은 여기서 재생한다 (내 성의 데이터는 건드리지 않는다)
    public class SpectateStage : MonoBehaviour
    {
        private const float CATCH_UP_SPEED = 4f;   // 실제 대결 시각을 따라잡는 배속

        [SerializeField] private DuelController duel;             // 관전용 대결, 오른쪽 성을 갖고 있다
        [SerializeField] private CastleController homeController; // 관전용 왼쪽 성
        private RunContext context;

        [SerializeField] private CastleBoardView board;               // 구경하는 성에서 마우스 아래 기물을 찾는다
        [SerializeField, Min(0f)] private float hoverDelay = 0.1f;    // 툴팁이 뜰 때까지 커서가 머무는 시간 (초)
        private PartHoverTooltip hoverTooltip;
        private CastleLayout shown;                                   // 짓는 모습을 구경하는 성, 없으면 null

        [SerializeField] private DuelReplica replica;   // 사람이 계산하는 대결을 받아 그린다
        private CancellationTokenSource fight;   // 재생 중인 대결, 없으면 null
        private float played;                    // 재생한 시간 (게임 초)
        private float realStart;                 // 실제 대결이 시작한 때 (실제 초)

        public bool IsPlaying => fight != null;
        public float Speed => IsPlaying && played < Time.unscaledTime - realStart ? CATCH_UP_SPEED : 1f;   // 지금 흘러야 할 배속

        public event Action<EDuelOutcome> OnFinished;   // 재생한 대결이 끝남 (왼쪽 성의 결과)

        /// <summary>관전용 성과 대결을 준비하고 숨겨 둔다.</summary>
        /// <param name="context">내 판 묶음</param>
        public void Init(RunContext context)
        {
            this.context = context;
            hoverTooltip = new PartHoverTooltip(board, hoverDelay);
            DuelEventQueue queue = new DuelEventQueue();
            homeController.Castle.Init(context.CastleData);
            homeController.Init(queue, EDuelSide.Player);
            duel.Init(homeController, homeController.Castle, context.FactionOf(context.Faction), context.CastleData, context.Map, new CurrencyContainer(), queue);
            duel.OnDecided += Finish;
            homeController.gameObject.SetActive(false);
        }

        /// <summary>재생을 멈추고 구독을 푼다.</summary>
        private void OnDestroy()
        {
            duel.OnDecided -= Finish;
            fight?.Cancel();
            fight?.Dispose();
        }

        /// <summary>재생한 시간을 재고, 구경하는 성의 기물에 마우스를 올리면 툴팁을 띄운다.</summary>
        private void Update()
        {
            if (shown != null) hoverTooltip.Tick(shown, duel.EnemyCastleController, board.FindHovered());
            if (IsPlaying) played += Time.deltaTime;
        }

        /// <summary>성 하나를 맞은편 빈자리에 세운다.</summary>
        /// <param name="castle">세울 배치</param>
        /// <param name="isNew">처음 보는 사람이라 솟아오르며 카메라도 옮길지, 아니면 바뀐 모습으로 다시 세우기만 한다</param>
        public void ShowCastle(CastleSnapshot castle, bool isNew)
        {
            shown = CreateLayout(castle, new EffectBank());
            duel.Raise(shown, context.FactionOf(castle.Faction));
            board.Watch(shown);
            if (!isNew) return;
            duel.PlayEnemyRise();
            context.Camera.SetPrepView(duel.EnemyCastleController.transform.position - context.CastleController.transform.position);
        }

        /// <summary>내 성을 숨기고 두 성을 세운 뒤, 계산하는 사람이 보내는 장면을 기다린다.</summary>
        /// <param name="runner">왼쪽 배치 (계산하는 사람)</param>
        /// <param name="rival">오른쪽 배치</param>
        public void MirrorDuel(CastleSnapshot runner, CastleSnapshot rival)
        {
            SetUpDuel(runner, rival);
            replica.Begin(false);
        }

        /// <summary>받은 장면을 그린다.</summary>
        /// <param name="frame">장면</param>
        public void Receive(DuelFrame frame)
        {
            replica.Receive(frame);
        }

        /// <summary>내 성을 숨기고 봇끼리의 대결을 처음부터 재생한다, 실제 시각까지는 빠르게 돌린다.</summary>
        /// <param name="home">왼쪽 배치</param>
        /// <param name="homeTraits">왼쪽에 걸리는 능력</param>
        /// <param name="away">오른쪽 배치</param>
        /// <param name="awayTraits">오른쪽에 걸리는 능력</param>
        /// <param name="realStart">실제 대결이 시작한 때 (실제 초)</param>
        public void PlayDuel(CastleSnapshot home, IReadOnlyList<TriggerAbility> homeTraits, CastleSnapshot away, IReadOnlyList<TriggerAbility> awayTraits, float realStart)
        {
            SetUpDuel(home, away);
            duel.PlayerTraits = homeTraits;
            duel.EnemyTraits = awayTraits;
            this.realStart = realStart;
            played = 0f;
            fight = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            duel.MusterAsync(fight.Token).Forget();
        }

        /// <summary>보던 대결을 멈추고 두 성을 새로 세운다.</summary>
        /// <param name="left">왼쪽 배치</param>
        /// <param name="right">오른쪽 배치</param>
        private void SetUpDuel(CastleSnapshot left, CastleSnapshot right)
        {
            StopDuel();
            SetMineVisible(false);
            EffectBank bank = new EffectBank();
            RaiseHome(CreateLayout(left, bank), context.FactionOf(left.Faction));
            duel.Raise(CreateLayout(right, bank), context.FactionOf(right.Faction));
            context.ClockUI.Show(duel);
            context.Camera.SetDuelView(duel.Center, duel.Width);
            homeController.PlayRise();
            duel.PlayEnemyRise();
        }

        /// <summary>보던 대결을 멈춘다, 성은 그대로 둔다.</summary>
        public void StopDuel()
        {
            replica.End();
            if (!IsPlaying) return;
            fight.Cancel();
            fight.Dispose();
            fight = null;
            duel.StopFighting();
            Time.timeScale = 1f;
        }

        /// <summary>구경하던 성을 모두 치우고 내 성을 다시 보인다.</summary>
        public void Hide()
        {
            StopDuel();
            shown = null;
            hoverTooltip.Hide();
            duel.Clear();
            homeController.gameObject.SetActive(false);
            context.ClockUI.Hide();
            SetMineVisible(true);
        }

        /// <summary>왼쪽 성을 배치대로 세우고 스탯을 처음부터 다시 건다.</summary>
        /// <param name="layout">조립 모델</param>
        /// <param name="faction">종족</param>
        private void RaiseHome(CastleLayout layout, FactionData faction)
        {
            Castle castle = homeController.Castle;
            homeController.gameObject.SetActive(true);
            castle.Init(context.CastleData);
            homeController.SetFaction(faction);
            homeController.Rebuild(layout, duel.EnemySide, duel.PlayerSide, false);
            CastleStatApplier applier = new CastleStatApplier(castle.Stats);
            applier.Apply(layout);
            homeController.CombatStats.RefreshActions();
            homeController.Refill();
        }

        /// <summary>배치를 조립 모델로 되살린다.</summary>
        /// <param name="castle">배치</param>
        /// <param name="bank">효과를 보관할 은행</param>
        /// <returns>조립 모델</returns>
        private CastleLayout CreateLayout(CastleSnapshot castle, EffectBank bank)
        {
            CastleLayout layout = context.CastleData.CreateLayout(bank);
            castle.Restore(layout, context.Pieces);
            return layout;
        }

        /// <summary>내 성을 보이거나 숨긴다, 숨길 때는 싸우고 남은 상대 성도 치운다.</summary>
        /// <param name="isVisible">보일지</param>
        private void SetMineVisible(bool isVisible)
        {
            context.CastleController.gameObject.SetActive(isVisible);
            if (!isVisible) context.Duel.Clear();
        }

        /// <summary>재생한 대결이 끝나면 멈추고 알린다.</summary>
        /// <param name="outcome">왼쪽 성의 결과</param>
        private void Finish(EDuelOutcome outcome)
        {
            StopDuel();
            OnFinished?.Invoke(outcome);
        }
    }
}
