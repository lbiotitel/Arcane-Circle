using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Items;
using UnityEngine;

namespace Customer
{
    // 오두막 손님 창구: 낮에만 열고, 벨로 손님을 불러 요청을 보여 주며, 수락·거절에 따라 거래하고 손님을 보낸다
    public class CustomerWindow : MonoBehaviour
    {
        [SerializeReference] private List<CustomerRequestSource> sources = new List<CustomerRequestSource> { new LootRequestSource(5f, 5, 1.15f), new SpellBookOfferSource(5f, 0.8d), new BulkLootRequestSource(1f, 30, 0.2f, 0.5f, 0.8d) };   // 요청 종류별 등장 규칙
        [SerializeField] private DayNightCycle dayNight;           // 씬의 밤낮 주기
        [SerializeField] private float openHour = 6f;              // 영업 시작 시각
        [SerializeField] private float closeHour = 18f;            // 영업 종료 시각
        [SerializeField, Min(1)] private int customersPerDay = 5;
        [SerializeField] private RuntimeAnimatorController[] looks;   // 손님 외형, 올 때마다 무작위
        [SerializeField] private LootData[] loots;                  // 임시: 손님이 요구할 전리품, Loot가 DATA 라벨에 들어가면 GetAll로 교체

        [SerializeField] private CustomerActor actor;
        [SerializeField] private CustomerBell bell;
        [SerializeField] private CustomerWindowView view;
        [SerializeField] private LootThrowEffect throwEffect;
        [SerializeField] private Transform counterPoint;           // 산 물건을 놓을 카운터 위치
        [SerializeField] private Transform shutter;                // 셔터, 프리팹 위치가 닫힌 자리
        [SerializeField] private float shutterOpenHeight = 2.1f;   // 열 때 위로 올라가는 높이
        [SerializeField] private float shutterDuration = 0.8f;

        private readonly System.Random random = new System.Random();
        private CustomerQueue queue;
        private CustomerRequestGenerator generator;
        private CustomerWindowPresenter presenter;
        private CustomerRequest current;
        private float shutterClosedY;
        private bool lastCanAccept;

        public ECustomerWindowState State { get; private set; } = ECustomerWindowState.Closed;

        public event Action<CustomerRequest, bool> OnRequestShown;   // 요청, 수락할 수 있는지
        public event Action<bool> OnAcceptableChanged;               // 대화 중 수락 가능 여부가 바뀜
        public event Action OnRequestClosed;
        public event Action<int, int, bool> OnQueueChanged;           // 남은 손님 수, 하루 손님 수, 영업 중인지

        /// <summary>손님을 숨기고 셔터 닫힌 높이를 기억한 채 비동기 준비를 시작한다.</summary>
        private void Start()
        {
            actor.gameObject.SetActive(false);
            shutterClosedY = shutter.localPosition.y;
            SetupAsync().Forget();
        }

        /// <summary>구독을 해제한다.</summary>
        private void OnDestroy()
        {
            presenter?.Dispose();
            if (bell != null)
            {
                bell.OnInteracted -= HandleBellInteracted;
            }
        }

        /// <summary>데이터 로드를 기다려 마법서·전리품 목록으로 요청 생성기를 만들고, 표시·벨을 연결한다.</summary>
        /// <returns>준비가 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SetupAsync()
        {
            await Managers.Resource.LoadAsync(Defines.Resource.Label.DATA);
            if (this == null)
            {
                return;
            }
            List<SpellBookData> books = Managers.Resource.GetAll<SpellBookData>().FindAll(book => book.Skill != null);
            generator = new CustomerRequestGenerator(sources, new CustomerCatalog(books, loots));
            queue = new CustomerQueue(customersPerDay);
            presenter = new CustomerWindowPresenter(this, view);
            bell.OnInteracted += HandleBellInteracted;
            NotifyQueue();
        }

        /// <summary>대화 중이면 수락 가능 여부를 다시 보고, 영업 시간이 바뀌면 열고 닫는다. 손님을 응대하는 중이면 떠난 뒤에 닫는다.</summary>
        private void Update()
        {
            if (queue == null)
            {
                return;
            }
            if (State == ECustomerWindowState.Talking)
            {
                RefreshAcceptable();
            }
            bool open = IsOpenHour();
            if (open != queue.IsOpen && (open || State == ECustomerWindowState.Empty))
            {
                SetOpen(open);
            }
        }

