using UnityEngine.SceneManagement;

namespace CheonMyeong
{
    /// <summary>
    /// 씬 넘기기: Loading 씬을 거쳐 다음 씬으로 간다. (타이틀 → 로비, 로비 출격 → 로딩 → 게임)
    /// </summary>
    public static class SceneFlow
    {
        public const string Title = "Title";
        public const string Loading = "Loading";
        public const string Lobby = "Lobby";
        public const string Game = "Game";

        /// <summary>Loading 씬이 다음에 열 씬</summary>
        public static string Next { get; private set; } = Lobby;
        /// <summary>출격할 때 고른 맵</summary>
        public static string SelectedMap { get; set; } = "dalbam";
        /// <summary>출격할 때 고른 난이도 (true = 하드). 앱을 끄면 이지로.</summary>
        public static bool HardMode { get; set; }

        /// <summary>클리어 · 최초 보상 기록에 쓰는 이름: 이지 = 맵 id, 하드 = 「맵 id:hard」</summary>
        public static string ClearKey(string mapId, bool hard) => hard ? mapId + ":hard" : mapId;

        /// <summary>
        /// 로딩 화면을 거쳐 게임에 들어올 때 true: 게임은 멈춘 채 준비만 하고, 로딩 화면이 사라질 때(GameManager.BeginRun) 시작한다.
        /// </summary>
        public static bool HoldGameStart { get; set; }

        public static void GoVia(string scene)
        {
            Next = scene;
            SceneManager.LoadScene(Loading);
        }

        public static void GoDirect(string scene)
        {
            SceneManager.LoadScene(scene);
        }
    }
}
