using System;
using AudioSystem;
using Currencies;
using GameEvents;
using ResourceSystem;
using SceneSystem;
using UISystem;
using UnityEngine;

// 앱 전체 유일 싱글톤, 항상 로드돼 있는 Bootstrap 씬에 두고 하위 시스템은 순수 클래스로 합성한다
public class Managers : MonoBehaviour
{
    private static Managers instance;

    private EventManager events;
    private CurrencyContainer currency;
    private ResourceTable resource;
    private SceneController scene;
    private UIContainer ui;
    private AudioManager audio;

    public static EventManager Event => Instance.events;
    public static CurrencyContainer Currency => Instance.currency;
    public static ResourceTable Resource => Instance.resource;
    public static SceneController Scene => Instance.scene;
    public static UIContainer UI => Instance.ui;
    public static AudioManager Audio => Instance.audio;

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

    /// <summary>유일 인스턴스로 등록하고 하위 시스템을 만든다. 이미 있으면 자신을 파괴한다.</summary>
    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        events = new EventManager();
        currency = new CurrencyContainer();
        resource = new ResourceTable(new ResourceLoader());
        scene = new SceneController(resource, new SceneLoader());
        ui = new UIContainer();
        ui.Init(events);
        audio = new AudioManager(resource);
        audio.Init(transform);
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
