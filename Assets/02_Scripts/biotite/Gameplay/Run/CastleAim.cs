using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WagonSystem;

namespace RunSystem
{
    // 좌클릭을 누르는 동안 커서가 가리키는 바닥 점을 성 조준점으로 넘긴다 (UI 위면 조준하지 않는다)
    public class CastleAim
    {
        private readonly RunnerWagon wagon;
        private readonly Camera camera;
        private readonly Plane ground = new Plane(Vector3.up, Vector3.zero);

        /// <summary>조준할 마차와 화면 카메라를 받는다.</summary>
        /// <param name="wagon">성을 가진 마차</param>
        /// <param name="camera">화면 카메라</param>
        public CastleAim(RunnerWagon wagon, Camera camera)
        {
            this.wagon = wagon;
            this.camera = camera;
        }

        /// <summary>이번 프레임의 조준점을 성에 넘긴다.</summary>
        public void Tick()
        {
            wagon.AimCastle(TryGetPoint(out Vector3 point) ? point : (Vector3?)null);
        }

        /// <summary>좌클릭 중이고 UI 위가 아니면 커서 아래 바닥 점을 구한다.</summary>
        /// <param name="point">바닥 점</param>
        /// <returns>조준 중인지</returns>
        private bool TryGetPoint(out Vector3 point)
        {
            point = Vector3.zero;
            Mouse mouse = Mouse.current;
            if (mouse == null || camera == null || !mouse.leftButton.isPressed) return false;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return false;
            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (!ground.Raycast(ray, out float enter)) return false;
            point = ray.GetPoint(enter);
            return true;
        }
    }
}
