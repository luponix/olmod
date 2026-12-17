using System.Collections.Generic;

namespace GameMod.Perf
{
    static class GatewayTasks
    {
        public static bool AnyPending(List<IEnumerator<bool>> tasks)
        {
            return tasks.Count > 0;
        }
    }
}
