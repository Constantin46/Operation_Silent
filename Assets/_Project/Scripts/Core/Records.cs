using System;
using UnityEngine;

namespace Silencio
{
    [Serializable]
    public sealed class Records
    {
        public int starts, victories, spotted, expired, bestScore, medals;
        public float[] times = new float[5];
        public int[] scores = new int[5];

        public static bool Testing { get; set; }
        static string Key(int id) => (Testing ? "test." : "") + "mission.v1." + id;
        public static Records Load(int id)
        {
            string json = PlayerPrefs.GetString(Key(id), "");
            return json.Length > 0 ? JsonUtility.FromJson<Records>(json) : new Records();
        }

        public void Save(int id)
        {
            PlayerPrefs.SetString(Key(id), JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public int Register(Attempt run, int reference)
        {
            if (!run.Won)
            {
                if (run.Timeout) expired++; else spotted++;
                return 0;
            }
            victories++;
            bool fast = run.Elapsed <= 120;
            bool clean = !run.Suspected;
            medals |= (fast ? 1 : 0) | (clean ? 2 : 0) | (fast && clean ? 4 : 0);
            int points = 1000 + (int)Math.Max(0, reference-run.Elapsed)*10 + (clean ? 500 : 0);
            bestScore = Math.Max(bestScore, points);
            int index = 0;
            while (index < 5 && times[index] > 0 &&
                  (times[index] < run.Elapsed || times[index] == run.Elapsed && scores[index] >= points))
                index++;
            if (index < 5)
            {
                for (int j=4; j>index; j--)
                {
                    times[j] = times[j-1];
                    scores[j] = scores[j-1];
                }
                times[index] = run.Elapsed;
                scores[index] = points;
            }
            return points;
        }

        public static string Clock(float seconds)
        {
            int hundredths = (int)Math.Round(seconds*100);
            return (hundredths/6000).ToString("00") + ":" + (hundredths/100%60).ToString("00") +
                "," + (hundredths%100).ToString("00");
        }
    }
}
