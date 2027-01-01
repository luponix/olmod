using HarmonyLib;
using Overload;
using UnityEngine;
using GameMod.Perf;

namespace GameMod.Hooks
{
    [HarmonyPatch(typeof(ParticleElement), "SetLifetime")]
    class ParticleElement_SetLifetime
    {
        static void Postfix(ParticleElement __instance, ParticleSystem[] ___c_ps, GameObject ___c_go, ref float ___m_timer)
        {
            ParticleLifetime.TrimTimer(__instance, ___c_ps, ___c_go, ref ___m_timer);
        }
    }

    [HarmonyPatch(typeof(ParticleElement), "Play")]
    class ParticleElement_Play
    {
        static bool Prefix(bool exp_ignore, GameObject ___c_go, ParticleSystem[] ___c_ps, Explosion ___c_exp, ExplosionLite ___c_exp_lite, Robot ___c_robot, ref bool ___m_alive)
        {
            return ServerCleanup.PlayParticleElement(exp_ignore, ___c_go, ___c_ps, ___c_exp, ___c_exp_lite, ___c_robot, ref ___m_alive);
        }
    }

    [HarmonyPatch(typeof(ParticleElement), "EmitAllParticles")]
    class ParticleElement_EmitAllParticles
    {
        static bool Prefix()
        {
            return !GameplayManager.IsDedicatedServer();
        }
    }

    [HarmonyPatch(typeof(ParticleElement), "EmitBaseParticles")]
    class ParticleElement_EmitBaseParticles
    {
        static bool Prefix()
        {
            return !GameplayManager.IsDedicatedServer();
        }
    }
}
