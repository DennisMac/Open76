using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.System
{
    public static class BookmarkStore
    {
        public static string Folder
        {
            get { return Application.persistentDataPath + "/Open76/Bookmarks"; }
        }

        public static List<BookmarkData> List()
        {
            List<BookmarkData> bookmarks = new List<BookmarkData>();
            string folder = Folder;
            if (!global::System.IO.Directory.Exists(folder))
            {
                return bookmarks;
            }

            string[] files = global::System.IO.Directory.GetFiles(folder, "*.json");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; ++i)
            {
                try
                {
                    string json = global::System.IO.File.ReadAllText(files[i]);
                    BookmarkData data = JsonUtility.FromJson<BookmarkData>(json);
                    if (data != null && !string.IsNullOrEmpty(data.resumeMission))
                    {
                        bookmarks.Add(data);
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Could not read bookmark " + files[i] + ": " + exception.Message);
                }
            }

            return bookmarks;
        }

        public static bool Save(BookmarkData data)
        {
            if (data == null || string.IsNullOrEmpty(data.resumeMission))
            {
                return false;
            }

            try
            {
                global::System.IO.Directory.CreateDirectory(Folder);
                if (string.IsNullOrEmpty(data.name))
                {
                    data.name = "Bookmark";
                }

                string file = Folder + "/" + SafeName(data.name) + ".json";
                global::System.IO.File.WriteAllText(file, JsonUtility.ToJson(data, true));
                Debug.Log("Saved bookmark " + data.name + " for " + data.resumeMission + ".");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not save bookmark: " + exception.Message);
                return false;
            }
        }

        private static string SafeName(string name)
        {
            char[] chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; ++i)
            {
                char c = chars[i];
                if (!char.IsLetterOrDigit(c) && c != '-' && c != '_')
                {
                    chars[i] = '_';
                }
            }

            string safe = new string(chars).Trim('_');
            return string.IsNullOrEmpty(safe) ? "bookmark" : safe;
        }
    }
}
