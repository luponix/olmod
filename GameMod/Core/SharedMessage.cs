using UnityEngine.Networking;

namespace GameMod.Core
{
    class SharedMessage
    {
        readonly NetworkWriter writer = new NetworkWriter();
        bool isWritten;

        public bool NeedsWrite
        {
            get { return !isWritten || ServerCleanup.SerializePerClient; }
        }

        public void Reset()
        {
            isWritten = false;
        }

        public void Write(short msgType, MessageBase message)
        {
            writer.StartMessage(msgType);
            message.Serialize(writer);
            writer.FinishMessage();
            isWritten = true;
        }

        public void Send(NetworkConnection conn, int channel)
        {
            conn.SendWriter(writer, channel);
        }
    }
}
