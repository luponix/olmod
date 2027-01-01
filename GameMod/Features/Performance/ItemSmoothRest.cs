using System;
using System.Collections.Generic;
using Smooth;
using UnityEngine;

namespace GameMod.Perf
{
    static class ItemSmoothRest
    {
        const float REST_DISTANCE = 0.005f;
        const float WAKE_DISTANCE = 0.02f;

        static readonly List<SmoothSync> resting = new List<SmoothSync>();
        static readonly Predicate<SmoothSync> isDestroyed = sync => sync == null;

        public static void RestWhenSettled(SmoothSync sync)
        {
            if (sync.hasAuthority || sync.stateCount == 0 || sync.rb == null || sync.GetComponent<Item>() == null)
                return;
            if (DistanceSquared(sync, sync.stateBuffer[0]) > REST_DISTANCE * REST_DISTANCE)
                return;
            sync.rb.velocity = Vector3.zero;
            sync.rb.angularVelocity = Vector3.zero;
            sync.rb.Sleep();
            sync.enabled = false;
            resting.RemoveAll(isDestroyed);
            resting.Add(sync);
        }

        public static void WakeWhenMoved(SmoothSync sync, State state)
        {
            if (sync.enabled || DistanceSquared(sync, state) < WAKE_DISTANCE * WAKE_DISTANCE || !resting.Remove(sync))
                return;
            sync.enabled = true;
        }

        static float DistanceSquared(SmoothSync sync, State state)
        {
            return (sync.realObjectToSync.transform.position - state.position).sqrMagnitude;
        }
    }
}
