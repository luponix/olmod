using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Overload;
using UnityEngine;

namespace GameMod.Perf
{
    static class GcDeferral
    {
        public static bool Enabled = true;
        public static long BudgetBytes = 128L << 20;

        const long GcEnableOffset = 0x1a7b94;
        const long GcDisableOffset = 0x1a7bc0;
        const long DontGcSlotOffset = 0x4a9ed8;
        const long DontGcOffset = 0x4b7178;
        static readonly string GcEnableCode = "52488b3da4213000e8ef69e8ff85c07405e8473f0000488b0527233000488b3d88213000ff0858e90051e8ff";
        static readonly string GcDisableCode = "56488b3d78213000e8c369e8ff85c07405e81b3f0000488b05fb223000488b3d5c213000ff0059e9d450e8ff";

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate void BoehmCall();

        static BoehmCall gcEnable;
        static BoehmCall gcDisable;
        static IntPtr dontGc;
        static bool resolved;
        static string unavailableReason;

        static bool holding;
        static long heapAtHold;
        static long heapLastFrame;
        static int collectsWhileHolding;
        static int collectsAtDeath;
        static int collectsOverBudget;

        public static void Tick()
        {
            bool wantHold = Enabled && IsLocalShipInPlay();
            if (wantHold == holding)
            {
                if (holding)
                    CheckHeap();
                return;
            }
            if (wantHold)
                Hold();
            else
                Release();
        }

        public static void Collect()
        {
            bool wasHolding = holding;
            if (wasHolding)
                Release();
            GC.Collect();
            if (wasHolding)
                Hold();
        }

        public static void CollectAtLocalDeath()
        {
            collectsAtDeath++;
            Debug.Log("[GC] collect at death, heap " + (GC.GetTotalMemory(false) >> 20) + " MB");
            Release();
            GC.Collect();
        }

        static bool IsLocalShipInPlay()
        {
            if (GameplayManager.IsDedicatedServer() || !GameplayManager.IsMultiplayerActive || NetworkMatch.GetMatchState() != MatchState.PLAYING)
                return false;
            Player player = GameManager.m_local_player;
            if (player == null || player.m_spectator || player.c_player_ship == null)
                return false;
            return !player.c_player_ship.m_dying && !player.c_player_ship.m_dead;
        }

        static void Hold()
        {
            if (!Resolve())
                return;
            gcDisable();
            holding = true;
            heapAtHold = heapLastFrame = GC.GetTotalMemory(false);
        }

        static void Release()
        {
            if (!holding)
                return;
            gcEnable();
            holding = false;
        }

        static void CheckHeap()
        {
            long heap = GC.GetTotalMemory(false);
            if (heap < heapLastFrame)
            {
                collectsWhileHolding++;
                Debug.Log("[GC] collected while holding: " + (heapLastFrame >> 20) + " -> " + (heap >> 20) + " MB, GC_dont_gc " + Marshal.ReadInt32(dontGc));
            }
            heapLastFrame = heap;
            if (heap - heapAtHold < BudgetBytes)
                return;
            collectsOverBudget++;
            Debug.Log("[GC] heap grew " + ((heap - heapAtHold) >> 20) + " MB while alive, collecting");
            Collect();
        }

        static bool Resolve()
        {
            if (resolved)
                return gcEnable != null;
            resolved = true;
            IntPtr libmono = FindLibmonoBase();
            if (libmono == IntPtr.Zero)
                return false;
            if (!CodeMatches(libmono, GcEnableOffset, GcEnableCode) || !CodeMatches(libmono, GcDisableOffset, GcDisableCode)
                || Marshal.ReadIntPtr(At(libmono, DontGcSlotOffset)) != At(libmono, DontGcOffset))
            {
                unavailableReason = "libmono.so is not the build this was made for";
                Debug.Log("[GC] deferral off: " + unavailableReason);
                return false;
            }
            gcEnable = (BoehmCall)Marshal.GetDelegateForFunctionPointer(At(libmono, GcEnableOffset), typeof(BoehmCall));
            gcDisable = (BoehmCall)Marshal.GetDelegateForFunctionPointer(At(libmono, GcDisableOffset), typeof(BoehmCall));
            dontGc = At(libmono, DontGcOffset);
            return true;
        }

        static IntPtr FindLibmonoBase()
        {
            if (Application.platform != RuntimePlatform.LinuxPlayer || IntPtr.Size != 8)
            {
                unavailableReason = "only the 64-bit Linux runtime is known";
                return IntPtr.Zero;
            }
            foreach (string line in File.ReadAllLines("/proc/self/maps"))
            {
                string[] fields = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length < 6 || !fields[5].EndsWith("/libmono.so") || fields[2] != "00000000")
                    continue;
                return new IntPtr(long.Parse(fields[0].Substring(0, fields[0].IndexOf('-')), NumberStyles.HexNumber));
            }
            unavailableReason = "libmono.so is not mapped";
            return IntPtr.Zero;
        }

        static bool CodeMatches(IntPtr libmono, long offset, string expectedHex)
        {
            for (int i = 0; i < expectedHex.Length / 2; i++)
                if (Marshal.ReadByte(At(libmono, offset + i)) != byte.Parse(expectedHex.Substring(i * 2, 2), NumberStyles.HexNumber))
                    return false;
            return true;
        }

        static IntPtr At(IntPtr libmono, long offset)
        {
            return new IntPtr(libmono.ToInt64() + offset);
        }

        public static void CmdGcDefer()
        {
            if (uConsole.GetNumParameters() > 0)
            {
                Enabled = uConsole.GetInt() != 0;
                if (uConsole.GetNumParameters() > 1)
                    BudgetBytes = (long)Math.Max(16, uConsole.GetInt()) << 20;
            }
            Debug.Log("[GC] " + Status());
        }

        static string Status()
        {
            if (resolved && gcEnable == null)
                return "deferral unavailable: " + unavailableReason;
            return string.Format(CultureInfo.InvariantCulture,
                "deferral {0}, {1}, budget {2} MB, heap {3} MB ({4:+0;-0} since hold), collects at death {5}, over budget {6}, while holding {8}, GC_dont_gc {7}",
                Enabled ? "on" : "off", holding ? "holding" : "released", BudgetBytes >> 20, GC.GetTotalMemory(false) >> 20,
                holding ? (GC.GetTotalMemory(false) - heapAtHold) >> 20 : 0, collectsAtDeath, collectsOverBudget,
                dontGc == IntPtr.Zero ? "?" : Marshal.ReadInt32(dontGc).ToString(), collectsWhileHolding);
        }
    }
}
