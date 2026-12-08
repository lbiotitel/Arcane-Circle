using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

// 들면 물리를 끄고 들기 위치로 부드럽게 이동하고, 내려놓으면 그 자리에서 물리로 떨어지는 물건
[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class PickableItem : MonoBehaviour, IPickable
{
    [SerializeField] private float moveDuration = 0.3f;   // 들기 위치까지 가는 시간(초)

    private Rigidbody body;
    private Collider itemCollider;
    private Scene originScene;   // 내려놓을 때 돌아갈 씬

    /// <summary>물리 컴포넌트와 원래 씬을 기억한다.</summary>
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        itemCollider = GetComponent<Collider>();
        originScene = gameObject.scene;
    }

    /// <summary>파괴될 때 남은 트윈을 멈춘다.</summary>
    private void OnDestroy()
    {
        transform.DOKill();
    }

    /// <summary>물리와 충돌을 끄고 들기 위치의 자식으로 붙여 부드럽게 옮긴다.</summary>
    /// <param name="holdPoint">들고 있을 위치</param>
    public void PickUp(Transform holdPoint)
    {
        transform.DOKill();
        body.isKinematic = true;
        itemCollider.enabled = false;   // 들고 있는 동안 레이캐스트를 가리거나 플레이어를 밀지 않게
        transform.SetParent(holdPoint, true);
        transform.DOLocalMove(Vector3.zero, moveDuration).SetEase(Ease.OutQuad);
        transform.DOLocalRotateQuaternion(Quaternion.identity, moveDuration).SetEase(Ease.OutQuad);
    }

    /// <summary>지금 자리에서 부모를 떼고 물리와 충돌을 다시 켠다.</summary>
    public void Drop()
    {
        transform.DOKill();
        transform.SetParent(null, true);
        SceneManager.MoveGameObjectToScene(gameObject, originScene);
        itemCollider.enabled = true;
        body.isKinematic = false;
    }
}
