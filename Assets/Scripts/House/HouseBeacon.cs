using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Majungbul.House
{
    /// <summary>
    /// 길 안내 표시(ADR 0020): "지금 울릴 물건" 한 곳을 빛으로 가리킨다. 어느 물건인지는 HouseFlow가 Core.SoundChain으로 정해 알려 준다.
    /// 물건 둘레를 비추는 빛, 퍼지는 고리, 물건 위에서 오르내리는 마름모로 이루어진다. 규칙은 바꾸지 않는다.
    /// ready = 지금 울리면 아이에게 들린다(밝게 뛴다). ready가 아니면 다음 차례라는 뜻으로 옅게 가만히 켜 둔다.
    /// </summary>
    public class HouseBeacon : MonoBehaviour
    {
        [Header("그림·빛 (씬 빌더가 연결)")]
        [SerializeField] Light2D glow;                 // 물건 둘레를 비추는 빛
        [SerializeField] SpriteRenderer ring;          // 퍼지는 고리
        /// <summary>녹화용(트레일러): 물건 위의 마름모 표시를 감춘다. 빛과 고리는 그대로다.</summary>
        public static bool HideMarks;

        [SerializeField] Transform markRoot;           // 물건 위의 마름모(오르내린다)
        [SerializeField] SpriteRenderer mark;
        [SerializeField] SpriteRenderer markBack;      // 마름모의 어두운 테두리

        [Header("조정값")]
        [SerializeField] Color readyColor = new Color(1f, 0.82f, 0.5f);
        [SerializeField] Color waitColor = new Color(0.9f, 0.86f, 0.8f);
        [SerializeField] float readyIntensity = 1.15f; // 지금 울릴 물건의 빛 세기
        [SerializeField] float waitIntensity = 0.5f;   // 다음 차례 물건의 빛 세기
        [SerializeField] float pulsePerSecond = 1.1f;  // 고리가 퍼지는 횟수(초당)
        [SerializeField] float ringFrom = 0.9f;        // 고리 지름(칸): 처음
        [SerializeField] float ringTo = 2.6f;          // 고리 지름(칸): 끝
        [SerializeField] float markHeight = 1.15f;     // 물건 칸 가운데에서 마름모까지(칸)
        [SerializeField] float markBob = 0.1f;         // 마름모가 오르내리는 폭(칸)
        [SerializeField] float fadePerSecond = 4f;     // 켜지고 꺼지는 빠르기

        bool _on, _ready;
        float _k;                                      // 보이는 정도(0~1)
        float _readyK;                                 // 0 = 다음 차례, 1 = 지금 울릴 차례

        /// <summary>world 자리의 물건을 가리킨다.</summary>
        public void Show(Vector3 world, bool ready)
        {
            if (!_on || (transform.position - world).sqrMagnitude > 0.01f) _k = 0f;   // 다른 물건으로 옮기면 새로 켜진다
            transform.position = world;
            _on = true;
            _ready = ready;
        }

        public void Hide() { _on = false; HideTrail(); }

        // ── 바닥의 길 안내 점(ADR 0026): 주인공에서 "지금 울릴 물건"까지 걸어갈 길을 점으로 찍는다 ──
        [Header("길 안내 점")]
        [SerializeField] float trailSize = 0.16f;       // 점 크기(칸)
        [SerializeField] float trailAlpha = 0.6f;       // 가장 밝을 때의 불투명도
        [SerializeField] float trailFlow = 1.6f;        // 밝은 점이 물건 쪽으로 흘러가는 빠르기
        [SerializeField] int trailOrder = 50;           // 그리는 순서(바닥·벽 위, 가구·인물 아래)
        readonly System.Collections.Generic.List<SpriteRenderer> _dots = new System.Collections.Generic.List<SpriteRenderer>();
        int _dotCount;

        /// <summary>points(가까운 칸부터)에 점을 찍는다. 점 오브젝트는 처음 필요할 때 만들고 다시 쓴다.</summary>
        public void ShowTrail(System.Collections.Generic.IList<Vector3> points)
        {
            if (mark == null || points == null) { HideTrail(); return; }
            for (int i = _dots.Count; i < points.Count; i++)
            {
                var go = new GameObject("GuideDot");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = mark.sprite;
                sr.sharedMaterial = mark.sharedMaterial;                // 조명 없는 재질(어둠 속에서도 보인다)
                sr.sortingOrder = trailOrder;
                go.transform.localScale = Vector3.one * trailSize;
                go.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                _dots.Add(sr);
            }
            _dotCount = points.Count;
            for (int i = 0; i < _dots.Count; i++)
            {
                bool on = i < _dotCount;
                _dots[i].enabled = on;
                if (on) _dots[i].transform.position = points[i];
            }
        }

        public void HideTrail()
        {
            _dotCount = 0;
            for (int i = 0; i < _dots.Count; i++) if (_dots[i] != null) _dots[i].enabled = false;
        }

        void UpdateTrail()
        {
            for (int i = 0; i < _dotCount && i < _dots.Count; i++)
            {
                float wave = Mathf.Repeat(Time.time * trailFlow - i * 0.22f, 1f);   // 밝은 점이 물건 쪽으로 차례로 흐른다
                _dots[i].color = new Color(readyColor.r, readyColor.g, readyColor.b, trailAlpha * (0.3f + 0.7f * (1f - wave)) * _k);
            }
        }

        void Update()
        {
            UpdateTrail();
            _k = Mathf.MoveTowards(_k, _on ? 1f : 0f, fadePerSecond * Time.deltaTime);
            _readyK = Mathf.MoveTowards(_readyK, _ready ? 1f : 0f, fadePerSecond * Time.deltaTime);
            bool visible = _k > 0.001f;
            Color tint = Color.Lerp(waitColor, readyColor, _readyK);
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * pulsePerSecond * Mathf.PI * 2f);

            if (glow != null)
            {
                glow.enabled = visible;
                glow.color = tint;
                glow.intensity = _k * Mathf.Lerp(waitIntensity, readyIntensity * (0.8f + 0.2f * beat), _readyK);
            }
            if (ring != null)
            {
                ring.enabled = visible && _readyK > 0.01f;                  // 고리는 지금 울릴 차례일 때만 퍼진다
                float w = (Time.time * pulsePerSecond) % 1f;
                ring.transform.localScale = Vector3.one * Mathf.Lerp(ringFrom, ringTo, w);
                ring.color = new Color(tint.r, tint.g, tint.b, (1f - w) * 0.8f * _k * _readyK);
            }
            if (markRoot != null)
                markRoot.localPosition = new Vector3(0f, markHeight + markBob * (beat - 0.5f) * 2f * _readyK, 0f);
            if (mark != null)
            {
                mark.enabled = visible && !HideMarks;
                mark.color = new Color(tint.r, tint.g, tint.b, _k * Mathf.Lerp(0.6f, 1f, _readyK));
            }
            if (markBack != null)
            {
                markBack.enabled = visible && !HideMarks;
                markBack.color = new Color(0.05f, 0.05f, 0.08f, _k * 0.9f);
            }
        }
    }
}
