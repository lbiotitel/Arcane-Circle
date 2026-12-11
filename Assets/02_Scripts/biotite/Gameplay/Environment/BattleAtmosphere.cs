using GameEvents;
using UnityEngine;

// 전투 중에는 짙은 안개와 어두운 주변광·해로 숲 속처럼 어둡게 하고, 전투가 끝나면 안개를 되돌린다 (주변광·해는 낮밤 순환이 다시 맞춘다)
public class BattleAtmosphere : MonoBehaviour
{
    [SerializeField] private Color fogColor = new Color(0.05f, 0.12f, 0.07f);
    [SerializeField, Min(0f)] private float fogDensity = 0.08f;

    [SerializeField] private Color ambientColor = new Color(0.12f, 0.2f, 0.14f);
    [SerializeField] private Light sun;                        // 낮밤 순환이 매 프레임 바꾸는 해
    [SerializeField, Min(0f)] private float sunIntensity = 0.1f;

    private bool battle;
    private bool savedFog;
    private FogMode savedFogMode;
    private Color savedFogColor;
    private float savedFogDensity;
    private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)

    /// <summary>전투 모드 변경 이벤트를 구독한다.</summary>
    private void OnEnable()
    {
        events = Managers.Event;
        events.Subscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
    }

    /// <summary>구독을 해제하고 전투 중이었으면 안개를 되돌린다.</summary>
    private void OnDisable()
    {
        events?.Unsubscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
        events = null;
        SetBattle(false);
    }

    /// <summary>전투 중이면 낮밤 순환이 Update에서 바꾼 주변광·해를 덮어쓴다.</summary>
    private void LateUpdate()
    {
        if (!battle) return;
        RenderSettings.ambientSkyColor = ambientColor;
        RenderSettings.ambientEquatorColor = ambientColor;
        RenderSettings.ambientGroundColor = ambientColor;
        if (sun != null) sun.intensity = sunIntensity;
    }

    /// <summary>전투 모드를 따라간다.</summary>
    /// <param name="evt">전투 모드 변경 이벤트</param>
    private void HandleBattleModeChanged(BattleModeChangedEvent evt)
    {
        SetBattle(evt.IsBattle);
    }

    /// <summary>전투에 들어가면 지금 안개 설정을 기억하고 짙은 안개를 켜고, 나가면 기억한 설정으로 되돌린다.</summary>
    /// <param name="value">전투 중인지</param>
    private void SetBattle(bool value)
    {
        if (battle == value) return;
        battle = value;
        if (battle)
        {
            savedFog = RenderSettings.fog;
            savedFogMode = RenderSettings.fogMode;
            savedFogColor = RenderSettings.fogColor;
            savedFogDensity = RenderSettings.fogDensity;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            return;
        }
        RenderSettings.fog = savedFog;
        RenderSettings.fogMode = savedFogMode;
        RenderSettings.fogColor = savedFogColor;
        RenderSettings.fogDensity = savedFogDensity;
    }
}
