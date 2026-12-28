using UnityEditor;
using UnityEngine;

namespace Study
{
    // 수호석 옆 포탑이 두 번 맞는 과정을 콘솔에 찍는다 (메뉴 Tools/공부/기물 구조)
    public static class StudyDemo
    {
        /// <summary>처음부터 끝까지 한 번 돌린다.</summary>
        [MenuItem("Tools/공부/기물 구조")]
        private static void Run()
        {
            PartBody mine = new PartBody(new PlacedPart("우리 포탑", new Vector2Int(3, 2)));
            PartBody enemy = new PartBody(new PlacedPart("적 포탑", new Vector2Int(0, 0)));
            Turret myTurret = new Turret(mine);
            Turret enemyTurret = new Turret(enemy);

            mine.Part.Rules.DamageCap = 15d;   // 옆의 수호석이 걸어 준 규칙
            Print("1. 시작", mine);

            enemyTurret.Tick(mine);
            Print("2. 피해 40을 맞음 (한도 15)", mine);

            mine.Part.Rules.DamageCap = 0d;    // 수호석이 부서져 규칙이 사라짐
            enemyTurret.Tick(mine);
            Print("3. 수호석이 부서진 뒤 또 40을 맞음", mine);

            Debug.Log($"4. 우리 포탑이 쏠 수 있나? {myTurret.Tick(enemy)}");
        }

        /// <summary>기물의 지금 모습을 한 줄로 찍는다.</summary>
        /// <param name="step">무슨 일이 있었는지</param>
        /// <param name="body">볼 몸</param>
        private static void Print(string step, PartBody body)
        {
            Debug.Log($"{step} → {body.Part.Name}: 체력 {body.Hp}, 한도 {body.Part.Rules.DamageCap}, 부서짐 {body.Part.Duel.IsBroken}");
        }
    }
}
