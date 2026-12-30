using GameEvents;
using RunSystem;
using UnityEngine;

namespace PauseSystem
{
    // 게임 씬에 두고, 받을 팝업이 없을 때 뒤로(ESC)를 누르면 일시정지 메뉴를 연다
    public class PauseMenuOpener : MonoBehaviour
    {
        [SerializeField] private RunnerController runner;   // 도전을 저장하거나 포기하고 타이틀로 간다

        private EventManager events;   // 구독한 곳, Play를 끌 때 Managers가 먼저 사라져도 여기서 푼다

        /// <summary>뒤로 눌림을 구독한다.</summary>
        private void OnEnable()
        {
            events = Managers.Event;
            events.Subscribe<BackPressedEvent>(HandleBackPressed);
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDisable()
        {
            events.Unsubscribe<BackPressedEvent>(HandleBackPressed);
        }

        /// <summary>일시정지 메뉴를 연다.</summary>
        /// <param name="evt">뒤로 눌림</param>
        private void HandleBackPressed(BackPressedEvent evt)
        {
            Managers.UI.Popup.Open<PauseMenuUI>().Show(runner.Context.Saver, runner.QuitToTitle);
        }
    }
}
