using System;
using System.Collections;
using System.Globalization;
using System.IO;
using SortPuzzle.Core;
using SortPuzzle.Core.Serialization;
using UnityEngine;
using UnityEngine.Networking;

namespace SortPuzzle.Runtime
{
    /// <summary>
    /// Loads StreamingAssets/levels.json. UnityWebRequest works on every platform,
    /// including WebGL (served over http) and Android (inside the apk).
    /// </summary>
    public static class LevelPackLoader
    {
        public const string FileName = "levels.json";

        public static IEnumerator Load(Action<LevelPack> onLoaded, Action<string> onFailed)
        {
            string uri = ToUri(Path.Combine(Application.streamingAssetsPath, FileName));
            using (UnityWebRequest request = UnityWebRequest.Get(uri))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    onFailed("Could not load " + FileName + ": " + request.error);
                    yield break;
                }

                LevelPack pack;
                try
                {
                    pack = Parse(request.downloadHandler.text);
                }
                catch (Exception e)
                {
                    onFailed("Invalid level pack: " + e.Message);
                    yield break;
                }
                onLoaded(pack);
            }
        }

        public static LevelPack Parse(string json)
        {
            var data = JsonUtility.FromJson<LevelPackData>(json.TrimStart('﻿'));
            return LevelPackMapper.ToDomain(data);
        }

        private static string ToUri(string path) =>
            path.Contains("://") ? path : new Uri(path).AbsoluteUri;
    }

    /// <summary>Best stars per level, stored in PlayerPrefs. Keys include the seed so a regenerated pack starts fresh.</summary>
    public sealed class ProgressStore
    {
        private static string Key(Level level) =>
            "sortlab.stars." + level.Id.ToString(CultureInfo.InvariantCulture) + "." +
            level.Seed.ToString(CultureInfo.InvariantCulture);

        public int GetBestStars(Level level) => PlayerPrefs.GetInt(Key(level), 0);

        /// <summary>Stores the result if it beats the best; returns true for a new best.</summary>
        public bool TryRecord(Level level, int stars)
        {
            if (stars <= GetBestStars(level)) return false;
            PlayerPrefs.SetInt(Key(level), stars);
            PlayerPrefs.Save(); // required on WebGL
            return true;
        }
    }
}
