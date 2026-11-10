using System;
using System.Collections.Generic;
using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Counts falls and tells obstacles to repair.
    /// One fall repairs the obstacle that caused it; the seventh fall repairs everything,
    /// so the eighth attempt is the guaranteed "lucky" one.
    /// </summary>
    public class GameState : MonoBehaviour
    {
        public const int LuckyFalls = 7;

        public static GameState Instance { get; private set; }
        public int Falls { get; private set; }
        public event Action<int> FallsChanged;

        readonly List<RepairableObstacle> obstacles = new List<RepairableObstacle>();

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            obstacles.Clear();
            obstacles.AddRange(FindObjectsByType<RepairableObstacle>(FindObjectsSortMode.None));
            FallsChanged?.Invoke(Falls);
        }

        /// <param name="cause">The obstacle whose gap the daruma fell through (null for a generic fall).</param>
        public void RegisterFall(RepairableObstacle cause)
        {
            Falls++;
            if (cause != null) cause.Repair();
            if (Falls >= LuckyFalls)
            {
                foreach (var o in obstacles) o.Repair();
            }
            FallsChanged?.Invoke(Falls);
        }
    }
}
