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
