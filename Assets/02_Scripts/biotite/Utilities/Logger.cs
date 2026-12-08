using System.Diagnostics;
using Debug = UnityEngine.Debug;

// 모든 로그를 감싼다, 에디터·개발 빌드에서만 호출이 남고 릴리스 빌드에서는 호출 자체가 지워진다
public static class Logger
{
    /// <summary>일반 로그를 남긴다.</summary>
    /// <param name="message">로그 내용</param>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Log(object message)
    {
        Debug.Log(message);
    }

    /// <summary>경고 로그를 남긴다.</summary>
    /// <param name="message">로그 내용</param>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void LogWarning(object message)
    {
        Debug.LogWarning(message);
    }

    /// <summary>에러 로그를 남긴다.</summary>
    /// <param name="message">로그 내용</param>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void LogError(object message)
    {
        Debug.LogError(message);
    }
}
