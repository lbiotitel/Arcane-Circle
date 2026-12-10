using Currencies;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shop
{
    // 오두막 상점 테스트 씬 진입점, Bootstrap을 Title 없이 불러와 리소스를 로드한 뒤 InGameController를 켠다
    public class CottageShopTestBoot : MonoBehaviour
    {
        private const string BOOTSTRAP_SCENE = "Bootstrap";

        [SerializeField] private GameObject inGameController;       // 씬에서 꺼 두고 준비가 끝나면 켠다
        [SerializeField] private Behaviour[] enableWhenReady;       // OnEnable에서 Managers를 쓰는 컴포넌트, 씬에서 꺼 두고 준비가 끝나면 켠다
        [SerializeField, Min(0)] private double startGold = 200d;  // 시작할 때 주는 골드

        /// <summary>비동기 준비를 시작한다.</summary>
        private void Awake()
        {
            SetupAsync().Forget();
        }

        /// <summary>씬 로드 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        /// <summary>Managers가 없으면 Bootstrap을 불러오고, 리소스를 로드한 뒤 대기 컴포넌트와 InGameController를 켜고 골드를 준다.</summary>
        /// <returns>준비가 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SetupAsync()
        {
            if (FindAnyObjectByType<Managers>() == null)
            {
                SceneManager.sceneLoaded += HandleSceneLoaded;
                await SceneManager.LoadSceneAsync(BOOTSTRAP_SCENE, LoadSceneMode.Additive);
            }
            await Managers.Resource.LoadAsync(Defines.Resource.Label.DATA);
            await Managers.Resource.LoadAsync(Defines.Resource.Label.UI);
            await Managers.Resource.LoadAsync(Defines.Resource.Label.AUDIO);
            await Managers.Resource.LoadAsync(Defines.Resource.Label.PREFAB);
            foreach (Behaviour behaviour in enableWhenReady)
            {
                behaviour.enabled = true;
            }
            inGameController.SetActive(true);
            Managers.Player.Currency.Add(ECurrencyType.Gold, startGold);
        }

        /// <summary>Bootstrap이 로드되면 Start 전에 Bootstrapper를 꺼서 Title로 넘어가지 않게 한다.</summary>
        /// <param name="scene">로드된 씬</param>
        /// <param name="mode">로드 방식</param>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != BOOTSTRAP_SCENE)
            {
                return;
            }
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Bootstrapper bootstrapper = FindAnyObjectByType<Bootstrapper>();
            if (bootstrapper != null)
            {
                bootstrapper.enabled = false;
            }
        }
    }
}
