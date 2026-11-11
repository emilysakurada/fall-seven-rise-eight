using UnityEngine;

namespace FallSevenRiseEight
{
    /// <summary>
    /// An obstacle with two states. Each state is a child GameObject holding its own sprite and colliders,
    /// so a repair is a simple swap. Once repaired it stays repaired for the rest of the run.
    /// </summary>
    public class RepairableObstacle : MonoBehaviour
    {
        [SerializeField, Tooltip("Unique id for this obstacle, e.g. S01_Bridge. Used in logs and by the section tools.")]
        string repairId = "";
        [SerializeField] GameObject originalState;
        [SerializeField] GameObject repairedState;
        [SerializeField] GlowPulse repairGlow;

        public string RepairId => repairId;
        public bool IsRepaired { get; private set; }

        void Awake()
        {
            ApplyState();
        }

        public void Repair()
        {
            if (IsRepaired) return;
            IsRepaired = true;
            ApplyState();
            if (repairGlow != null) repairGlow.Play();
            Debug.Log("Fall Seven: repaired " + (string.IsNullOrEmpty(repairId) ? name : repairId));
        }

        void ApplyState()
        {
            if (originalState != null) originalState.SetActive(!IsRepaired);
            if (repairedState != null) repairedState.SetActive(IsRepaired);
        }

        /// <summary>Used by the scene builder to wire references.</summary>
        public void Configure(GameObject original, GameObject repaired, GlowPulse glow)
        {
            originalState = original;
            repairedState = repaired;
            repairGlow = glow;
        }

        /// <summary>Used by the section tools to assign the obstacle's id.</summary>
        public void SetRepairId(string id) => repairId = id;
    }
}
