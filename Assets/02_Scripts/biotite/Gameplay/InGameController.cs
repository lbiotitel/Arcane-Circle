using Currencies;
using SkillTree;
using SkillTree.UI;
using UISystem;
using UnityEngine;

// 인게임 씬 진입점, 런타임 의존성을 만들어 UI에 주입하고 스킬 포인트와 정수를 맞춘다
public class InGameController : MonoBehaviour
{
    [SerializeField] private InputController inputController;

    private CurrencyContainer currency;   // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시
    private UIContainer ui;               // 종료 시 Managers가 먼저 사라져도 UI를 정리할 수 있게 캐시
    private SkillTreeRuntime skillTree;
    private SkillTreeUI skillTreeUI;      // 처음 열 때 생성된다

    /// <summary>트랜지션에서 미리 로드된 트리 에셋과 보유 정수로 런타임을 만들고 이벤트를 구독한다.</summary>
    private void Start()
    {
        currency = Managers.Currency;
        ui = Managers.UI;
        SkillTreeAsset asset = Managers.Resource.Get<SkillTreeAsset>(Defines.Resource.Data.SKILL_TREE_ASSET);
        skillTree = new SkillTreeRuntime(asset) { AvailablePoints = (int)currency.Get(ECurrencyType.Essence) };
        skillTree.OnNodeChanged += OnSkillNodeChanged;
        currency.OnCurrencyChanged += OnCurrencyChanged;
        inputController.OnSkillTreeToggle += OnSkillTreeToggle;
    }

    /// <summary>스킬 트리, 재화, 입력 이벤트 구독을 해제하고 이 씬에서 연 UI를 정리한다.</summary>
    private void OnDestroy()
    {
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

    /// <summary>스킬 트리 시트가 열려 있으면 닫고, 아니면 연다.</summary>
    private void OnSkillTreeToggle()
    {
        if (skillTreeUI != null && skillTreeUI.IsOpen)
        {
            ui.Sheet.Close(skillTreeUI);
            return;
        }
        skillTreeUI = ui.Sheet.Open<SkillTreeUI>(created => created.Init(skillTree, inputController));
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

    /// <summary>정수가 바뀌면 스킬 포인트를 맞추고, 트리 UI가 생성돼 있으면 갱신한다.</summary>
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
        if (skillTreeUI != null)
        {
            skillTreeUI.Refresh();
        }
    }
}
