using System.Collections;
using Majungbul.Core;
using UnityEngine;

namespace Majungbul.House
{
    /// <summary>
    /// 격자 위의 인물(주인공·자녀·기다리는 이). 한 번에 한 칸씩 움직이고 4방향을 바라본다.
    /// 논리상의 칸(Cell)은 걸음을 시작하는 순간 목적지로 바뀌고, 그 칸을 지도에서 막는다.
    /// </summary>
    public class HouseActor : MonoBehaviour
    {
        [SerializeField] Transform faceMarker;          // 바라보는 방향 표시(점)
        [SerializeField] float faceOffset = 0.28f;
        [SerializeField] float stepsPerSecond = 4f;
        [SerializeField] SpriteRenderer bodyRenderer;   // 방향별 그림을 쓸 때만 연결(씬 빌더). 비어 있으면 도형 + 방향 점 그대로
        [SerializeField] Sprite[] facingSprites = new Sprite[0];   // Dir4 순서(아래·왼쪽·오른쪽·위). 빈 칸은 아래 방향 그림으로 대신한다
        [SerializeField] Sprite[] walkSprites = new Sprite[0];     // 걷기 그림. 방향마다 2장(Dir4 순서 × 2). 비어 있으면 서 있는 그림 그대로
        [SerializeField] Sprite restSprite;                        // 쉬는 자세(아이가 자리에 앉아 있을 때). 비어 있으면 서 있는 그림

        [SerializeField, Range(0.1f, 1f)] float walkFramePortion = 0.5f;   // 한 걸음 중 걷기 그림을 보이는 비율. 나머지는 서 있는 그림(걷기1 → 서기 → 걷기2 → 서기)
        [SerializeField] bool depthSort = true;                    // 아래쪽(화면 앞)에 있을수록 위에 그린다. 키 큰 가구 뒤로 돌아가면 가려진다
        [SerializeField] int depthOffset = 5;                      // 같은 줄의 가구보다 위에 그리기 위한 값

        int _stepCount;
        bool _walkFrame;
        bool _resting;

        public Cell Cell { get; private set; }
        public Dir4 Facing { get; private set; } = Dir4.Down;
        public bool IsMoving { get; private set; }

        /// <summary>
        /// 서 있는 칸을 다른 이가 못 지나가게 막는가. 주인공(망자)은 막지 않는다(HousePlayer): 산 사람은 망자를 보지 못하고(R1),
        /// 주인공이 다용도실처럼 한 칸짜리 입구에 서 있으면 아이가 그 방으로 올 길이 없어 소리를 내도 아무 일도 없었다(12/13 실행).
        /// </summary>
        protected virtual bool BlocksCell => true;
        public float StepsPerSecond { get => stepsPerSecond; set => stepsPerSecond = value; }
        protected GridMap Map { get; private set; }

        public static Vector3 CellToWorld(Cell c) => new Vector3(c.X + 0.5f, c.Y + 0.5f, 0f);
        public static Cell WorldToCell(Vector3 p) => new Cell(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));

        /// <summary>그리는 순서. 칸의 y가 작을수록(화면 아래쪽일수록) 큰 값이다. 씬 빌더가 가구에도 같은 식을 쓴다.</summary>
        public static int DepthOrder(int mapHeight, float cellY, int offset)
            => 100 + Mathf.RoundToInt((mapHeight - 1 - cellY) * 10f) + offset;

        void LateUpdate()
        {
            if (!depthSort || bodyRenderer == null || Map == null) return;
            bodyRenderer.sortingOrder = DepthOrder(Map.Height, transform.position.y - 0.5f, depthOffset);
        }

