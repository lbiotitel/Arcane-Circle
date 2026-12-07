using System.Collections.Generic;
using Stats;
using UnityEngine;

// OnGUI로 받은 스탯 값을 화면에 간단히 표시한다
public class StatGUI : MonoBehaviour
{
    [SerializeField] private Rect area = new Rect(10f, 100f, 220f, 440f);

    private readonly Dictionary<EStatType, float> values = new Dictionary<EStatType, float>();

    /// <summary>표시할 스탯 값을 저장한다.</summary>
    /// <param name="type">스탯 종류</param>
    /// <param name="value">스탯 값</param>
    public void SetStat(EStatType type, float value)
    {
        values[type] = value;
    }

    /// <summary>저장된 스탯 값을 박스 안에 그린다.</summary>
    private void OnGUI()
    {
        GUILayout.BeginArea(area, GUI.skin.box);
        foreach (KeyValuePair<EStatType, float> pair in values)
        {
            GUILayout.Label($"{pair.Key}: {pair.Value:0.##}");
        }
        GUILayout.EndArea();
    }
}
