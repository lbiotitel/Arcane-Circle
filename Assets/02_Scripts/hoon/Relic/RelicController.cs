using Cysharp.Threading.Tasks;
using Relics.UI;
using UnityEngine;

namespace Relics
{
    // 게임 씬의 유물 진입점, 효과 적용기와 획득 팝업 Presenter를 만든다
    public class RelicController : MonoBehaviour
    {
        private RelicEffectApplier applier;
        private RelicAcquirePresenter acquirePresenter;

        /// <summary>데이터 라벨 로드를 기다려 적용기와 Presenter를 만든다.</summary>
        private void Start()
        {
            SetupAsync().Forget();
        }

        /// <summary>데이터 라벨을 기다린 뒤 유물 컬렉션에 연결한다.</summary>
        /// <returns>준비가 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SetupAsync()
        {
            await Managers.Resource.LoadAsync(Defines.Resource.Label.DATA);
            if (this == null)
            {
                return;
            }
            applier = new RelicEffectApplier(HoonManagers.Relics, Managers.Event, FindFirstObjectByType<Player>());   // 데이터를 기다리는 동안 이미 생성된 플레이어 포함
            acquirePresenter = new RelicAcquirePresenter(HoonManagers.Relics, Managers.UI.Popup);
        }

        /// <summary>적용기와 Presenter 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            applier?.Dispose();
            acquirePresenter?.Dispose();
        }
    }
}
