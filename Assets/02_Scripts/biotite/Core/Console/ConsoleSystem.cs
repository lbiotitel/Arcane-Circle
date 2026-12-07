using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// F1로 여닫는 OnGUI 디버그 콘솔, 등록된 명령어를 실행한다
public class ConsoleSystem : MonoBehaviour
{
    private const int MAX_LOGS = 100;
    private const string INPUT_CONTROL = "ConsoleInput";

    [SerializeField] private Rect area = new Rect(10f, 100f, 600f, 300f);

    private readonly Dictionary<string, (string usage, Func<string[], string> execute)> commands =
        new Dictionary<string, (string usage, Func<string[], string> execute)>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> logs = new List<string>();
    private bool isOpen;
    private bool focusRequested;
    private string input = "";
    private Vector2 scroll;

    /// <summary>모든 콘솔 명령어를 등록한다.</summary>
    private void Awake()
    {
        ConsoleCommands.Register(this);
    }

    /// <summary>F1을 누르면 콘솔을 여닫는다.</summary>
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
        {
            isOpen = !isOpen;
            focusRequested = isOpen;
        }
    }

    /// <summary>열려 있으면 로그와 입력칸을 그리고 Enter로 실행한다.</summary>
    private void OnGUI()
    {
        if (!isOpen)
        {
            return;
        }
        Event current = Event.current;
        bool isEnter = current.type == EventType.KeyDown && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter);
        if (isEnter && GUI.GetNameOfFocusedControl() == INPUT_CONTROL)
        {
            Submit();
            current.Use();
        }

        GUILayout.BeginArea(area, GUI.skin.box);
        scroll = GUILayout.BeginScrollView(scroll);
        foreach (string log in logs)
        {
            GUILayout.Label(log);
        }
        GUILayout.EndScrollView();
        GUI.SetNextControlName(INPUT_CONTROL);
        input = GUILayout.TextField(input);
        GUILayout.EndArea();

        if (focusRequested)
        {
            GUI.FocusControl(INPUT_CONTROL);
            focusRequested = false;
        }
    }

    /// <summary>명령어를 등록한다. 같은 이름이면 덮어쓴다.</summary>
    /// <param name="name">명령어 이름 (여러 단어 가능, 대소문자 무시)</param>
    /// <param name="usage">사용법 표시 문자열</param>
    /// <param name="execute">인자를 받아 결과 메시지를 반환하는 실행 함수</param>
    public void Register(string name, string usage, Func<string[], string> execute)
    {
        commands[name] = (usage, execute);
    }

    /// <summary>입력 줄과 가장 길게 일치하는 명령어를 찾아 나머지 단어를 인자로 실행한다.</summary>
    /// <param name="line">입력한 명령 줄</param>
    /// <returns>실행 결과 메시지</returns>
    public string Execute(string line)
    {
        string bestName = null;
        foreach (string name in commands.Keys)
        {
            bool matches = line.Equals(name, StringComparison.OrdinalIgnoreCase)
                || line.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase);
            if (matches && (bestName == null || name.Length > bestName.Length))
            {
                bestName = name;
            }
        }
        if (bestName == null)
        {
            List<string> usages = new List<string>();
            foreach ((string usage, Func<string[], string> _) in commands.Values)
            {
                usages.Add(usage);
            }
            return "알 수 없는 명령어. 사용 가능: " + string.Join(", ", usages);
        }
        string[] args = line.Substring(bestName.Length).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return commands[bestName].execute(args);
    }

    /// <summary>입력칸의 명령을 실행하고 입력과 결과를 로그에 남긴다.</summary>
    private void Submit()
    {
        string line = input.Trim();
        input = "";
        if (line.Length == 0)
        {
            return;
        }
        AddLog("> " + line);
        AddLog(Execute(line));
        scroll.y = float.MaxValue;
    }

    /// <summary>로그를 추가하고 최대 개수를 넘으면 오래된 것부터 지운다.</summary>
    /// <param name="message">남길 메시지</param>
    private void AddLog(string message)
    {
        logs.Add(message);
        if (logs.Count > MAX_LOGS)
        {
            logs.RemoveAt(0);
        }
    }
}
