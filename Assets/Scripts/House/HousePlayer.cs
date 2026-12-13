using Majungbul.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Majungbul.House
{
    /// <summary>
    /// 방향키/WASD로 한 칸씩 이동(누르고 있으면 계속), Shift 달리기, E/Space/Enter로 앞 칸 조사, R 이 밤부터 다시, Shift+R 처음부터.
    /// 벽을 향해 누르면 돌아서기만 한다(쯔꾸르식).
    /// </summary>
    public class HousePlayer : HouseActor
    {
        [SerializeField] HouseFlow flow;
        [SerializeField] float runMultiplier = 1.7f;

        float _walkSpeed;

        void Awake() => _walkSpeed = StepsPerSecond;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || flow == null) return;

            if (kb.rKey.wasPressedThisFrame && flow.RestartKeyAllowed)
            {
                // R: 이 밤부터 다시. Shift+R: 처음부터(ADR 0011)
                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) flow.Restart(); else flow.RestartNight();
                return;
            }
            if (!flow.PlayerCanAct) return;

            if (!IsMoving && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                flow.Interact(Cell + Dir4Util.Delta(Facing));
                return;
            }

            Dir4? want = null;
            // 아주 짧게 톡 누른 키도 놓치지 않게 "이번 프레임에 눌렸다"도 함께 본다(12/13 실행: 짧은 누름이 돌아서기로 읽히지 않은 경우가 있었다)
            if (Held(kb.upArrowKey) || Held(kb.wKey)) want = Dir4.Up;
            else if (Held(kb.downArrowKey) || Held(kb.sKey)) want = Dir4.Down;
            else if (Held(kb.leftArrowKey) || Held(kb.aKey)) want = Dir4.Left;
            else if (Held(kb.rightArrowKey) || Held(kb.dKey)) want = Dir4.Right;

            if (want.HasValue && !IsMoving)
            {
                StepsPerSecond = _walkSpeed * (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed ? runMultiplier : 1f);
                TryStep(want.Value);
            }
        }

        static bool Held(UnityEngine.InputSystem.Controls.KeyControl k) => k.isPressed || k.wasPressedThisFrame;

        protected override bool BlocksCell => false;                  // 망자는 길을 막지 않는다(HouseActor.BlocksCell)

        protected override void OnStepped()
        {
            if (flow != null) flow.OnPlayerStepped(Cell);
        }
    }
}
