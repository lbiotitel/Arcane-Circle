using System;
using System.Collections.Generic;
using GameEvents;
using UnityEngine;
using UnityEngine.InputSystem;

// F1로 여닫는 OnGUI 디버그 콘솔, 등록된 명령어를 실행한다
public class ConsoleSystem : MonoBehaviour
{
    private const int MAX_LOGS = 100;
    private const string INPUT_CONTROL = "ConsoleInput";
    private const int MAX_SHOWN_SUGGESTIONS = 8;   // 입력칸 아래에 보여 줄 후보 수

    [SerializeField] private float height = 320f;   // 화면 위에 가로로 꽉 차게 붙는 콘솔 높이

    private readonly Dictionary<string, (string usage, Func<string[], string> execute, Func<IEnumerable<string>> argCandidates)> commands =
        new Dictionary<string, (string usage, Func<string[], string> execute, Func<IEnumerable<string>> argCandidates)>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> logs = new List<string>();
    private bool isOpen;
    private bool focusRequested;
    private string input = "";
    private Vector2 scroll;

    private readonly List<string> suggestions = new List<string>();   // 자동완성 후보 (완성될 전체 줄)
    private int suggestionIndex;    // ↑/↓로 고른 후보
    private bool moveCursorToEnd;   // Tab으로 채운 뒤 커서를 끝으로 옮길지

    #region 준비와 그리기

    /// <summary>모든 콘솔 명령어를 등록한다.</summary>
    private void Awake()
    {
        ConsoleCommands.Register(this);
    }

    /// <summary>F1을 누르면 콘솔을 여닫고 열림 상태를 이벤트로 알린다.</summary>
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
        {
            isOpen = !isOpen;
            focusRequested = isOpen;
            Managers.Event.Publish(new ConsoleToggledEvent { IsOpen = isOpen });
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
        bool focused = GUI.GetNameOfFocusedControl() == INPUT_CONTROL;
        if (isEnter && focused)
        {
            Submit();
            current.Use();
        }
        if (focused && current.type == EventType.KeyDown) HandleSuggestionKey(current);

        GUILayout.BeginArea(new Rect(0f, 0f, Screen.width, height), GUI.skin.box);
        scroll = GUILayout.BeginScrollView(scroll);
        foreach (string log in logs)
        {
            GUILayout.Label(log);
        }
        GUILayout.EndScrollView();
        GUI.SetNextControlName(INPUT_CONTROL);
        string typed = GUILayout.TextField(input);
        if (typed != input)
        {
            input = typed;
            RefreshSuggestions();
        }
        DrawSuggestions();
        GUILayout.EndArea();

        if (focusRequested)
        {
            GUI.FocusControl(INPUT_CONTROL);
            focusRequested = false;
        }
        if (moveCursorToEnd && GUI.GetNameOfFocusedControl() == INPUT_CONTROL)
        {
            TextEditor editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
            editor.text = input;
            editor.MoveTextEnd();
            moveCursorToEnd = false;
        }
    }

    #endregion

    #region 추천 명령

    /// <summary>Tab이면 고른 후보로 채우고, ↑/↓면 후보를 고른다.</summary>
    /// <param name="current">처리할 키 이벤트</param>
    private void HandleSuggestionKey(Event current)
    {
        if (current.keyCode != KeyCode.Tab && current.character == '\t')
        {
            current.Use();   // Tab의 문자 이벤트는 입력칸에 들어가지 않게 버린다
            return;
        }
        if (current.keyCode == KeyCode.Tab)
        {
            current.Use();   // 후보가 없어도 포커스가 넘어가지 않게 막는다
            if (suggestions.Count == 0) return;
            input = suggestions[suggestionIndex] + " ";
            moveCursorToEnd = true;
            RefreshSuggestions();
            return;
        }
        if (suggestions.Count == 0) return;
        if (current.keyCode == KeyCode.DownArrow)
        {
            suggestionIndex = (suggestionIndex + 1) % suggestions.Count;
            current.Use();
        }
        else if (current.keyCode == KeyCode.UpArrow)
        {
            suggestionIndex = (suggestionIndex + suggestions.Count - 1) % suggestions.Count;
            current.Use();
        }
    }

