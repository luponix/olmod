using System.Collections;
using Overload;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Networking.NetworkSystem;

namespace GameMod
{
    // Only the server knows when the time of a dropped item is over, so it tells the clients to play the sound and shrink the item.
    static class ItemDespawn
    {
        public const string CLIENT_TWEAK = "itemdespawn";
        public const float FADE_SECONDS = 1f / 3f;

        public static void NotifyClients(Item item)
        {
            var message = new IntegerMessage((int)item.netId.Value);
            foreach (NetworkConnection connection in NetworkServer.connections)
            {
                if (connection != null && MPTweaks.ClientHasTweak(connection.connectionId, CLIENT_TWEAK))
                {
                    connection.Send(MessageTypes.MsgItemDespawn, message);
                }
            }
        }

        public static void RegisterClientHandler()
        {
            Client.GetClient()?.RegisterHandler(MessageTypes.MsgItemDespawn, OnItemDespawn);
        }

        static void OnItemDespawn(NetworkMessage rawMessage)
        {
            GameObject itemObject = ClientScene.FindLocalObject(new NetworkInstanceId((uint)rawMessage.ReadMessage<IntegerMessage>().value));
            if (itemObject == null || !itemObject.activeSelf) // inactive: the local player just picked it up
            {
                return;
            }
            SFXCueManager.PlayCuePos(SFXCue.hud_notify_despawn, itemObject.transform.position, 0.7f);
            Item item = itemObject.GetComponent<Item>();
            item.StartCoroutine(Shrink(item.c_transform));
        }

        static IEnumerator Shrink(Transform transform)
        {
            Vector3 startScale = transform.localScale;
            for (float secondsLeft = FADE_SECONDS; secondsLeft > 0f; secondsLeft -= RUtility.FRAMETIME_GAME)
            {
                transform.localScale = Mathfx.Sinerp(0f, 1f, secondsLeft / FADE_SECONDS) * startScale;
                yield return null;
            }
            transform.localScale = Vector3.zero;
        }
    }
}
