using System;
using GameMod.Core;
using Overload;
using UnityEngine;

namespace GameMod
{
    internal static class TickInput
    {
        static readonly CCInput[] tickButtons =
        {
            CCInput.FIRE_WEAPON, CCInput.FIRE_MISSILE, CCInput.SLIDE_MODIFIER, CCInput.USE_BOOST,
            CCInput.ROLL_LEFT_90, CCInput.ROLL_RIGHT_90, CCInput.FIRE_FLARE, CCInput.TOGGLE_HEADLIGHT
        };

        static readonly bool[] pressedSinceTick = new bool[ControlsExt.MAX_ARRAY_SIZE];
        static readonly int[] tickCounts = new int[ControlsExt.MAX_ARRAY_SIZE];
        static int frameReadBeforeTick = -1;

        static readonly Action<Rewired.InputManager_Base> pollJoysticks =
            EngineAccess.Method<Action<Rewired.InputManager_Base>>(typeof(Rewired.InputManager_Base), "Update");
        static Rewired.InputManager_Base joystickManager;

        static bool ShipHasControls
        {
            get
            {
                return GameManager.m_game_state == GameManager.GameState.GAMEPLAY
                    && GameplayManager.m_gameplay_state == GameplayState.PLAYING;
            }
        }

        internal static void ReadBeforeTick()
        {
            if (!ShouldReadThisFrame() || !ShipHasControls || GameplayManager.IsDedicatedServer()
                || MPInstareap.IsActive || MPObserver.Enabled)
                return;

            if (joystickManager != null)
                pollJoysticks(joystickManager);
            Controls.UpdateDevice();
            Controls.MouseAimCache();
            frameReadBeforeTick = Time.frameCount;
        }

        internal static bool ShouldReadThisFrame()
        {
            return Time.frameCount != frameReadBeforeTick;
        }

        internal static bool ShouldPollJoysticks(Rewired.InputManager_Base manager)
        {
            joystickManager = manager;
            return ShouldReadThisFrame();
        }

        internal static void RememberPresses()
        {
            if (!ShouldReadThisFrame() || !ShipHasControls)
                return;

            foreach (CCInput button in tickButtons)
            {
                if (Controls.JustPressed(button))
                    pressedSinceTick[(int)button] = true;
            }
        }

        internal static void AddRememberedPresses(ref int[] counts)
        {
            foreach (CCInput button in tickButtons)
            {
                int index = (int)button;
                if (pressedSinceTick[index] && counts[index] <= 0)
                {
                    if (counts != tickCounts)
                    {
                        Array.Copy(counts, tickCounts, tickCounts.Length);
                        counts = tickCounts;
                    }
                    counts[index] = 1;
                }
                pressedSinceTick[index] = false;
            }
        }

        internal static void ForgetPresses(Player player)
        {
            if (player.isLocalPlayer)
                Array.Clear(pressedSinceTick, 0, pressedSinceTick.Length);
        }
    }
}
