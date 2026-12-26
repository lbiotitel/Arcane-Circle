using System;
using AudioSystem;
using DG.Tweening;
using GameEvents;
using GameInput;
using ResourceSystem;
using SceneSystem;
using SettingsSystem;
using UISystem;
using UnityEngine;
using UnityEngine.InputSystem;

// 앱 전체 유일 싱글톤, 항상 로드돼 있는 Bootstrap 씬에 두고 하위 시스템은 순수 클래스로 합성한다
[DefaultExecutionOrder(-100)]   // 입력을 다른 스크립트보다 먼저 갱신한다
public class Managers : MonoBehaviour
{
    private const int TWEEN_CAPACITY = 1500;      // 동시에 돌 수 있는 트윈 수 (보상 DOJump가 몰릴 때 500까지 늘어난 적 있음)
    private const int SEQUENCE_CAPACITY = 300;    // 동시에 돌 수 있는 시퀀스 수
    private const string CANCEL_ACTION = "UI/Cancel";   // 프로젝트 입력 액션의 뒤로 (ESC·패드 B)

    private static Managers instance;

    private EventManager events;
    private PlayerProgress player;
    private ResourceTable resource;
    private SceneController scene;
    private UIContainer ui;
    private AudioManager audioManager;
    private GameSettings settings;
    private InputManager inputManager;
    private InputAction cancelAction;

    public static EventManager Event => Instance.events;
    public static PlayerProgress Player => Instance.player;
    public static ResourceTable Resource => Instance.resource;
    public static SceneController Scene => Instance.scene;
    public static UIContainer UI => Instance.ui;
    public static AudioManager Audio => Instance.audioManager;
    public static GameSettings Settings => Instance.settings;
    public static InputManager Input => Instance.inputManager;

    private static Managers Instance
    {
        get
        {
            if (instance == null)
            {
                throw new InvalidOperationException("[Managers] Not initialized. Start play mode from the Bootstrap scene.");
            }
            return instance;
        }
    }

    /// <summary>유일 인스턴스로 등록하고 DOTween 용량을 잡은 뒤 하위 시스템을 만들고 저장된 설정을 적용한 뒤 뒤로 입력을 구독한다. 이미 있으면 자신을 파괴한다.</summary>
    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DOTween.SetTweensCapacity(TWEEN_CAPACITY, SEQUENCE_CAPACITY);

        events = new EventManager();
        player = new PlayerProgress();
        resource = new ResourceTable(new ResourceLoader());
        scene = new SceneController(resource, new SceneLoader());
        ui = new UIContainer();
        ui.Init(events);
        audioManager = new AudioManager(resource);
        audioManager.Init(transform);
        settings = new GameSettings(audioManager);
        settings.Load();
        inputManager = new InputManager(InputSystem.actions);
        cancelAction = InputSystem.actions.FindAction(CANCEL_ACTION);
        cancelAction.performed += HandleCancel;
    }

    /// <summary>쓰는 장치와 패드 입력을 갱신한다.</summary>
    private void Update()
    {
        inputManager.Tick();
    }

    /// <summary>유일 인스턴스면 뒤로 입력 구독과 로드된 리소스를 풀고 등록을 푼다.</summary>
    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }
        cancelAction.performed -= HandleCancel;
        resource.Clear();
        instance = null;
    }

    /// <summary>뒤로를 누르면 화면이 바뀌는 중이 아닐 때 UI에 전한다.</summary>
    /// <param name="context">입력 정보</param>
    private void HandleCancel(InputAction.CallbackContext context)
    {
        if (!scene.IsTransitioning)
        {
            ui.Back();
        }
    }
}
