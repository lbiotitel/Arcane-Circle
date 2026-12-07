using Currencies;
using SkillTree;
using SkillTree.UI;
using UISystem;
using UnityEngine;

// 인게임 씬 진입점, 모델과 Presenter를 만들어 연결하고 스킬 포인트와 정수를 맞춘다
public class InGameController : MonoBehaviour
{
    [SerializeField] private InputController inputController;
    [SerializeField] private Player player;
    [SerializeField] private StatGUI statGUI;
    [SerializeField] private CurrencyGUI currencyGUI;

    private CurrencyContainer currency;   // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시
    private UIContainer ui;               // 종료 시 Managers가 먼저 사라져도 UI를 정리할 수 있게 캐시
    private SkillTreeRuntime skillTree;
    private SkillTreeStatApplier skillTreeStatApplier;
    private StatPresenter statPresenter;
    private CurrencyPresenter currencyPresenter;
    private SkillTreeUI skillTreeUI;                 // 처음 열 때 생성된다
    private SkillTreePresenter skillTreePresenter;   // 처음 열 때 생성된다

    /// <summary>트리 런타임과 스탯 반영기, 스탯·재화 Presenter를 만들고 이벤트를 구독한다.</summary>
    private void Start()
    {
        currency = Managers.Currency;
        ui = Managers.UI;
        SkillTreeAsset asset = Managers.Resource.Get<SkillTreeAsset>(Defines.Resource.Data.SKILL_TREE_ASSET);
        skillTree = new SkillTreeRuntime(asset) { AvailablePoints = (int)currency.Get(ECurrencyType.Essence) };
        skillTreeStatApplier = new SkillTreeStatApplier(skillTree, player.Stats);
        statPresenter = new StatPresenter(player.Stats, statGUI);
        currencyPresenter = new CurrencyPresenter(currency, currencyGUI);
        skillTree.OnNodeChanged += OnSkillNodeChanged;
        currency.OnCurrencyChanged += OnCurrencyChanged;
        inputController.OnSkillTreeToggle += OnSkillTreeToggle;
    }

    /// <summary>Presenter·반영기를 정리하고 이벤트 구독을 해제한 뒤 이 씬에서 연 UI를 정리한다.</summary>
    private void OnDestroy()
    {
        skillTreePresenter?.Dispose();
        currencyPresenter?.Dispose();
        statPresenter?.Dispose();
        skillTreeStatApplier?.Dispose();
        ui?.Clear();
        if (inputController != null)
        {
            inputController.OnSkillTreeToggle -= OnSkillTreeToggle;
        }
        if (skillTree != null)
        {
            skillTree.OnNodeChanged -= OnSkillNodeChanged;
        }
        if (currency != null)
        {
            currency.OnCurrencyChanged -= OnCurrencyChanged;
        }
    }

    /// <summary>스킬 트리 시트가 열려 있으면 닫고, 아니면 연다. 처음 열 때 뷰와 Presenter를 만든다.</summary>
    private void OnSkillTreeToggle()
    {
        if (skillTreeUI != null && skillTreeUI.IsOpen)
        {
            ui.Sheet.Close(skillTreeUI);
            return;
        }
        skillTreeUI = ui.Sheet.Open<SkillTreeUI>(created =>
        {
            created.Init(skillTree.Asset, inputController);
            skillTreePresenter = new SkillTreePresenter(skillTree, created.View);
        });
    }

    /// <summary>런타임이 쓰거나 돌려받은 포인트만큼 정수를 차감하거나 더한다.</summary>
    /// <param name="nodeId">바뀐 노드 id</param>
    private void OnSkillNodeChanged(int nodeId)
    {
        int delta = (int)currency.Get(ECurrencyType.Essence) - skillTree.AvailablePoints;
        if (delta > 0)
        {
            currency.TrySpend(ECurrencyType.Essence, delta);
        }
        else if (delta < 0)
        {
            currency.Add(ECurrencyType.Essence, -delta);
        }
    }

    /// <summary>정수가 바뀌면 스킬 포인트를 맞추고, 트리 Presenter가 있으면 화면을 갱신한다.</summary>
    /// <param name="type">바뀐 재화 종류</param>
    /// <param name="oldValue">이전 보유량</param>
    /// <param name="newValue">새 보유량</param>
    private void OnCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
    {
        if (type != ECurrencyType.Essence)
        {
            return;
        }
        skillTree.AvailablePoints = (int)newValue;
        skillTreePresenter?.Refresh();
    }
}
