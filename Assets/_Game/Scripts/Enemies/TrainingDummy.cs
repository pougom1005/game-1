using UnityEngine;

namespace DarkFantasy
{
    public sealed class TrainingDummy : CombatFeedback
    {
        [ContextMenu("Reset Health")]
        public void ResetHealth()
        {
            if (!Application.isPlaying) return;
            ResetDisplay();
            health.RestoreFull();
        }
    }
}