        /// <summary>지도에 올리고 start 칸에 세운다. 이전 칸의 막힘은 풀고, 진행 중인 걸음은 멈춘다.</summary>
        public virtual void Bind(GridMap map, Cell start, Dir4 facing)
        {
            StopAllCoroutines();
            IsMoving = false;
            _walkFrame = false;
            ApplySprite();
            if (Map != null && BlocksCell) Map.SetBlocked(Cell, false);
            Map = map;
            Cell = start;
            if (BlocksCell) Map.SetBlocked(Cell, true);
            transform.position = CellToWorld(start);
            SetFacing(facing);
        }

        /// <summary>지도에서 내린다(사라지기 전에 호출해 칸 막힘을 푼다).</summary>
        public void Leave()
        {
            StopAllCoroutines();
            IsMoving = false;
            if (Map != null && BlocksCell) Map.SetBlocked(Cell, false);
            Map = null;
        }

        public void SetFacing(Dir4 d)
        {
            Facing = d;
            ApplySprite();
            if (faceMarker == null) return;
            var v = Dir4Util.Delta(d);
            faceMarker.localPosition = new Vector3(v.X * faceOffset, v.Y * faceOffset, 0f);
        }

        /// <summary>쉬는 자세를 켜고 끈다(걷는 동안에는 걷기 그림이 먼저다).</summary>
        public void SetResting(bool on)
        {
            _resting = on;
            ApplySprite();
        }

        /// <summary>지금 상태(걷는 중 / 쉬는 중 / 서 있음)와 방향에 맞는 그림을 고른다. 그림이 연결되지 않았으면 아무것도 하지 않는다.</summary>
        void ApplySprite()
        {
            if (bodyRenderer == null) return;
            Sprite s = null;
            int d = (int)Facing;
            if (IsMoving && _walkFrame && walkSprites != null && walkSprites.Length >= (d + 1) * 2)
                s = walkSprites[d * 2 + (_stepCount & 1)];
            else if (_resting && restSprite != null)
                s = restSprite;
            if (s == null && facingSprites != null && facingSprites.Length > 0)
            {
                s = d < facingSprites.Length ? facingSprites[d] : null;
                if (s == null) s = facingSprites[0];
            }
            if (s != null) bodyRenderer.sprite = s;
        }

        /// <summary>d 방향으로 돌아서고, 그 칸이 비어 있으면 한 칸 걷는다. 걸음을 시작했으면 true.</summary>
        public bool TryStep(Dir4 d)
        {
            if (IsMoving || Map == null) return false;
            SetFacing(d);
            var next = Cell + Dir4Util.Delta(d);
            if (!Map.IsWalkable(next)) return false;
            StartCoroutine(StepRoutine(next));
            return true;
        }

        /// <summary>바로 옆 칸으로 걷는다(경로 탐색 결과용).</summary>
        public bool TryStepTo(Cell next)
        {
            int dx = next.X - Cell.X, dy = next.Y - Cell.Y;
            if (Mathf.Abs(dx) + Mathf.Abs(dy) != 1) return false;
            Dir4 d = dx > 0 ? Dir4.Right : dx < 0 ? Dir4.Left : dy > 0 ? Dir4.Up : Dir4.Down;
            return TryStep(d);
        }

        IEnumerator StepRoutine(Cell next)
        {
            IsMoving = true;
            _stepCount++;
            _walkFrame = true;
            ApplySprite();                                  // 걸음 앞부분은 걷기 그림(걸음마다 두 장을 번갈아), 뒷부분은 서 있는 그림
            if (BlocksCell) { Map.SetBlocked(Cell, false); Map.SetBlocked(next, true); }
            Cell = next;

            var from = transform.position;
            var to = CellToWorld(next);
            float dur = 1f / Mathf.Max(0.1f, stepsPerSecond);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                if (_walkFrame && t >= dur * walkFramePortion) { _walkFrame = false; ApplySprite(); }
                transform.position = Vector3.Lerp(from, to, t / dur);
                yield return null;
            }
            transform.position = to;
            IsMoving = false;
            _walkFrame = false;
            ApplySprite();
            OnStepped();
        }

        protected virtual void OnStepped() { }
    }
}
