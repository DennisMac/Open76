using System;

namespace Assets.Scripts.System
{
    public static class TripCampaign
    {
        private static readonly string[] Missions =
        {
            "t01.msn",
            "t02.msn",
            "t03.msn",
            "t04.msn",
            "t05.msn",
            "t06.msn",
            "t07.msn",
            "t08.msn",
            "t09.msn",
            "t10.msn",
            "t11.msn",
            "t12.msn",
            "t13.msn",
            "t14.msn",
            "t15.msn",
            "t16.msn",
            "t17.msn"
        };

        public static bool IsTripMission(string missionFile)
        {
            return IndexOf(missionFile) >= 0;
        }

        public static bool IsTrainingMission(string missionFile)
        {
            return string.Equals(Normalize(missionFile), "a01.msn", StringComparison.Ordinal);
        }

        public static bool UsesMissionShell(string missionFile)
        {
            return IsTripMission(missionFile) || IsTrainingMission(missionFile);
        }

        public static string NextMission(string missionFile)
        {
            int index = IndexOf(missionFile);
            if (index < 0 || index + 1 >= Missions.Length)
            {
                return null;
            }

            return Missions[index + 1];
        }

        private static int IndexOf(string missionFile)
        {
            string normalized = Normalize(missionFile);
            for (int i = 0; i < Missions.Length; i++)
            {
                if (Missions[i] == normalized)
                {
                    return i;
                }
            }

            return -1;
        }

        private static string Normalize(string missionFile)
        {
            if (string.IsNullOrEmpty(missionFile))
            {
                return string.Empty;
            }

            string name = missionFile.Replace('\\', '/');
            int slash = name.LastIndexOf('/');
            if (slash >= 0)
            {
                name = name.Substring(slash + 1);
            }

            return name.ToLowerInvariant();
        }
    }
}
