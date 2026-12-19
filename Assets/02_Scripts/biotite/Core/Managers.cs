using System;
using AudioSystem;
using DG.Tweening;
using GameEvents;
using ResourceSystem;
using SceneSystem;
using SettingsSystem;
using UISystem;
using UnityEngine;

// 앱 전체 유일 싱글톤, 항상 로드돼 있는 Bootstrap 씬에 두고 하위 시스템은 순수 클래스로 합성한다
public class Managers : MonoBehaviour
{
    private const int TWEEN_CAPACITY = 1500;      // 동시에 돌 수 있는 트윈 수 (보상 DOJump가 몰릴 때 500까지 늘어난 적 있음)
    private const int SEQUENCE_CAPACITY = 300;    // 동시에 돌 수 있는 시퀀스 수

    private static Managers instance;

    private EventManager events;
    private PlayerProgress player;
    private ResourceTable resource;
    private SceneController scene;
    private UIContainer ui;
    private AudioManager audioManager;
    private GameSettings settings;

    public static EventManager Event => Instance.events;
    public static PlayerProgress Player => Instance.player;
    public static ResourceTable Resource => Instance.resource;
    public static SceneController Scene => Instance.scene;
    public static UIContainer UI => Instance.ui;
    public static AudioManager Audio => Instance.audioManager;
    public static GameSettings Settings => Instance.settings;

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

    /// <summary>유일 인스턴스로 등록하고 DOTween 용량을 잡은 뒤 하위 시스템을 만들고 저장된 설정을 적용한다. 이미 있으면 자신을 파괴한다.</summary>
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
    }

    /// <summary>유일 인스턴스면 로드된 리소스를 모두 해제하고 등록을 푼다.</summary>
    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }
        resource.Clear();
        instance = null;
    }
}
