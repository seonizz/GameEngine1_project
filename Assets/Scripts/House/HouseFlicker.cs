using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Majungbul.House
{
    /// <summary>불·등롱의 빛을 불규칙하게 흔든다(밝기만. 켜고 끄는 것은 HouseProp이 한다).</summary>
    public class HouseFlicker : MonoBehaviour
    {
        [SerializeField] Light2D target;                 // 비워 두면 같은 오브젝트의 Light2D
        [SerializeField] float amount = 0.2f;            // 밝기가 흔들리는 폭(비율)
        [SerializeField] float speed = 6f;

        /// <summary>불의 세기(0~1). 송별불이 사그라들면 HouseProp이 낮춘다. 빛의 밝기에 곱해진다.</summary>
        public float Level { get; set; } = 1f;

        float _base;
        bool _ready;

        void Start()
        {
            if (target == null) target = GetComponent<Light2D>();
            if (target == null) return;
            _base = target.intensity;
            _ready = true;
        }

        void Update()
        {
            if (!_ready || !target.enabled) return;
            float slow = Mathf.PerlinNoise(Time.time * speed, 0.37f) * 2f - 1f;
            float fast = Mathf.PerlinNoise(Time.time * speed * 2.7f, 4.1f) * 2f - 1f;
            target.intensity = _base * Mathf.Clamp01(Level) * (1f + amount * (0.7f * slow + 0.3f * fast));
        }
    }
}
