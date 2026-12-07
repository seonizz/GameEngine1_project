using UnityEngine;

namespace Majungbul.House
{
    /// <summary>그림 여러 장을 차례로 되풀이해 보인다(불꽃, 불 켜진 등롱).</summary>
    public class HouseSpriteAnim : MonoBehaviour
    {
        [SerializeField] SpriteRenderer target;          // 비워 두면 같은 오브젝트의 SpriteRenderer
        [SerializeField] Sprite[] frames = new Sprite[0];
        [SerializeField] float framesPerSecond = 8f;

        void Awake()
        {
            if (target == null) target = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (target == null || frames.Length == 0) return;
            var f = frames[(int)(Time.time * framesPerSecond) % frames.Length];
            if (f != null) target.sprite = f;
        }
    }
}
