using System;
using UnityEngine;

// 같은 묶음의 다른 칸 값이 맞을 때만 인스펙터에 보이게 한다 (저장된 값은 그대로 둔다)
[AttributeUsage(AttributeTargets.Field)]
public class ShowIfAttribute : PropertyAttribute
{
    public string Field { get; }      // 값을 볼 옆 칸의 이름
    public object[] Values { get; }   // 이 중 하나와 같으면 보임
    public bool Not { get; set; }     // 반대로 모두 다를 때 보일지

    /// <summary>볼 칸과 값을 정하고, Min·Range보다 먼저 그려지게 한다.</summary>
    /// <param name="field">볼 칸 이름</param>
    /// <param name="values">보일 값들 (enum·숫자·bool)</param>
    public ShowIfAttribute(string field, params object[] values)
    {
        Field = field;
        Values = values;
        order = -1;
    }
}
