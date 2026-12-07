using System.Collections;
using UnityEngine;

namespace Majungbul.House
{
    /// <summary>소리 물건을 건드린 순간의 연출(수업 12주차: 한 장면에 두 가지를 비교). HouseFlow의 noiseFeedback으로 하나만 켠다.</summary>
    public enum NoiseFeedback { None, RingBurst, FlyToChild }

    /// <summary>인물 머리 위에 잠깐 뜨는 표시(글 대신 반응을 보여 준다). Alert "!", Question "?", Dots "…".</summary>
    public enum Emote { Alert, Question, Dots }

    /// <summary>
    /// 한 번 재생하고 사라지는 화면 연출. 규칙은 바꾸지 않는다: 아이가 들었는지는 HouseFlow가 판정해서 알려 주고, 여기서는 그리기만 한다.
    /// 그림은 재생할 때 만들고 끝나면 지운다. 처음부터(R)는 씬을 다시 불러오므로 남는 그림이 없다.
    /// A안 RingBurst: 물건 자리에서 고리가 퍼진다. 아이가 들었으면 크고 진하게, 못 들었으면 작고 옅게.
    /// B안 FlyToChild: 작은 빛이 물건에서 아이 쪽으로 날아간다. 들었으면 아이에게 닿아 작게 튀고, 못 들었으면 조금 가다 사라진다.
    /// </summary>
    public class HouseFx : MonoBehaviour
    {
        [Header("그림 (씬 빌더가 연결)")]
        [SerializeField] Sprite ringSprite;                  // 지름 1칸짜리 고리
        [SerializeField] Sprite dotSprite;                   // 지름 1칸짜리 원
        [SerializeField] Material material;                  // 어둠 속에서도 보이도록 조명을 받지 않는 재질
        [SerializeField] int sortingOrder = 950;   // 깊이 순서(100~420)로 그리는 가구·인물보다 위
        [SerializeField] Color color = new Color(1f, 0.93f, 0.75f, 1f);

        [Header("A안: 고리 퍼짐")]
        [SerializeField] float ringSeconds = 0.45f;
        [SerializeField] float ringStartSize = 0.6f;         // 지름(칸)
        [SerializeField] float ringHeardSize = 4f;           // 아이가 들었을 때 끝 지름(칸)
        [SerializeField] float ringUnheardSize = 1.6f;       // 못 들었을 때 끝 지름(칸)
        [SerializeField] float ringHeardAlpha = 0.85f;
        [SerializeField] float ringUnheardAlpha = 0.35f;

        [Header("B안: 아이 쪽으로 날아감")]
        [SerializeField] float flySeconds = 0.35f;
        [SerializeField] float flyArc = 0.4f;                // 날아가는 길이 위로 휘는 높이(칸)
        [SerializeField] float flyUnheardCells = 1.5f;       // 못 들었을 때 날아가다 사라지는 거리(칸)
        [SerializeField] float dotSize = 0.22f;              // 지름(칸)
        [SerializeField] float popSize = 0.7f;               // 아이에게 닿았을 때 튀는 지름(칸)
        [SerializeField] float popSeconds = 0.2f;

        [Header("머리 위 표시 (그림은 씬 빌더가 Assets/Art/Fx에서 연결. 없으면 표시하지 않는다)")]
        [SerializeField] Sprite emoteAlert;
        [SerializeField] Sprite emoteQuestion;
        [SerializeField] Sprite emoteDots;
        [SerializeField] float emoteHeight = 1.55f;          // 인물이 선 칸의 바닥에서 표시 아래 끝까지(칸). 어른 그림 높이가 1.5칸이다
        [SerializeField] float emoteScale = 1.6f;
        [SerializeField] float emotePop = 0.12f;             // 커지며 나타나는 시간(초)
        [SerializeField] float emoteFade = 0.2f;