    /// <summary>입력에 맞는 후보를 다시 모은다. 명령어 뒤 첫 인자를 치는 중이면 인자 후보를, 아니면 명령어 이름을 모은다.</summary>
    private void RefreshSuggestions()
    {
        suggestions.Clear();
        suggestionIndex = 0;
        string typed = input.TrimStart();
        if (typed.Length == 0) return;
        string name = FindCommand(typed);
        if (name != null)
        {
            string arg = typed.Substring(name.Length).TrimStart();
            Func<IEnumerable<string>> argCandidates = commands[name].argCandidates;
            if (argCandidates == null || arg.Contains(" ")) return;
            foreach (string candidate in argCandidates())
            {
                if (candidate.StartsWith(arg, StringComparison.OrdinalIgnoreCase) && !candidate.Equals(arg, StringComparison.OrdinalIgnoreCase))
                {
                    suggestions.Add($"{name} {candidate}");
                }
            }
        }
        foreach (string command in commands.Keys)
        {
            if (command.StartsWith(typed, StringComparison.OrdinalIgnoreCase) && !command.Equals(typed.TrimEnd(), StringComparison.OrdinalIgnoreCase))
            {
                suggestions.Add(command);
            }
        }
        suggestions.Sort(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>입력칸 아래에 후보 목록과 일치하는 명령어의 사용법을 그린다.</summary>
    private void DrawSuggestions()
    {
        int start = Mathf.Clamp(suggestionIndex - MAX_SHOWN_SUGGESTIONS + 1, 0, Mathf.Max(0, suggestions.Count - MAX_SHOWN_SUGGESTIONS));
        int end = Mathf.Min(suggestions.Count, start + MAX_SHOWN_SUGGESTIONS);
        for (int i = start; i < end; i++)
        {
            GUILayout.Label((i == suggestionIndex ? "▶ " : "   ") + suggestions[i]);
        }
        if (suggestions.Count > MAX_SHOWN_SUGGESTIONS) GUILayout.Label($"   ({suggestionIndex + 1}/{suggestions.Count}, ↑/↓로 이동, Tab으로 완성)");
        string name = FindCommand(input.Trim());
        if (name != null) GUILayout.Label("사용법: " + commands[name].usage);
    }

    #endregion

    #region 명령 실행

    /// <summary>명령어를 등록한다. 같은 이름이면 덮어쓴다.</summary>
    /// <param name="name">명령어 이름 (여러 단어 가능, 대소문자 무시)</param>
    /// <param name="usage">사용법 표시 문자열</param>
    /// <param name="execute">인자를 받아 결과 메시지를 반환하는 실행 함수</param>
    /// <param name="argCandidates">첫 인자 자동완성 후보를 돌려주는 함수, 없으면 null</param>
    public void Register(string name, string usage, Func<string[], string> execute, Func<IEnumerable<string>> argCandidates = null)
    {
        commands[name] = (usage, execute, argCandidates);
    }

    /// <summary>입력 줄과 가장 길게 일치하는 명령어를 찾아 나머지 단어를 인자로 실행한다.</summary>
    /// <param name="line">입력한 명령 줄</param>
    /// <returns>실행 결과 메시지</returns>
    public string Execute(string line)
    {
        string bestName = FindCommand(line);
        if (bestName == null)
        {
            List<string> usages = new List<string>();
            foreach ((string usage, Func<string[], string> _, Func<IEnumerable<string>> _) in commands.Values)
            {
                usages.Add(usage);
            }
            return "알 수 없는 명령어. 사용 가능: " + string.Join(", ", usages);
        }
        string[] args = line.Substring(bestName.Length).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return commands[bestName].execute(args);
    }

    /// <summary>입력 줄과 가장 길게 일치하는 명령어 이름을 찾는다.</summary>
    /// <param name="line">입력한 명령 줄</param>
    /// <returns>명령어 이름, 없으면 null</returns>
    private string FindCommand(string line)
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
        return bestName;
    }

    /// <summary>입력칸의 명령을 실행하고 입력과 결과를 로그에 남긴다.</summary>
    private void Submit()
    {
        string line = input.Trim();
        input = "";
        RefreshSuggestions();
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

    #endregion
}
