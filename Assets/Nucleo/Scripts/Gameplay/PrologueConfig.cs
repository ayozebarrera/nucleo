using System;
using UnityEngine;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Tuning and lines of the playable prologue, El Pueblo (design/concepto.md, "Decisiones sobre la visión"; rooms in
    /// tools/design/salas_pueblo.py). Loaded from Assets/Nucleo/Data/prologo.json; every field has a default so a
    /// missing or partial file still plays.
    /// </summary>
    [Serializable]
    public sealed class PrologueConfig
    {
        /// <summary>Guard tuning (metres, seconds, degrees).</summary>
        [Serializable]
        public sealed class GuardTuning
        {
            /// <summary>Patrol speed (m/s).</summary>
            public float walkSpeed = 1.25f;
            /// <summary>Seconds standing and looking at each end of the patrol.</summary>
            public float pauseSeconds = 1.8f;
            /// <summary>Seconds turning round.</summary>
            public float turnSeconds = 0.45f;
            /// <summary>How far the lantern light reaches (m).</summary>
            public float range = 7.5f;
            /// <summary>Half the cone's opening (degrees).</summary>
            public float halfAngle = 22f;
            /// <summary>Lantern/eye height over the feet (m).</summary>
            public float eyeHeight = 1.55f;
            /// <summary>Seconds the giant must stay in the light before the guard raises the alarm (grace).</summary>
            public float noticeSeconds = 0.3f;
            /// <summary>Guard height (m).</summary>
            public float height = 1.8f;
            /// <summary>Footstep clip, its volume and the metres walked between two steps (mezcla.md section 4).</summary>
            public string stepSound = "guard_step";
            /// <summary>Volume of <see cref="stepSound"/> and metres between steps.</summary>
            public float stepVolume = 0.6f, stepEvery = 0.8f;
            /// <summary>Clip and volume when the guard spots the giant.</summary>
            public string alertSound = "guard_alert";
            /// <summary>Volume of <see cref="alertSound"/>.</summary>
            public float alertVolume = 0.8f;
        }

        /// <summary>Cart tuning (metres).</summary>
        [Serializable]
        public sealed class CartTuning
        {
            /// <summary>Size of the cart in the side view.</summary>
            public float width = 2.6f, height = 2.1f;
            /// <summary>The giant is hidden while his centre is this far inside the cart's ends.</summary>
            public float coverMargin = 0.35f;
            /// <summary>Reach (m beyond the cart's ends) to grab it with E.</summary>
            public float grabReach = 0.9f;
            /// <summary>Wheels rolling: clip, volume and the metres the cart moves between two plays.</summary>
            public string rollSound = "cart_roll";
            /// <summary>Volume of <see cref="rollSound"/> and metres between plays.</summary>
            public float rollVolume = 0.8f, rollEvery = 1.2f;

        }

        /// <summary>The friend in the prologue.</summary>
        [Serializable]
        public sealed class FriendTuning
        {
            /// <summary>Walking speed (m/s).</summary>
            public float walkSpeed = 2.4f;
            /// <summary>When the giant comes this close, he goes on to his next waiting point (m).</summary>
            public float reach = 3.2f;
        }

        /// <summary>What the friend says in one scene: <c>lines</c> when it starts, <c>after</c> later (P1: after
        /// freeing him; P2: when the giant is caught).</summary>
        [Serializable]
        public sealed class Scene
        {
            /// <summary>Scene id (RoomDef.scene).</summary>
            public string id;
            /// <summary>Lines said when the scene starts.</summary>
            public string[] lines = Array.Empty<string>();
            /// <summary>Lines said later in the scene.</summary>
            public string[] after = Array.Empty<string>();
        }

        /// <summary>Room where a new game starts.</summary>
        public string startRoom = "P1";
        /// <summary>Guards.</summary>
        public GuardTuning guard = new();
        /// <summary>Carts.</summary>
        public CartTuning cart = new();
        /// <summary>Seconds the caught giant stands in the light before the fade, and the fade's length.</summary>
        public float caughtHoldSeconds = 0.9f, caughtFadeSeconds = 0.45f;
        /// <summary>The friend.</summary>
        public FriendTuning friend = new();
        /// <summary>Ordinary people of the village (Assets/Nucleo/Scripts/World/VillagerCrowd.cs).</summary>
        public VillagerConfig villagers = new();
        /// <summary>Lines by scene.</summary>
        public Scene[] scenes = Array.Empty<Scene>();

        /// <summary>The scene with that id, or an empty one.</summary>
        public Scene Find(string id) => Array.Find(scenes, s => s != null && s.id == id) ?? new Scene { id = id };

        /// <summary>Parses the JSON text (defaults on null/empty).</summary>
        public static PrologueConfig FromJson(string json) => string.IsNullOrEmpty(json) ? new PrologueConfig() : JsonUtility.FromJson<PrologueConfig>(json);
    }
}
