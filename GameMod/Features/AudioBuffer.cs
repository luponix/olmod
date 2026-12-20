using System;
using Overload;
using UnityEngine;

namespace GameMod
{
    public static class AudioBuffer
    {
        private const string SizeKey = "pyro_audio_buffer_choice";
        private const int EngineDefault = 0;
        private static readonly int[] Choices = { EngineDefault, 1024, 512, 256, 128, 64 };

        private static int choice = EngineDefault;
        private static int engineSize;

        public static void ApplyStoredSize()
        {
            if (GameplayManager.IsDedicatedServer())
                return;
            engineSize = AudioSettings.GetConfiguration().dspBufferSize;
            int stored = PlayerPrefs.GetInt(SizeKey, EngineDefault);
            choice = Array.IndexOf(Choices, stored) < 0 ? EngineDefault : stored;
            if (choice != EngineDefault && choice != engineSize)
                ResetAudioDevice();
        }

        public static void CycleSize(int direction)
        {
            choice = Choices[(Array.IndexOf(Choices, choice) + direction + Choices.Length) % Choices.Length];
            PlayerPrefs.SetInt(SizeKey, choice);
            PlayerPrefs.Save();
            ResetAudioDevice();
        }

        public static string SizeName()
        {
            return choice == EngineDefault ? string.Format(Loc.LS("DEFAULT ({0})"), engineSize) : choice.ToString();
        }

        public static bool ResetAudioDevice()
        {
            AudioConfiguration config = AudioSettings.GetConfiguration();
            config.dspBufferSize = choice == EngineDefault ? engineSize : choice;
            bool accepted = AudioSettings.Reset(config);

            int bufferLength, bufferCount;
            AudioSettings.GetDSPBufferSize(out bufferLength, out bufferCount);
            Debug.Log(string.Format("[AudioBuffer] asked for {0} samples, {1}: now {2} x {3} @ {4} Hz",
                config.dspBufferSize, accepted ? "accepted" : "refused", bufferLength, bufferCount, AudioSettings.outputSampleRate));

            if (GameManager.m_audio == null)
                return accepted;
            GameManager.m_audio.SFXVolume = MenuManager.opt_volume_sfx;
            GameManager.m_audio.MusicVolume = MenuManager.opt_volume_music;
            GameManager.m_audio.VoiceVolume = MenuManager.opt_volume_voice;
            GameManager.m_audio.AmbientVolume = MenuManager.opt_volume_ambient;
            if (MPAudioTaunts.AClient.initialized)
                MPAudioTaunts.AClient.Reload();
            MPInstareap.ReloadSoundEffects();
            return accepted;
        }
    }
}