        /// <summary>인물 머리 위에 표시를 seconds초 띄운다. 인물이 걸어가면 따라간다.</summary>
        public void ShowEmote(Transform over, Emote kind, float seconds)
        {
            var sprite = kind == Emote.Alert ? emoteAlert : kind == Emote.Question ? emoteQuestion : emoteDots;
            if (!isActiveAndEnabled || sprite == null || over == null) return;
            StartCoroutine(EmoteRoutine(over, sprite, seconds));
        }

        IEnumerator EmoteRoutine(Transform over, Sprite sprite, float seconds)
        {
            var sr = Make("FxEmote", sprite, over.position);
            sr.color = Color.white;
            float total = Mathf.Max(0.1f, seconds);
            for (float t = 0f; t < total; t += Time.deltaTime)
            {
                if (over == null) break;
                float pop = EaseOut(t / Mathf.Max(0.01f, emotePop));
                sr.transform.position = over.position + Vector3.up * (emoteHeight - 0.5f + 0.12f * pop);
                sr.transform.localScale = Vector3.one * (emoteScale * Mathf.Lerp(0.3f, 1f, pop));
                float left = total - t;
                sr.color = new Color(1f, 1f, 1f, left < emoteFade ? left / Mathf.Max(0.01f, emoteFade) : 1f);
                yield return null;
            }
            Destroy(sr.gameObject);
        }

        public void Play(NoiseFeedback kind, Vector3 from, Transform child, bool heard)
        {
            if (!isActiveAndEnabled) return;
            if (kind == NoiseFeedback.RingBurst) StartCoroutine(RingRoutine(from, heard));
            else if (kind == NoiseFeedback.FlyToChild) StartCoroutine(FlyRoutine(from, child, heard));
        }

        // 처음에 빠르고 끝에서 느려진다(Ease Out).
        static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        SpriteRenderer Make(string objectName, Sprite sprite, Vector3 at)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, true);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            if (material != null) sr.sharedMaterial = material;
            return sr;
        }

        void Paint(SpriteRenderer sr, float alpha)
        {
            var c = color; c.a = color.a * alpha; sr.color = c;
        }

        IEnumerator RingRoutine(Vector3 at, bool heard)
        {
            var sr = Make("FxRing", ringSprite, at);
            float end = heard ? ringHeardSize : ringUnheardSize;
            float alpha = heard ? ringHeardAlpha : ringUnheardAlpha;
            float dur = Mathf.Max(0.05f, ringSeconds);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = EaseOut(t / dur);
                sr.transform.localScale = Vector3.one * Mathf.Lerp(ringStartSize, end, k);
                Paint(sr, alpha * (1f - k));
                yield return null;
            }
            Destroy(sr.gameObject);
        }

        IEnumerator FlyRoutine(Vector3 from, Transform child, bool heard)
        {
            var sr = Make("FxDot", dotSprite, from);
            sr.transform.localScale = Vector3.one * dotSize;
            Vector3 to = child != null ? child.position : from;
            if (!heard)
            {
                float d = Vector3.Distance(from, to);
                to = d > 0.001f ? Vector3.Lerp(from, to, Mathf.Clamp01(flyUnheardCells / d)) : from;
            }
            float dur = Mathf.Max(0.05f, flySeconds);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = EaseOut(t / dur);
                if (heard && child != null) to = child.position;          // 아이가 걷기 시작해도 따라간다
                sr.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (flyArc * 4f * k * (1f - k));
                Paint(sr, heard ? 1f : 1f - k);
                yield return null;
            }
            if (heard)
            {
                float pop = Mathf.Max(0.05f, popSeconds);
                for (float t = 0f; t < pop; t += Time.deltaTime)
                {
                    float k = EaseOut(t / pop);
                    if (child != null) sr.transform.position = child.position;
                    sr.transform.localScale = Vector3.one * Mathf.Lerp(dotSize, popSize, k);
                    Paint(sr, 1f - k);
                    yield return null;
                }
            }
            Destroy(sr.gameObject);
        }
    }
}
