using Majungbul.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Majungbul.House
{
    /// <summary>
    /// 방마다 하나씩 놓인 조명을 밝기 단계(Core.RoomLight)에 맞춰 부드럽게 켜고 끈다(ADR 0015).
    /// 어느 방이 어느 단계인지는 HouseFlow가 Core.RoomLights로 정해 알려 준다. 조명 오브젝트 이름은 "RoomLight_방이름"이다(씬 빌더).
    /// </summary>
    public class HouseRoomLights : MonoBehaviour
    {
        public const string Prefix = "RoomLight_";

        [SerializeField] Light2D[] lights = new Light2D[0];
        [SerializeField] float litIntensity = 0.85f;      // 전등이 켜진 방
        [SerializeField] float dimIntensity = 0.3f;       // 다녀간 방
        [SerializeField] float fadePerSecond = 1.4f;      // 밝기가 바뀌는 빠르기
        [SerializeField] Color litColor = new Color(1f, 0.6f, 0.34f);     // 촛불 같은 주황빛(ADR 0022)
        [SerializeField] Color dimColor = new Color(0.85f, 0.24f, 0.16f);  // 꺼져 가는 붉은빛

        [SerializeField] float flickerSpeed = 9f;         // 그것이 지나가는 방의 불빛이 떨리는 빠르기
        float[] _target, _now;
        bool[] _flicker;

        public int Count => lights.Length;
        public string NameOf(int i) => lights[i] != null && lights[i].name.StartsWith(Prefix) ? lights[i].name.Substring(Prefix.Length) : "";

        void Awake()
        {
            _target = new float[lights.Length];
            _now = new float[lights.Length];
            _flicker = new bool[lights.Length];
        }

        /// <summary>i번째 방의 불빛을 떨리게 한다(사흘째, 그것이 있는 방).</summary>
        public void SetFlicker(int i, bool on)
        {
            if (_flicker != null && i >= 0 && i < _flicker.Length) _flicker[i] = on;
        }

        public void SetLevel(int i, RoomLight level)
        {
            if (_target == null || i < 0 || i >= _target.Length) return;
            _target[i] = level == RoomLight.Lit ? litIntensity : level == RoomLight.Dim ? dimIntensity : 0f;
        }

        void Update()
        {
            float step = fadePerSecond * Time.unscaledDeltaTime;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                _now[i] = Mathf.MoveTowards(_now[i], _target[i], step);
                float k = 1f;
                if (_flicker[i])                                  // 잡음으로 밝기를 흔들고, 가끔 아예 꺼진다
                {
                    float n = Mathf.PerlinNoise(Time.time * flickerSpeed, i * 7.3f);
                    k = n < 0.3f ? 0f : 0.4f + 0.6f * n;
                }
                lights[i].intensity = _now[i] * k;
                lights[i].color = Color.Lerp(dimColor, litColor, Mathf.InverseLerp(dimIntensity, litIntensity, _now[i]));
                lights[i].enabled = _now[i] > 0.001f;
            }
        }
    }
}
