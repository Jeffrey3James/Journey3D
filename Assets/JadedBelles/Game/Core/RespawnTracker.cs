namespace Game.Core
{
    /// <summary>
    /// Decides where the player comes back after dying. Pure C#: the engine layer feeds it positions.
    /// Arriving somewhere (a new zone, a teleport, a loaded save) sets the spot; reaching a checkpoint replaces it.
    /// </summary>
    public sealed class RespawnTracker
    {
        /// <summary>How long after arriving before the spot is taken, so a loaded save has had time to move the player.</summary>
        public float SettleSeconds = 0.5f;

        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }

        float wait;
        bool arriving, provisional;

        public RespawnTracker(float x, float y, float z)
        {
            Set(x, y, z);
            Arrive();
        }

        /// <summary>The player is being moved to a new place: the old spot no longer applies.</summary>
        public void Arrive()
        {
            arriving = true;
            provisional = false;
            wait = SettleSeconds;
        }

        /// <summary>A checkpoint was reached. It wins over the arrival spot.</summary>
        public void Reach(float x, float y, float z)
        {
            Set(x, y, z);
            arriving = false;
        }

        /// <summary>Call every frame while the player is alive and not mid-transition.</summary>
        public void Tick(float dt, bool grounded, float x, float y, float z)
        {
            if (!arriving) return;
            if (!provisional) { Set(x, y, z); provisional = true; }   // never keep a spot from the last zone
            wait -= dt;
            if (wait > 0f || !grounded) return;
            Set(x, y, z);
            arriving = false;
        }

        void Set(float x, float y, float z) { X = x; Y = y; Z = z; }
    }
}
