using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Majungbul.House
{
    /// <summary>
    /// 화면 후처리(URP Volume)를 실행할 때 코드로 만든다: 가장자리 어둡기(비네트), 필름 입자, 불빛 번짐(블룸), 색 번짐(색수차), 채도.
    /// 규칙은 바꾸지 않고 그리기만 한다. HouseFlow가 위험도·충격·채도 낮추기를 알려 준다.
    /// 카메라에 붙인다(씬 빌더가 붙인다). UI(화면 덮는 Canvas)에는 적용되지 않는다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class HousePost : MonoBehaviour
    {
        [Header("평소")]
        [SerializeField] float baseVignette = 0.5f;                  // ADR 0022: 가장자리를 더 어둡게, ADR 0030에서 0.36 → 0.46 → 0.5
        [SerializeField] float grain = 0.32f;
        [SerializeField] float bloom = 0.5f;
        [SerializeField] float bloomThreshold = 0.85f;
        [SerializeField] float saturation = 10f;                     // 붉은빛이 살아나게(ADR 0022. 전에는 -6)
        [SerializeField] float contrast = 24f;

        [SerializeField] float gloomVignette = 0.1f;                 // 마중불이 다 탔을 때 평소 값에 더하는 가장자리 어둠(ADR 0030)

        [Header("그것이 가까울 때(위험도 1 기준)")]
        [SerializeField] float dangerVignette = 0.62f;                // ADR 0030에서 0.52 → 0.62(평소 값이 올라서)
        [SerializeField] float dangerAberration = 0.45f;
        [SerializeField] float dangerGrain = 0.3f;           // 평소 값에 더한다

        [Header("충격(붙잡힘·문이 열림)과 반전")]
        [SerializeField] float pulseAberration = 1f;
        [SerializeField] float pulseSeconds = 0.6f;
        [SerializeField] float twistSaturation = -55f;       // 반전 뒤, 등롱이 켜지기 전까지의 채도
        [SerializeField] float gradeSpeed = 0.7f;            // 채도가 바뀌는 빠르기(1초에 얼마나)

        Vignette _vignette;
        FilmGrain _grain;
        Bloom _bloom;
        ChromaticAberration _aberration;
        ColorAdjustments _color;
        float _danger, _dangerShown, _desat, _desatShown, _pulse, _gloom, _gloomShown;

        void Awake()
        {
            var cam = GetComponent<Camera>();
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;

            var go = new GameObject("PostVolume");
            go.transform.SetParent(transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _vignette = profile.Add<Vignette>(true);
            _vignette.intensity.Override(baseVignette);
            _vignette.smoothness.Override(0.55f);
            _grain = profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Medium1);
            _grain.intensity.Override(grain);
            _grain.response.Override(0.7f);
            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(bloomThreshold);
            _bloom.intensity.Override(bloom);
            _bloom.scatter.Override(0.6f);
            _aberration = profile.Add<ChromaticAberration>(true);
            _aberration.intensity.Override(0f);
            _color = profile.Add<ColorAdjustments>(true);
            _color.saturation.Override(saturation);
            _color.contrast.Override(contrast);
            volume.profile = profile;
        }

        /// <summary>쫓아오는 그것이 가까운 정도(0~1).</summary>
        public void SetDanger(float level) => _danger = Mathf.Clamp01(level);

        /// <summary>마중불이 줄어든 정도(0~1). 클수록 가장자리가 천천히 어두워진다(ADR 0030).</summary>
        public void SetGloom(float level) => _gloom = Mathf.Clamp01(level);

        /// <summary>색을 빼거나(반전 뒤) 되돌린다(등롱이 켜졌을 때).</summary>
        public void SetDesaturate(bool on) => _desat = on ? 1f : 0f;

        /// <summary>화면이 한 번 일그러졌다 돌아온다.</summary>
        public void Pulse() => _pulse = 1f;

        void Update()
        {
            if (_vignette == null) return;
            float dt = Time.unscaledDeltaTime;
            _dangerShown = Mathf.MoveTowards(_dangerShown, _danger, dt * 2f);
            _desatShown = Mathf.MoveTowards(_desatShown, _desat, dt * gradeSpeed);
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt / Mathf.Max(0.05f, pulseSeconds));

            _gloomShown = Mathf.MoveTowards(_gloomShown, _gloom, dt * 0.5f);
            float calm = baseVignette + gloomVignette * _gloomShown;
            _vignette.intensity.value = Mathf.Lerp(calm, Mathf.Max(calm, dangerVignette), Mathf.Max(_dangerShown, _pulse));
            _aberration.intensity.value = Mathf.Max(dangerAberration * _dangerShown, pulseAberration * _pulse);
            _grain.intensity.value = grain + dangerGrain * _dangerShown;
            _color.saturation.value = Mathf.Lerp(saturation, twistSaturation, _desatShown);
        }
    }
}
