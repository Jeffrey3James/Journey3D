namespace Game.Vfx
{
    /// <summary>A point or direction in the world, without depending on any engine.</summary>
    public readonly struct VfxPoint
    {
        public readonly float X, Y, Z;
        public VfxPoint(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    /// <summary>One kind of effect: the rules for it. What it looks like is the backend's business.</summary>
    public sealed class VfxDef
    {
        public readonly string Id;

        /// <summary>Seconds a one-shot plays. 0 = loops until stopped.</summary>
        public float Duration = 1f;

        /// <summary>How many of this effect may be live at once. The oldest is replaced. 0 = no limit of its own.</summary>
        public int MaxLive = 8;

        /// <summary>Shortest time between two plays on the same anchor, so damage-over-time does not spam. 0 = none.</summary>
        public float MinInterval;

        /// <summary>When the whole budget is full, lower numbers are dropped first.</summary>
        public int Priority;

        public bool Loops { get { return Duration <= 0f; } }

        public VfxDef(string id) { Id = id; }
    }

    /// <summary>One "play this here" request.</summary>
    public struct VfxRequest
    {
        public string Id;
        public VfxPoint Position;
        /// <summary>Which way it faces. (0,0,0) = the effect's own rotation.</summary>
        public VfxPoint Direction;
        /// <summary>0 counts as 1.</summary>
        public float Scale;
        /// <summary>A key for whatever the effect is stuck to (a character, a door). 0 = stays where it was played.</summary>
        public int Anchor;

        public VfxRequest(string id, VfxPoint position, int anchor = 0)
        {
            Id = id; Position = position; Anchor = anchor; Direction = default(VfxPoint); Scale = 1f;
        }
    }

    /// <summary>Returned by Play. Keep it to stop or move a looping effect. A default handle means nothing played.</summary>
    public readonly struct VfxHandle
    {
        public readonly int Value;
        public VfxHandle(int value) { Value = value; }
        public bool IsValid { get { return Value != 0; } }
    }

    /// <summary>The engine side: draws what the VfxSystem decides. Swap this to change engines.</summary>
    public interface IVfxBackend
    {
        /// <summary>Show effect number 'instance'. def.Id may be a fallback of request.Id. false = it has no visual for it.</summary>
        bool Spawn(int instance, VfxDef def, VfxRequest request);
        void Move(int instance, VfxPoint position, VfxPoint direction);
        /// <summary>immediate: vanish now. Otherwise stop emitting and let what is in the air fade out.</summary>
        void Release(int instance, bool immediate);
    }
}
