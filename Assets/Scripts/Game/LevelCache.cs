using System.Collections.Generic;
using System.Threading.Tasks;
using CargoSort.Core;

namespace CargoSort.Game
{
    /// <summary>
    /// Builds levels on a background thread before they are needed. From about level 80 one level takes
    /// most of a second on a fast computer (12 layouts are solved and played by simulated players), which
    /// is several seconds on a phone. While the player is on level n, level n+1 is built in the background,
    /// so "Next" starts it at once; a retry reuses the level that is already built.
    /// Only used from the main thread; the level code (CargoSort.Core) has no shared state, and GameState
    /// copies the LevelData, so one built level can be played many times.
    /// </summary>
    public static class LevelCache
    {
        private static readonly Dictionary<int, Task<LevelData>> built = new Dictionary<int, Task<LevelData>>();

        /// <summary>Starts building level n (or today's challenge for n = 0) in the background, if not built yet.</summary>
        public static void Prepare(int n, int day = 0)
        {
            int key = Key(n, day);
            if (built.ContainsKey(key)) return;
            built[key] = n > 0
                ? Task.Run(() => LevelGenerator.Generate(n))
                : Task.Run(() => LevelGenerator.GenerateChallenge(day));
        }

        /// <summary>Level n (or today's challenge for n = 0). Waits only if it is still being built.</summary>
        public static LevelData Get(int n, int day = 0)
        {
            Prepare(n, day);
            int key = Key(n, day);
            LevelData data = null;
            try { data = built[key].Result; }
            catch (System.Exception e) { UnityEngine.Debug.LogWarning("[Levels] background build failed: " + e.Message); }
            if (data == null)
            {
                data = n > 0 ? LevelGenerator.Generate(n) : LevelGenerator.GenerateChallenge(day);
                built[key] = Task.FromResult(data);
            }
            Trim(key);
            return data;
        }

        // Challenges use negative keys so they never collide with level numbers.
        private static int Key(int n, int day) => n > 0 ? n : -1 - day;

        /// <summary>Keeps only the level being played, the one after it and any challenge.</summary>
        private static void Trim(int current)
        {
            if (current <= 0) return;
            var old = new List<int>();
            foreach (var k in built.Keys)
                if (k > 0 && k != current && k != current + 1 && built[k].IsCompleted) old.Add(k);
            foreach (var k in old) built.Remove(k);
        }
    }
}
