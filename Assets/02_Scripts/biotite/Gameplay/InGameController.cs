using Currencies;
using SkillTree;
using SkillTree.UI;
using UnityEngine;

// 인게임 씬 진입점, 씬 오브젝트에 런타임 의존성을 주입하고 스킬 포인트와 정수를 맞춘다
public class InGameController : MonoBehaviour
{
    [SerializeField] private SkillTreeView skillTreeView;
    [SerializeField] private InputController inputController;

    private CurrencyContainer currency;   // 종료 시 Managers가 먼저 사라져도 구독 해제할 수 있게 캐시
    private SkillTreeRuntime skillTree;

    /// <summary>트랜지션에서 미리 로드된 트리 에셋과 보유 정수로 런타임을 만들어 뷰에 주입한다.</summary>
    private void Start()
    {
        currency = Managers.Currency;
        SkillTreeAsset asset = Managers.Resource.Get<SkillTreeAsset>(Defines.Resource.Data.SKILL_TREE_ASSET);
        skillTree = new SkillTreeRuntime(asset) { AvailablePoints = (int)currency.Get(ECurrencyType.Essence) };
        skillTree.OnNodeChanged += OnSkillNodeChanged;
        currency.OnCurrencyChanged += OnCurrencyChanged;
        skillTreeView.Init(skillTree);
        inputController.OnZoom += skillTreeView.Zoom;
        inputController.OnPan += skillTreeView.Pan;
    }

    /// <summary>스킬 트리, 재화, 입력 이벤트 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        if (inputController != null)
        {
            inputController.OnZoom -= skillTreeView.Zoom;
            inputController.OnPan -= skillTreeView.Pan;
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

    /// <summary>정수가 바뀌면 스킬 포인트를 맞추고 트리 화면을 갱신한다.</summary>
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
        skillTreeView.Refresh();
    }
}
