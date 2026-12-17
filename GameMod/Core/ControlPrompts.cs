using System.Collections.Generic;
using Overload;
using UnityEngine;

namespace GameMod
{
    static class ControlPrompts
    {
        struct Prompt
        {
            public string action;
            public string text;
            public float refreshTime;
        }

        static readonly Dictionary<int, Prompt> prompts = new Dictionary<int, Prompt>();

        public static string For(CCInput input, string action)
        {
            Prompt prompt;
            if (!prompts.TryGetValue((int)input, out prompt) || prompt.action != action || Time.unscaledTime >= prompt.refreshTime)
            {
                prompt = new Prompt
                {
                    action = action,
                    text = ScriptTutorialMessage.ControlString(input) + " - " + action,
                    refreshTime = Time.unscaledTime + 0.5f
                };
                prompts[(int)input] = prompt;
            }
            return prompt.text;
        }
    }
}
