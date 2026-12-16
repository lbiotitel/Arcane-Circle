using UnityEngine;

namespace WagonSystem
{
    // 상태이상의 이름과 걸린 대상에 입힐 색
    public static class StatusStyle
    {
        private static readonly Color burnColor = new Color(1f, 0.5f, 0.25f);
        private static readonly Color slowColor = new Color(0.45f, 0.75f, 1f);
        private static readonly Color corrodeColor = new Color(0.55f, 0.95f, 0.35f);
        private static readonly Color shieldColor = new Color(0.65f, 0.85f, 1f);
        private static readonly Color sealColor = new Color(0.75f, 0.5f, 1f);
        private static readonly Color blindColor = new Color(0.55f, 0.55f, 0.6f);
        private static readonly Color stunColor = new Color(1f, 0.9f, 0.3f);

        /// <summary>상태이상의 이름을 준다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>이름</returns>
        public static string GetName(EStatus status)
        {
            return status switch
            {
                EStatus.Burn => "화상",
                EStatus.Slow => "둔화",
                EStatus.Corrode => "부식",
                EStatus.Seal => "봉인",
                EStatus.Blind => "실명",
                _ => "기절",
            };
        }

        /// <summary>기물에 입힐 색을 고른다 (상태이상이 없으면 보호막 색).</summary>
        /// <param name="part">기물의 몸</param>
        /// <returns>모형에 곱할 색</returns>
        public static Color GetColor(RunnerPart part)
        {
            Color color = GetColor(part.Status);
            return color == Color.white && (part.Shield > 0d || part.IsInvincible) ? shieldColor : color;
        }

        /// <summary>걸린 것 중 가장 중요한 상태이상의 색을 준다.</summary>
        /// <param name="holder">걸린 상태이상</param>
        /// <returns>입힐 색, 없으면 흰색</returns>
        public static Color GetColor(StatusHolder holder)
        {
            if (holder.Has(EStatus.Stun)) return stunColor;
            if (holder.Has(EStatus.Seal)) return sealColor;
            if (holder.Has(EStatus.Blind)) return blindColor;
            if (holder.Has(EStatus.Burn)) return burnColor;
            if (holder.Has(EStatus.Corrode)) return corrodeColor;
            return holder.Has(EStatus.Slow) ? slowColor : Color.white;
        }
    }
}
