using System;
using System.Collections.Generic;
using GameMod.Core;
using Overload;
using Smooth;
using UnityEngine;

namespace GameMod.Overrides
{
    static partial class ItemOverride
    {
        const float LIFETIME_SECONDS = 120f;
        const float FADE_SECONDS = 1f / 3f;

        static readonly Func<Item, float> getUpdateRadiusTimer = EngineAccess.Getter<Item, float>("m_update_radius_timer");
        static readonly Action<Item, float> setUpdateRadiusTimer = EngineAccess.Setter<Item, float>("m_update_radius_timer");
        static readonly Func<Item, float> getLifetime = EngineAccess.Getter<Item, float>("m_lifetime");
        static readonly Action<Item, float> setLifetime = EngineAccess.Setter<Item, float>("m_lifetime");
        static readonly Func<Item, bool> isColliding = EngineAccess.Getter<Item, bool>("is_colliding");
        static readonly Func<Item, Vector3> getStartScale = EngineAccess.Getter<Item, Vector3>("m_start_scale");
        static readonly Func<Item, float> maybeDespawnPowerup = EngineAccess.Method<Func<Item, float>>(typeof(Item), "MaybeDespawnPowerup");

        static readonly Dictionary<Item, SmoothSync> restingItems = new Dictionary<Item, SmoothSync>();

        public static void UpdateDynamicOnServer(Item item)
        {
            bool isSleeping = item.c_rigidbody.IsSleeping();
            if (isSleeping != restingItems.ContainsKey(item))
            {
                if (isSleeping)
                {
                    StopSyncAfterLastState(item);
                }
                else
                {
                    ResumeSync(item);
                }
            }
            if (!item.m_active)
            {
                return;
            }
            if (item.m_rotate_speed != 0f && !isSleeping)
            {
                setUpdateRadiusTimer(item, getUpdateRadiusTimer(item) - RUtility.FRAMETIME_GAME);
                if (getUpdateRadiusTimer(item) <= 0f)
                {
                    setUpdateRadiusTimer(item, 0.15f);
                    SettleBody(item);
                }
            }
            float lifetimeScale = maybeDespawnPowerup(item);
            if (!(lifetimeScale > 0f))
            {
                return;
            }
            bool wasFading = getLifetime(item) > LIFETIME_SECONDS * lifetimeScale;
            setLifetime(item, getLifetime(item) + RUtility.FRAMETIME_GAME);
            if (getLifetime(item) > LIFETIME_SECONDS * lifetimeScale)
            {
                if (!wasFading)
                {
                    SFXCueManager.PlayCuePos(SFXCue.hud_notify_despawn, item.c_go.transform.position, 0.7f);
                }
                item.c_transform.localScale = Mathfx.Sinerp(0f, 1f, (LIFETIME_SECONDS * lifetimeScale + FADE_SECONDS - getLifetime(item)) * 3f) * getStartScale(item);
                if (getLifetime(item) >= LIFETIME_SECONDS * lifetimeScale + FADE_SECONDS)
                {
                    RobotManager.RemoveItemFromList(item);
                    UnityEngine.Object.Destroy(item.c_go);
                }
            }
        }

        static void SettleBody(Item item)
        {
            Quaternion rotation = item.transform.rotation;
            if (Mathf.Abs(rotation.x) + Mathf.Abs(rotation.z) > 0.001f)
            {
                item.transform.rotation = Quaternion.identity;
            }
            float speedSquared = item.c_rigidbody.velocity.sqrMagnitude;
            if (!isColliding(item) || speedSquared >= 0.0001f)
            {
                return;
            }
            if (speedSquared > 0f)
            {
                item.c_rigidbody.velocity = Vector3.zero;
            }
            if (item.c_rigidbody.angularVelocity.sqrMagnitude > 0f)
            {
                item.c_rigidbody.angularVelocity = Vector3.zero;
            }
        }

        static void StopSyncAfterLastState(Item item)
        {
            SmoothSync sync = item.GetComponent<SmoothSync>();
            if (sync == null || item.c_rigidbody.isKinematic || sync.shouldSendPosition() || sync.shouldSendVelocity())
            {
                return;
            }
            sync.enabled = false;
            restingItems.Add(item, sync);
        }

        static void ResumeSync(Item item)
        {
            restingItems[item].enabled = true;
            restingItems.Remove(item);
        }

        public static void ResumeAllSyncs()
        {
            foreach (SmoothSync sync in restingItems.Values)
            {
                if (sync != null)
                {
                    sync.enabled = true;
                }
            }
            restingItems.Clear();
        }

        public static void ForgetItem(Item item)
        {
            restingItems.Remove(item);
        }

        public static void SetUpright(Item item)
        {
            if (item.m_rotate_speed != 0f)
            {
                item.transform.rotation = Quaternion.identity;
            }
        }
    }
}
