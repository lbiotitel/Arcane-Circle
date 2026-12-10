using System.Collections.Generic;
using Currencies;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace Slots
{
    // 슬롯머신 본체, 티켓 1장을 받아 두고 레버가 당겨지면 한 번 퐁 튕기며 릴을 돌린 뒤 일치한 심볼의 보상을 준다
    public class SlotMachine : MonoBehaviour
    {
        private const double TICKET_COST = 1d;

        [SerializeField] private List<SlotSymbolData> symbols = new List<SlotSymbolData>();
        [SerializeField] private SlotReel[] reels;
        [SerializeField] private SlotLever lever;

        [SerializeField] private Transform body;   // 꿀렁일 본체 모델
        [SerializeField] private float firstStopTime = 1f;    // 첫 릴이 멈추기까지 (초)
        [SerializeField] private float stopInterval = 0.4f;  // 다음 릴이 멈추기까지 더 걸리는 시간 (초)
        [SerializeField] private Vector3 insertPunch = new Vector3(0.04f, -0.06f, 0.04f);   // 티켓이 들어갈 때 움찔하는 크기
        [SerializeField] private Vector3 pullPong = new Vector3(0f, 0.12f, 0f);              // 레버가 당겨질 때 위로 한 번 퐁 늘었다 돌아오는 크기
        private Vector3 bodyScale;   // 본체 원래 크기

        [SerializeField] private SlotJackpotEffect jackpotEffect;   // 리치 연출, 비우면 하지 않는다
        [SerializeField, Min(0f)] private float hypeDuration = 2.5f;   // 리치일 때 마지막 릴을 더 늦추는 시간 (초)

        private bool hasTicket;   // 티켓이 들어 있어 레버를 당길 수 있는지
        private bool spinning;    // 릴이 도는 중인지

        public bool HasTicket => hasTicket;
        public bool CanInsert => !hasTicket && !spinning && Managers.Player.Currency.Get(ECurrencyType.Ticket) >= TICKET_COST;
        public bool CanPull => hasTicket && !spinning;

        /// <summary>본체 원래 크기를 기억하고 레버 당김을 구독한다.</summary>
        private void Awake()
        {
            bodyScale = body.localScale;
            lever.OnPulled += HandlePulled;
        }

        /// <summary>레버 구독을 풀고 남은 연출을 멈춘다.</summary>
        private void OnDestroy()
        {
            lever.OnPulled -= HandlePulled;
            body.DOKill();
        }

        /// <summary>넣을 수 있으면 티켓 1장을 써서 넣어 두고 본체가 움찔한다.</summary>
        /// <returns>넣었는지</returns>
        public bool TryInsertTicket()
        {
            if (!CanInsert || !Managers.Player.Currency.TrySpend(ECurrencyType.Ticket, TICKET_COST)) return false;
            hasTicket = true;
            PunchBody(insertPunch, 0.3f, 6);
            return true;
        }

        /// <summary>넣어 둔 티켓을 쓰고 릴을 돌린다.</summary>
        private void HandlePulled()
        {
            if (!CanPull) return;
            hasTicket = false;
            SpinAsync().Forget();
        }

        /// <summary>결과를 미리 뽑고 본체를 한 번 퐁 튕긴 뒤 릴이 차례로 멈추면 보상을 준다. 리치면 마지막 릴 전에 기대 연출을 한다.</summary>
        /// <returns>보상까지 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SpinAsync()
        {
            spinning = true;
            SlotSymbolData[] result = new SlotSymbolData[reels.Length];
            UniTask[] stops = new UniTask[reels.Length];
            for (int i = 0; i < reels.Length; i++) result[i] = PickSymbol();
            bool hype = IsHype(result);
            int last = reels.Length - 1;
            for (int i = 0; i < reels.Length; i++)
            {
                float duration = firstStopTime + stopInterval * i + (hype && i == last ? hypeDuration : 0f);
                stops[i] = reels[i].Spin(result[i].StripIndex, duration).Preserve();   // 리치 대기와 전체 대기에서 두 번 기다린다
            }
            PunchBody(pullPong, 0.35f, 1);
            if (hype)
            {
                await stops[last - 1];
                if (this == null) return;
                jackpotEffect.PlayBuildUp(stopInterval + hypeDuration);
            }
            await UniTask.WhenAll(stops);
            if (this == null) return;   // 기다리는 사이 사라졌으면 끝낸다
            (SlotSymbolData symbol, int count) match = FindMatch(result);
            if (hype) jackpotEffect.PlayReveal(match.count == reels.Length);
            if (match.symbol != null && match.symbol.RewardType != ECurrencyType.None) Managers.Player.Currency.Add(match.symbol.RewardType, match.count >= 3 ? match.symbol.TripleAmount : match.symbol.PairAmount);
            spinning = false;
        }

        /// <summary>마지막 릴을 뺀 앞 릴들이 모두 같은 희귀 심볼인지 확인한다.</summary>
        /// <param name="result">릴마다 멈출 심볼</param>
        /// <returns>리치 연출을 할지</returns>
        private bool IsHype(SlotSymbolData[] result)
        {
            if (jackpotEffect == null || result.Length < 2 || !result[0].IsRare) return false;
            for (int i = 1; i < result.Length - 1; i++) if (result[i] != result[0]) return false;
            return true;
        }

        /// <summary>가중치에 따라 심볼 하나를 뽑는다.</summary>
        /// <returns>뽑은 심볼</returns>
        private SlotSymbolData PickSymbol()
        {
            float total = 0f;
            foreach (SlotSymbolData symbol in symbols) total += symbol.Weight;
            float roll = Random.value * total;
            foreach (SlotSymbolData symbol in symbols)
            {
                roll -= symbol.Weight;
                if (roll < 0f) return symbol;
            }
            return symbols[symbols.Count - 1];
        }

        /// <summary>2개 이상 같은 심볼 중 가장 많이 나온 것을 찾는다.</summary>
        /// <param name="result">릴마다 멈춘 심볼</param>
        /// <returns>일치한 심볼과 개수, 없으면 (null, 0)</returns>
        private static (SlotSymbolData symbol, int count) FindMatch(SlotSymbolData[] result)
        {
            (SlotSymbolData symbol, int count) best = (null, 0);
            foreach (SlotSymbolData symbol in result)
            {
                int count = 0;
                foreach (SlotSymbolData other in result) if (other == symbol) count++;
                if (count >= 2 && count > best.count) best = (symbol, count);
            }
            return best;
        }

        /// <summary>본체 크기를 원래대로 돌리고 말랑하게 튕긴다.</summary>
        /// <param name="punch">원래 크기 대비 늘었다 줄어드는 양</param>
        /// <param name="duration">튕기는 시간 (초)</param>
        /// <param name="vibrato">떨리는 횟수, 1이면 한 번만 퐁</param>
        private void PunchBody(Vector3 punch, float duration, int vibrato)
        {
            body.DOComplete();
            body.localScale = bodyScale;
            body.DOPunchScale(Vector3.Scale(punch, bodyScale), duration, vibrato, vibrato > 1 ? 0.6f : 0f);
        }
    }
}
