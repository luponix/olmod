using System;
using System.Collections;
using GameMod.Core;
using HarmonyLib;
using Overload;
using UnityEngine;

namespace GameMod
{
    class MPPickupCheck
    {
        public static bool PickupCheck = true;

        internal static bool ForceItemReachable(ref bool __result)
        {
            //Debug.Log("ItemIsReachable " + (Overload.NetworkManager.IsServer() ? "server" : "conn " + NetworkMatch.m_my_lobby_id) + " PickupCheck=" + MPPickupCheck.PickupCheck);
            if (GameplayManager.IsMultiplayerActive && !MPPickupCheck.PickupCheck)
            {
                __result = true;
                return false;
            }
            return true;
        }

        static readonly Action<Item, bool> setFakePickedUp = EngineAccess.Setter<Item, bool>("m_fake_picked_up");

        // The client hides an item before the server decides about the pickup, and the server sends no refusal.
        internal static void ShowAgainIfRefused(Item item)
        {
            if (!item.c_go.activeSelf)
                GameManager.m_gm.StartCoroutine(ShowAgain(item));
        }

        static IEnumerator ShowAgain(Item item)
        {
            yield return new WaitForSecondsRealtime(1.5f); // the server destroys a picked up item much sooner, also at 300 ms ping
            if (item == null)
                yield break;
            setFakePickedUp(item, false);
            item.c_go.SetActive(true);
        }
    }
}
