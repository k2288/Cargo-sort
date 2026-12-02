using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace CargoSort.Game
{
    /// <summary>
    /// Sends the same analytics events to our own server (RushOnline.ServerUrl, POST /v1/events), next to GameAnalytics.
    /// Events wait in a queue and go in batches every 30 seconds, when 40 are waiting, and when the app goes to the
    /// background. Events that could not be sent are kept (up to 300) and sent next time. The device id is a random id
    /// made on first start, not a phone id. The dashboard is at {server}/admin.
    /// </summary>
    public sealed class ServerAnalytics : MonoBehaviour
    {
        private const int BatchSize = 40, MaxQueue = 300;
        private const float Interval = 30f;
        private const string QueueKey = "an_queue";

        private static ServerAnalytics instance;
        private static readonly List<string> queue = new List<string>();
        private static bool loaded;
        private bool sending;
        private float nextSend;

        private static bool Enabled => RushOnline.Enabled && !Application.isEditor;

        private static string Device
        {
            get
            {
                string id = PlayerPrefs.GetString("an_device", "");
                if (id.Length < 16)
                {
                    id = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString("an_device", id);
                    PlayerPrefs.Save();
                }
                return id;
            }
        }

        private static string StoreName =>
#if CARGO_STORE_BAZAAR
            "bazaar";
#elif CARGO_STORE_MYKET
            "myket";
#else
            "googleplay";
#endif

        /// <summary>Queues one event. level: the level number (0 = daily challenge), or -1 when there is none.</summary>
        public static void Add(string name, int level, IDictionary<string, object> fields)
        {
            if (!Enabled) return;
            Load();
            var sb = new StringBuilder(96);
            sb.Append("{\"t\":").Append(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"n\":"); Str(sb, name);
            if (level >= 0) sb.Append(",\"l\":").Append(level.ToString(CultureInfo.InvariantCulture));
            if (fields != null && fields.Count > 0)
            {
                sb.Append(",\"d\":{");
                bool first = true;
                foreach (var kv in fields)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Str(sb, kv.Key);
                    sb.Append(':');
                    Value(sb, kv.Value);
                }
                sb.Append('}');
            }
            sb.Append('}');
            queue.Add(sb.ToString());
            if (queue.Count > MaxQueue) queue.RemoveRange(0, queue.Count - MaxQueue);
            Ensure();
            if (queue.Count >= BatchSize) instance.nextSend = 0;
        }

        /// <summary>"level_012" -> 12, "challenge" -> 0, anything else -> -1.</summary>
        public static int LevelNumber(object id)
        {
            var s = id as string;
            if (s == "challenge") return 0;
            if (s != null && s.StartsWith("level_", StringComparison.Ordinal) && int.TryParse(s.Substring(6), out int n)) return n;
            return -1;
        }

        private static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("ServerAnalytics");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ServerAnalytics>();
            instance.nextSend = Time.unscaledTime + 5f;
        }

        private void Update()
        {
            if (sending || queue.Count == 0 || Time.unscaledTime < nextSend) return;
            StartCoroutine(Send());
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Save();
            if (!sending && queue.Count > 0) StartCoroutine(Send());
        }

        private void OnApplicationQuit() => Save();

        private IEnumerator Send()
        {
            sending = true;
            nextSend = Time.unscaledTime + Interval;
            int count = Math.Min(queue.Count, BatchSize);
            var sb = new StringBuilder(count * 100 + 160);
            sb.Append("{\"device\":"); Str(sb, Device);
            sb.Append(",\"store\":"); Str(sb, StoreName);
            sb.Append(",\"version\":"); Str(sb, Application.version);
            sb.Append(",\"lang\":"); Str(sb, Progress.Language);
            sb.Append(",\"dev\":").Append(Debug.isDebugBuild ? "true" : "false");
            sb.Append(",\"events\":[");
            for (int i = 0; i < count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(queue[i]);
            }
            sb.Append("]}");

            using (var req = new UnityWebRequest(RushOnline.ServerUrl + "/v1/events", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(sb.ToString()));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 15;
                yield return req.SendWebRequest();
                long code = req.result == UnityWebRequest.Result.Success || req.result == UnityWebRequest.Result.ProtocolError ? req.responseCode : 0;
                // 200: sent. 400: the server will never take this batch, so drop it too. Anything else: try again later.
                if (code == 200 || code == 400) queue.RemoveRange(0, Math.Min(count, queue.Count));
                else nextSend = Time.unscaledTime + Interval * 2;
                if (code == 200 && queue.Count >= BatchSize) nextSend = Time.unscaledTime + 1f;
            }
            Save();
            sending = false;
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            string saved = PlayerPrefs.GetString(QueueKey, "");
            if (saved.Length == 0) return;
            foreach (var line in saved.Split('\n'))
                if (line.Length > 2) queue.Add(line);
        }

        private static void Save()
        {
            PlayerPrefs.SetString(QueueKey, string.Join("\n", queue));
            PlayerPrefs.Save();
        }

        private static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        private static void Value(StringBuilder sb, object v)
        {
            if (v == null) sb.Append("null");
            else if (v is bool) sb.Append((bool)v ? "true" : "false");
            else if (v is int) sb.Append(((int)v).ToString(CultureInfo.InvariantCulture));
            else if (v is long) sb.Append(((long)v).ToString(CultureInfo.InvariantCulture));
            else if (v is float || v is double)
            {
                double d = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "0" : d.ToString("0.###", CultureInfo.InvariantCulture));
            }
            else Str(sb, Convert.ToString(v, CultureInfo.InvariantCulture));
        }
    }
}
