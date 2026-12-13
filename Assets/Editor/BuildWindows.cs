using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Majungbul.EditorTools
{
    /// <summary>
    /// 메뉴 Majungbul ▸ Build Windows: 제출·테스트용 Windows 실행 파일을 Build/Windows/Majungbul.exe로 만든다.
    /// 씬은 House 하나만 넣는다(측면 프로토타입 Mukaebi는 넣지 않는다). 결과(성공 여부·크기·걸린 시간)를
    /// Build/Windows/build-report.txt에 남긴다(수업 15주차 G01 독립 실행, G08 제출 리허설의 근거).
    /// </summary>
    public static class BuildWindows
    {
        const string ScenePath = "Assets/Scenes/House.unity";
        const string OutDir = "Build/Windows";
        const string ExeName = "Majungbul.exe";

        [MenuItem("Majungbul/Build Windows")]
        public static void Build() => Run(false);

        /// <summary>빌드한 뒤 바로 실행한다(편집기 밖 실행 확인용).</summary>
        [MenuItem("Majungbul/Build and Run Windows")]
        public static void BuildAndRun() => Run(true);

        static void Run(bool autoRun)
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Windows 빌드", ScenePath + " 이 없습니다. 먼저 Majungbul ▸ Build House Prototype을 실행하세요.", "확인");
                return;
            }
            Directory.CreateDirectory(OutDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(OutDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = autoRun ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string text =
                "result: " + s.result + "\n" +
                "output: " + s.outputPath + "\n" +
                "size_bytes: " + s.totalSize + "\n" +
                "errors: " + s.totalErrors + "\n" +
                "warnings: " + s.totalWarnings + "\n" +
                "seconds: " + s.totalTime.TotalSeconds.ToString("0.0") + "\n" +
                "built_at: " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" +
                "unity: " + Application.unityVersion + "\n";
            File.WriteAllText(Path.Combine(OutDir, "build-report.txt"), text);
            Debug.Log("[BuildWindows]\n" + text);
        }
    }
}
