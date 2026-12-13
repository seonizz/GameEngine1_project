using System.Collections.Generic;
using Majungbul.Core;
using UnityEngine;

namespace Majungbul.House
{
    /// <summary>
    /// 씬을 다시 불러와도 남는 한 판의 상태(ADR 0011). 밤 번호와 노크 결과만 PlayerPrefs에 남겨 타이틀의 "이어서"에 쓴다(ADR 0013). 그 밖의 진행은 저장하지 않는다.
    /// "이 밤부터 다시"(R)는 StartStage에 그 밤의 번호를 넣고 씬을 다시 불러온다. 처음부터(Shift+R)는 Clear 뒤 다시 불러온다.
    /// </summary>
    public static class HouseSession
    {
        /// <summary>시작할 밤. 1 = 서사 카드부터, 2 = 8월 14일, 3 = 8월 15일, 4 = 8월 16일.</summary>
        public static int StartStage = 1;
        /// <summary>true면 타이틀 메뉴 없이 StartStage의 밤으로 바로 간다(R로 이 밤을 다시 시작할 때). 한 번 쓰면 꺼진다.</summary>
        public static bool SkipTitle;
        /// <summary>둘째 날 노크 결과. 사흘째 속도와 결말 화면의 기록에 쓴다.</summary>
        public static int Blocked, Opened;
        /// <summary>15일 정전 때 창밖의 그것이 아이를 부른 결과(막음·열림). 15일을 다시 시작하면 0으로 돌아간다.</summary>
        public static int PullBlocked, PullOpened;
        public static int TotalBlocked => Blocked + PullBlocked;
        public static int TotalOpened => Opened + PullOpened;
        /// <summary>이번에 게임을 켠 뒤 본 결말.</summary>
        public static readonly HashSet<Ending> Seen = new HashSet<Ending>();
        /// <summary>주인공이 한 번이라도 들어가 본 방(방 조명, ADR 0015). 처음부터 다시 하면 비운다.</summary>
        public static readonly HashSet<string> Visited = new HashSet<string>();
        /// <summary>거울 놀람을 이미 보았는가(한 판에 한 번, ADR 0016).</summary>
        public static bool MirrorScared;
        public static bool MoveHintShown;                 // 첫 조작 안내를 이미 보였는가(프로그램을 켜 둔 동안 한 번)

        /// <summary>
        /// 게임(또는 Editor의 Play)이 시작될 때 한 번 비운다. Editor가 Play에 들어갈 때 스크립트 영역을 다시 불러오지 않는 설정이면
        /// 정적 변수가 앞선 Play의 값을 그대로 갖고 있기 때문이다(11/30 Unity에서 확인: 앞선 Play에서 R을 누른 뒤 다시 Play 하니 둘째 날부터 시작했다).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            Clear();
            Seen.Clear();
        }

        // ── 이어 하기 기록(ADR 0013): 밤이 시작될 때 그 밤의 번호와 앞선 결과만 PlayerPrefs에 남긴다. 게임을 꺼도 남는다. ──
        const string KeyStage = "majungbul.stage", KeyBlocked = "majungbul.blocked", KeyOpened = "majungbul.opened",
                     KeyPullBlocked = "majungbul.pullBlocked", KeyPullOpened = "majungbul.pullOpened";

        /// <summary>이어 할 밤(1~4. 1은 오프닝이 끝난 첫날 밤). 기록이 없으면 0.</summary>
        public static int SavedStage
        {
            get { int v = PlayerPrefs.GetInt(KeyStage, 0); return v >= 1 && v <= 4 ? v : 0; }
        }

        /// <summary>stage번째 밤이 시작됐음을 남긴다. 지금의 노크·부름 결과도 함께 남긴다.</summary>
        public static void Save(int stage)
        {
            if (stage < 1 || stage > 4) return;
            PlayerPrefs.SetInt(KeyStage, stage);
            PlayerPrefs.SetInt(KeyBlocked, Blocked);
            PlayerPrefs.SetInt(KeyOpened, Opened);
            PlayerPrefs.SetInt(KeyPullBlocked, PullBlocked);
            PlayerPrefs.SetInt(KeyPullOpened, PullOpened);
            PlayerPrefs.Save();
        }

        /// <summary>남겨 둔 기록을 불러와 StartStage와 결과에 넣는다. 기록이 없으면 false.</summary>
        public static bool Load()
        {
            int stage = SavedStage;
            if (stage == 0) return false;
            StartStage = stage;
            Blocked = PlayerPrefs.GetInt(KeyBlocked, 0);
            Opened = PlayerPrefs.GetInt(KeyOpened, 0);
            PullBlocked = PlayerPrefs.GetInt(KeyPullBlocked, 0);
            PullOpened = PlayerPrefs.GetInt(KeyPullOpened, 0);
            return true;
        }

        /// <summary>한 판을 처음 상태로 돌린다(다녀간 방, 거울, 부름 횟수). 본 결말 기록(Seen)과 저장은 건드리지 않는다.</summary>
        public static void ResetRun()
        {
            Visited.Clear();
            MirrorScared = false;
            PullBlocked = 0;
            PullOpened = 0;
        }

        public static void Clear()
        {
            StartStage = 1;
            SkipTitle = false;
            Visited.Clear();
            MirrorScared = false;
            Blocked = 0;
            Opened = 0;
            PullBlocked = 0;
            PullOpened = 0;
        }
    }
}
