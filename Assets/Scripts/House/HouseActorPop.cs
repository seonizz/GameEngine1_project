using UnityEngine;

namespace Majungbul.House
{
    /// <summary>
    /// 인물이 배경에 묻히지 않게 한다(ADR 0015). 규칙과 무관하다.
    ///   윤곽: 몸 그림을 상하좌우 1픽셀씩 옮긴 어두운 사본 4장을 몸 뒤에 그린다(밝은 바닥 위에서 구분된다)
    ///   자체 밝기: 조명을 받지 않는 사본을 몸 위에 반투명하게 겹친다(어두운 방에서도 glow만큼은 보인다)
    ///   그림자: 발밑의 어두운 타원
    /// 몸 그림(방향·걷기 프레임), 투명도, 색, 그리는 순서는 매 프레임 몸에서 베껴 온다.
    /// </summary>
    public class HouseActorPop : MonoBehaviour
    {
        [SerializeField] SpriteRenderer source;
        [SerializeField] SpriteRenderer glowCopy;
        [SerializeField] SpriteRenderer[] outline = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer shadow;
        [SerializeField] float glow = 0.5f;                                   // 0 = 조명만 받음, 1 = 조명과 무관하게 원래 색
        [SerializeField] Color outlineColor = new Color(0.03f, 0.03f, 0.06f, 0.9f);
        [SerializeField] float shadowAlpha = 0.35f;

        void LateUpdate()
        {
            if (source == null) return;
            var c = source.color;
            int order = source.sortingOrder;
            bool on = source.enabled;
            if (glowCopy != null)
            {
                glowCopy.enabled = on;
                glowCopy.sprite = source.sprite;
                glowCopy.flipX = source.flipX;
                glowCopy.sortingOrder = order + 1;
                glowCopy.color = new Color(c.r, c.g, c.b, c.a * glow);
            }
            foreach (var o in outline)
            {
                if (o == null) continue;
                o.enabled = on;
                o.sprite = source.sprite;
                o.flipX = source.flipX;
                o.sortingOrder = order - 1;
                o.color = new Color(outlineColor.r, outlineColor.g, outlineColor.b, outlineColor.a * c.a);
            }
            if (shadow != null)
            {
                shadow.enabled = on;
                shadow.sortingOrder = order - 2;
                shadow.color = new Color(0f, 0f, 0f, shadowAlpha * c.a);
            }
        }
    }
}
