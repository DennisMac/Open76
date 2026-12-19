using System.IO;
using UnityEngine;

namespace Assets.Scripts
{
    public class Game
    {
        private static Game _instance;

        public static Game Instance
        {
            get { return _instance ?? (_instance = new Game()); }
        }

        public string LevelName { get; set; }
        public string GamePath { get; set; }
        public bool IntroPlayed { get; set; }

        private static readonly string[] CandidateGamePaths =
        {
            @"E:\GOG Galaxy\Games\Interstate 76",
            @"C:\GOG Games\Interstate 76",
            @"C:\Program Files (x86)\GOG Galaxy\Games\Interstate 76",
            @"C:\Program Files\GOG Galaxy\Games\Interstate 76",
            @"C:\Program Files (x86)\Steam\steamapps\common\Interstate 76",
            @"E:\SteamLibrary\steamapps\common\Interstate 76",
            @"E:\I76",
            @"C:\I76"
        };

        private Game()
        {
#if !UNITY_EDITOR
            string gameExeDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
            GamePath = ResolveGamePath(gameExeDir);
            if (!IsValidGamePath(GamePath))
            {
                Debug.LogError("Game path not found.");
            }
#endif
        }

        public static bool IsValidGamePath(string path)
        {
            return !string.IsNullOrEmpty(path) && File.Exists(Path.Combine(path, "DATABASE.MW2"));
        }

        public static string ResolveGamePath(string configuredPath)
        {
            if (IsValidGamePath(configuredPath))
            {
                return configuredPath;
            }

            foreach (string candidate in CandidateGamePaths)
            {
                if (IsValidGamePath(candidate))
                {
                    return candidate;
                }
            }

            return configuredPath;
        }
    }
}
