#if UNITY_EDITOR
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Majungbul.House
{
    /// <summary>
    /// 에디터 전용 장면 녹화(트레일러용, 12/19). Play 중 F10을 누르면 Game 화면을 매 프레임 JPG로
    /// 프로젝트 폴더의 .scratch/trailer/clip_번호/ 에 남기고, 다시 누르면 멈춘다. 빌드에는 들어가지 않는다(파일 전체가 UNITY_EDITOR 안).
    /// 게임 시간은 건드리지 않는다(Time.captureFramerate를 쓰면 unscaledDeltaTime으로 도는 UI만 빨라진다).
    /// 대신 프레임마다 실제 시각을 times.txt에 적어, 영상으로 묶을 때 실제 빠르기로 맞춘다. 소리는 녹음하지 않는다.
    /// F11: HUD 글·미니맵·불씨 선·대사 창·길 안내 마름모를 화면에서만 감춘다(다시 누르면 보인다). 다시 하기로 씬이 바뀌어도 유지된다.
    /// 씬에 놓지 않아도 Play를 시작하면 스스로 생긴다.
    /// </summary>
    public class HouseTrailerRecorder : MonoBehaviour
    {
        const int TargetFps = 30;
        const int JpgQuality = 90;

        bool _recording, _clean;
        HouseUI _ui;
        int _frame, _clip, _oldTarget, _oldVsync;
        string _dir;
        StringBuilder _times;
        float _start;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<HouseTrailerRecorder>() != null) return;
            var go = new GameObject("TrailerRecorder (editor only)");
            DontDestroyOnLoad(go);
            go.AddComponent<HouseTrailerRecorder>();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f11Key.wasPressedThisFrame)
            {
                _clean = !_clean;
                HouseBeacon.HideMarks = _clean;
                Debug.Log("[Majungbul] 녹화용 화면 정리: " + (_clean ? "켬(HUD 감춤)" : "끔"));
            }
            if (_ui == null) _ui = FindFirstObjectByType<HouseUI>();
            if (_ui != null && _ui.CleanHud != _clean) _ui.SetCleanHud(_clean);
            if (!kb.f10Key.wasPressedThisFrame) return;
            if (_recording) StopRecording(); else StartRecording();
        }

        void StartRecording()
        {
            string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".scratch", "trailer");
            Directory.CreateDirectory(root);
            do { _clip++; _dir = Path.Combine(root, "clip_" + _clip.ToString("00")); } while (Directory.Exists(_dir));
            Directory.CreateDirectory(_dir);
            _frame = 0;
            _times = new StringBuilder();
            _start = Time.realtimeSinceStartup;
            _oldTarget = Application.targetFrameRate;
            _oldVsync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps;
            _recording = true;
            StartCoroutine(Capture());
            Debug.Log("[Majungbul] 녹화 시작: " + _dir);
        }

        void StopRecording()
        {
            _recording = false;
            Application.targetFrameRate = _oldTarget;
            QualitySettings.vSyncCount = _oldVsync;
            File.WriteAllText(Path.Combine(_dir, "times.txt"), _times.ToString());
            float sec = Time.realtimeSinceStartup - _start;
            Debug.Log("[Majungbul] 녹화 끝: " + _frame + "장, " + sec.ToString("0.0") + "초, 평균 " + (sec > 0f ? _frame / sec : 0f).ToString("0.0") + "fps → " + _dir);
        }

        IEnumerator Capture()
        {
            var wait = new WaitForEndOfFrame();
            while (_recording)
            {
                yield return wait;
                if (!_recording) break;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (tex == null) continue;
                _frame++;
                File.WriteAllBytes(Path.Combine(_dir, _frame.ToString("000000") + ".jpg"), tex.EncodeToJPG(JpgQuality));
                Destroy(tex);
                _times.Append((Time.realtimeSinceStartup - _start).ToString("0.0000", CultureInfo.InvariantCulture)).Append('\n');
            }
        }

        void OnDestroy()
        {
            if (_recording) StopRecording();
            HouseBeacon.HideMarks = false;
        }
    }
}
#endif
