using Currencies;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Shop
{
    // 상점 테스트 씬 진입점, 데이터를 로드해 플레이어를 만들고 시험용 골드를 주며 보유 골드를 표시한다
    public class ShopTestController : MonoBehaviour
    {
        [SerializeField] private Transform playerSpawnPoint;
        [SerializeField, Min(0)] private double startGold = 200d;   // 시작할 때 주는 골드
        [SerializeField] private Text goldLabel;                     // 화면 좌상단 보유 골드

        private CurrencyContainer currency;   // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시

        /// <summary>비동기 준비를 시작한다.</summary>
        private void Start()
        {
            SetupAsync().Forget();
        }

        /// <summary>골드 변경 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            if (currency != null)
            {
                currency.OnCurrencyChanged -= HandleCurrencyChanged;
            }
        }

        /// <summary>데이터 라벨을 로드하고 플레이어를 만든 뒤 시험용 골드를 준다.</summary>
        /// <returns>준비가 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SetupAsync()
        {
            await Managers.Resource.LoadAsync(Defines.Resource.Label.DATA);
            PlayerFactory.Create(playerSpawnPoint.position, playerSpawnPoint.rotation, gameObject.scene);
            currency = Managers.Player.Currency;
            currency.OnCurrencyChanged += HandleCurrencyChanged;
            currency.Add(ECurrencyType.Gold, startGold);
            ShowGold();
        }

        /// <summary>골드가 바뀌면 표시를 갱신한다.</summary>
        /// <param name="type">바뀐 재화</param>
        /// <param name="oldValue">이전 보유량</param>
        /// <param name="newValue">새 보유량</param>
        private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
        {
            if (type == ECurrencyType.Gold)
            {
                ShowGold();
            }
        }

        /// <summary>보유 골드를 표시한다.</summary>
        private void ShowGold()
        {
            goldLabel.text = $"보유 골드: {ShopFormat.Price(currency.Get(ECurrencyType.Gold))}";
        }
    }
}
