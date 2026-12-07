using UnityEngine;

namespace Majungbul.House
{
    /// <summary>플레이어를 부드럽게 따라가되 지도 밖은 보여 주지 않는다.</summary>
    [RequireComponent(typeof(Camera))]
    public class HouseCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float smooth = 8f;

        Camera _cam;
        Vector2 _min, _max;
        bool _hasBounds;
        bool _focusOn;
        Vector3 _focus;
        float _focusSmooth;

        Vector3 Goal => _focusOn ? _focus : target.position;

        /// <summary>컷신: 따라가는 대상 대신 한 지점을 비춘다. smoothOverride가 작을수록 천천히 옮겨 간다.</summary>
        public void Focus(Vector3 world, float smoothOverride = 2.5f)
        {
            _focusOn = true;
            _focus = world;
            _focusSmooth = smoothOverride;
        }

        /// <summary>다시 대상(주인공)을 따라간다.</summary>
        public void FollowTarget() => _focusOn = false;

        float _baseSize = 5.625f, _zoom = 1f, _zoomGoal = 1f, _zoomSpeed = 1f;
        float _shakeAmp, _shakeLeft, _shakeTotal;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _baseSize = _cam.orthographicSize;
        }

        /// <summary>화면을 seconds초 동안 흔든다. amplitude는 처음의 흔들림 폭(칸)이고 점점 줄어든다.</summary>
        public void Shake(float amplitude, float seconds)
        {
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
            _shakeLeft = _shakeTotal = Mathf.Max(0.05f, seconds);
        }

        /// <summary>화면을 확대·축소한다. multiplier 1 = 원래 크기, 0.85 = 15% 가까이. speed는 1초에 바뀌는 양.</summary>
        public void Zoom(float multiplier, float speed = 1.5f)
        {
            _zoomGoal = Mathf.Clamp(multiplier, 0.5f, 1.5f);
            _zoomSpeed = Mathf.Max(0.05f, speed);
        }

        public void SetBounds(float width, float height)
        {
            _min = Vector2.zero;
            _max = new Vector2(width, height);
            _hasBounds = true;
            Snap();
        }

        public void Snap()
        {
            if (target == null) return;
            transform.position = Clamp(Goal);
        }

        void LateUpdate()
        {
            if (target == null) return;
            var goal = Clamp(Goal);
            float k = _focusOn ? _focusSmooth : smooth;
            transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-k * Time.deltaTime));

            float dt = Time.unscaledDeltaTime;
            if (_cam != null && _zoom != _zoomGoal)
            {
                _zoom = Mathf.MoveTowards(_zoom, _zoomGoal, _zoomSpeed * dt);
                _cam.orthographicSize = _baseSize * _zoom;
            }
            if (_shakeLeft > 0f)
            {
                _shakeLeft -= dt;
                float fade = Mathf.Clamp01(_shakeLeft / _shakeTotal);
                float t = Time.unscaledTime;
                transform.position += new Vector3(Mathf.Sin(t * 91f), Mathf.Cos(t * 77f), 0f) * (_shakeAmp * fade);
                if (_shakeLeft <= 0f) _shakeAmp = 0f;
            }
        }

        Vector3 Clamp(Vector3 p)
        {
            var pos = new Vector3(p.x, p.y, -10f);
            if (!_hasBounds || _cam == null) return pos;
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            pos.x = (_max.x - _min.x) <= halfW * 2f ? (_min.x + _max.x) / 2f : Mathf.Clamp(pos.x, _min.x + halfW, _max.x - halfW);
            pos.y = (_max.y - _min.y) <= halfH * 2f ? (_min.y + _max.y) / 2f : Mathf.Clamp(pos.y, _min.y + halfH, _max.y - halfH);
            return pos;
        }
    }
}
