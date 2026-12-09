using UnityEngine;

namespace Breakables
{
    // 스프라이트가 항상 카메라를 향하도록 카메라와 같은 방향으로 돌린다
    public class SpriteBillboard : MonoBehaviour
    {
        /// <summary>카메라가 움직인 뒤 같은 방향으로 맞춘다.</summary>
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
