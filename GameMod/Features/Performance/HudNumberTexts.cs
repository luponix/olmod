namespace GameMod.Perf
{
    static class HudNumberTexts
    {
        static readonly string[] fpsTexts = new string[2048];
        static readonly string[] pingTexts = new string[2048];

        public static string Fps(int fps)
        {
            return Cached(fpsTexts, fps, "FPS: ", "");
        }

        public static string Ping(int milliseconds)
        {
            return Cached(pingTexts, milliseconds, "", " ms");
        }

        static string Cached(string[] texts, int value, string prefix, string suffix)
        {
            if (value < 0 || value >= texts.Length)
                return prefix + value + suffix;
            return texts[value] ?? (texts[value] = prefix + value + suffix);
        }
    }
}
