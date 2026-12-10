using Cysharp.Threading.Tasks;
using Relics.UI;
using UnityEngine;

namespace Relics
{
    // 게임 씬의 유물 진입점, 효과 적용기와 획득 팝업 Presenter를 만들고 콘솔 명령을 등록한다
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
            applier = new RelicEffectApplier(HoonManagers.Relics);
            acquirePresenter = new RelicAcquirePresenter(HoonManagers.Relics, Managers.UI.Popup);
            ConsoleSystem console = FindAnyObjectByType<ConsoleSystem>();
            if (console != null)
            {
                RelicConsoleCommands.Register(console, HoonManagers.Relics);
            }
        }

        /// <summary>플레이어가 새로 생겼으면 유물 효과를 다시 건다.</summary>
        private void Update()
        {
            applier?.Tick();
        }

        /// <summary>적용기와 Presenter 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            applier?.Dispose();
            acquirePresenter?.Dispose();
        }
    }
}
