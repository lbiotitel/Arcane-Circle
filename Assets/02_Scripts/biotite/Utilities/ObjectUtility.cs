using UnityEngine;

// 플레이 중과 편집 모드 양쪽에서 쓰는 오브젝트 도우미
public static class ObjectUtility
{
    /// <summary>플레이 중이면 Destroy, 편집 모드면 DestroyImmediate로 지운다.</summary>
    /// <param name="target">지울 오브젝트, null이면 아무것도 하지 않는다</param>
    public static void DestroySafe(Object target)
    {
        if (target == null) return;
        if (Application.isPlaying) Object.Destroy(target);
        else Object.DestroyImmediate(target);
    }
}
