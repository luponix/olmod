using System.Diagnostics;
using Overload;
using UnityEngine;
using UnityEngine.Networking;

namespace GameMod
{
    static class ServerCpuLoad
    {
        public const string CLIENT_TWEAK = "server_load";
        const float STALE_SECONDS = 3f;

        public enum ShowMode { OFF, HIGH_LOAD, ON }
        public const int HIGH_LOAD_PERCENT = 90;
        static readonly string[] showModeNames = { "OFF", "ABOVE 90%", "ON" };

        public static ShowMode Show = ShowMode.HIGH_LOAD;

        public static string ShowModeName
        {
            get { return Loc.LS(showModeNames[(int)Show]); }
        }

        public static void CycleShowMode(int direction)
        {
            Show = (ShowMode)(((int)Show + direction + showModeNames.Length) % showModeNames.Length);
        }
        public static int Percent { get; private set; }
        static float receivedTime = float.NegativeInfinity;

        static GameObject probes;
        static int markedFrame = -1;
        static long frameStart;
        static long windowStart;
        static long busyTicks;

        public static bool HasRecentValue
        {
            get { return Time.unscaledTime - receivedTime < STALE_SECONDS; }
        }

        public static void StartMeasuring()
        {
            if (probes != null || !GameplayManager.IsDedicatedServer()) {
                return;
            }
            windowStart = Stopwatch.GetTimestamp();
            probes = new GameObject("ServerCpuLoad");
            Object.DontDestroyOnLoad(probes);
            probes.AddComponent<ServerCpuLoadFirstProbe>();
            probes.AddComponent<ServerCpuLoadLastProbe>();
        }

        public static void MarkFrameStart()
        {
            if (markedFrame == Time.frameCount) {
                return;
            }
            markedFrame = Time.frameCount;
            frameStart = Stopwatch.GetTimestamp();
        }

        public static void EndFrame()
        {
            if (markedFrame != Time.frameCount) {
                return;
            }
            long now = Stopwatch.GetTimestamp();
            busyTicks += now - frameStart;
            long elapsed = now - windowStart;
            if (elapsed < Stopwatch.Frequency) {
                return;
            }
            Percent = Mathf.RoundToInt(busyTicks * 100f / elapsed);
            busyTicks = 0;
            windowStart = now;
            SendToSupportingClients();
        }

        static void SendToSupportingClients()
        {
            var message = new ServerCpuLoadMessage { percent = Percent };
            foreach (NetworkConnection connection in NetworkServer.connections) {
                if (connection != null && MPTweaks.ClientHasTweak(connection.connectionId, CLIENT_TWEAK)) {
                    connection.Send(MessageTypes.MsgServerCpuLoad, message);
                }
            }
        }

        public static void RegisterClientHandler()
        {
            Client.GetClient()?.RegisterHandler(MessageTypes.MsgServerCpuLoad, OnServerCpuLoad);
        }

        static void OnServerCpuLoad(NetworkMessage rawMessage)
        {
            Percent = rawMessage.ReadMessage<ServerCpuLoadMessage>().percent;
            receivedTime = Time.unscaledTime;
        }
    }

    class ServerCpuLoadMessage : MessageBase
    {
        public int percent;

        public override void Serialize(NetworkWriter writer)
        {
            writer.WritePackedUInt32((uint)percent);
        }

        public override void Deserialize(NetworkReader reader)
        {
            percent = (int)reader.ReadPackedUInt32();
        }
    }

    [DefaultExecutionOrder(-32000)]
    class ServerCpuLoadFirstProbe : MonoBehaviour
    {
        void FixedUpdate()
        {
            ServerCpuLoad.MarkFrameStart();
        }

        void Update()
        {
            ServerCpuLoad.MarkFrameStart();
        }
    }

    [DefaultExecutionOrder(32000)]
    class ServerCpuLoadLastProbe : MonoBehaviour
    {
        void LateUpdate()
        {
            ServerCpuLoad.EndFrame();
        }
    }
}
