using System;
using Currencies;
using UnityEngine;

// OnGUI로 보유 재화를 화면에 간단히 표시한다
public class CurrencyGUI : MonoBehaviour
{
    [SerializeField] private Rect area = new Rect(10f, 10f, 200f, 80f);

    /// <summary>None을 뺀 모든 재화 보유량을 박스 안에 그린다.</summary>
    private void OnGUI()
    {
        GUILayout.BeginArea(area, GUI.skin.box);
        foreach (ECurrencyType type in Enum.GetValues(typeof(ECurrencyType)))
        {
            if (type == ECurrencyType.None)
            {
                continue;
            }
            GUILayout.Label($"{type}: {Managers.Currency.Get(type):0}");
        }
        GUILayout.EndArea();
    }
}
