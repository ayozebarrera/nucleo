using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Tuning of the village actors of the told prologue (design/narrativa/prologo-escena.md; rooms in
    /// tools/design/salas_pueblo.py). Loaded from Assets/Nucleo/Data/prologo.json; every field has a default so a missing
    /// or partial file still plays. The shots themselves are in prologo-escena.json (<see cref="StoryScript"/>).
    /// </summary>
    [Serializable]
    public sealed class PrologueConfig
    {
        /// <summary>Guard tuning (metres, seconds).</summary>
        [Serializable]
        public sealed class GuardTuning
        {
            /// <summary>Walking speed (m/s).</summary>
            public float walkSpeed = 1.25f;
            /// <summary>Guard height (m).</summary>
            public float height = 1.8f;
            /// <summary>Footstep clip, its volume and the metres walked between two steps (mezcla.md section 4).</summary>
            public string stepSound = "guard_step";
            /// <summary>Volume of <see cref="stepSound"/> and metres between steps.</summary>
            public float stepVolume = 0.6f, stepEvery = 0.8f;
            /// <summary>Clip and volume when the guard shouts.</summary>
            public string alertSound = "guard_alert";
            /// <summary>Volume of <see cref="alertSound"/>.</summary>
            public float alertVolume = 0.6f;
        }

        /// <summary>The friend in the prologue.</summary>
        [Serializable]
        public sealed class FriendTuning
        {
            /// <summary>Walking speed (m/s).</summary>
            public float walkSpeed = 2.4f;
        }

        /// <summary>Guards.</summary>
        public GuardTuning guard = new();
        /// <summary>The friend.</summary>
        public FriendTuning friend = new();
        /// <summary>Ordinary people of the village (Assets/Nucleo/Scripts/World/VillagerCrowd.cs).</summary>
        public VillagerConfig villagers = new();

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static PrologueConfig FromJson(string json) => string.IsNullOrEmpty(json) ? new PrologueConfig() : JsonUtility.FromJson<PrologueConfig>(json);
    }
}