        /// <summary>응대 중이고 수락할 수 있으면 거래하고 손님을 보낸다.</summary>
        public void Accept()
        {
            if (State != ECustomerWindowState.Talking || !current.CanAccept(Managers.Player))
            {
                return;
            }
            AcceptAsync().Forget();
        }

        /// <summary>응대 중이면 거절하고 손님을 보낸다.</summary>
        public void Decline()
        {
            if (State != ECustomerWindowState.Talking)
            {
                return;
            }
            OnRequestClosed?.Invoke();
            LeaveAsync().Forget();
        }

        /// <summary>지금 시각이 영업 시간인지 반환한다.</summary>
        /// <returns>영업 시간이면 true</returns>
        private bool IsOpenHour()
        {
            float hour = dayNight.TimeOfDay * 24f;
            return hour >= openHour && hour < closeHour;
        }

        /// <summary>영업을 열거나 닫고 셔터를 올리거나 내린 뒤 손님 수를 알린다.</summary>
        /// <param name="open">열지</param>
        private void SetOpen(bool open)
        {
            queue.SetOpen(open);
            State = open ? ECustomerWindowState.Empty : ECustomerWindowState.Closed;
            shutter.DOKill();
            float y = open ? shutterClosedY + shutterOpenHeight : shutterClosedY;
            shutter.DOLocalMoveY(y, shutterDuration).SetEase(open ? Ease.OutQuad : Ease.OutBounce);
            NotifyQueue();
        }

        /// <summary>빈 창구일 때 벨이 울리면 다음 손님을 부른다.</summary>
        private void HandleBellInteracted()
        {
            if (State == ECustomerWindowState.Empty)
            {
                CallNextAsync().Forget();
            }
        }

        /// <summary>요청을 만들 수 있고 남은 손님이 있으면 손님을 걸어오게 해 요청을 보여 준다.</summary>
        /// <returns>요청을 보여 주면 완료되는 작업</returns>
        private async UniTaskVoid CallNextAsync()
        {
            CustomerRequest request = generator.Create(Managers.Player, dayNight.DaysPassed, random);
            if (request == null || !queue.TryTakeNext())
            {
                return;
            }
            current = request;
            State = ECustomerWindowState.Arriving;
            NotifyQueue();
            if (looks.Length > 0)
            {
                actor.SetLook(looks[random.Next(looks.Length)]);
            }
            await actor.WalkInAsync();
            State = ECustomerWindowState.Talking;
            lastCanAccept = current.CanAccept(Managers.Player);
            OnRequestShown?.Invoke(current, lastCanAccept);
        }

        /// <summary>대화창을 닫고 요청을 처리한 뒤 손님을 보낸다.</summary>
        /// <returns>손님이 떠나면 완료되는 작업</returns>
        private async UniTaskVoid AcceptAsync()
        {
            State = ECustomerWindowState.Trading;
            OnRequestClosed?.Invoke();
            await current.Accept(new CustomerContext(Managers.Player, actor.transform, counterPoint, throwEffect));
            await LeaveAsync();
        }

        /// <summary>손님을 걸어 나가게 하고 빈 창구로 돌아간다.</summary>
        /// <returns>손님이 떠나면 완료되는 작업</returns>
        private async UniTask LeaveAsync()
        {
            State = ECustomerWindowState.Leaving;
            await actor.WalkOutAsync();
            current = null;
            State = ECustomerWindowState.Empty;
        }

        /// <summary>수락 가능 여부가 바뀌었으면 알린다 (대화 중에 골드·전리품이 바뀐 경우).</summary>
        private void RefreshAcceptable()
        {
            bool canAccept = current.CanAccept(Managers.Player);
            if (canAccept != lastCanAccept)
            {
                lastCanAccept = canAccept;
                OnAcceptableChanged?.Invoke(canAccept);
            }
        }

        /// <summary>남은 손님 수와 영업 여부를 알린다.</summary>
        private void NotifyQueue()
        {
            OnQueueChanged?.Invoke(queue.Remaining, queue.Total, queue.IsOpen);
        }
    }
}
