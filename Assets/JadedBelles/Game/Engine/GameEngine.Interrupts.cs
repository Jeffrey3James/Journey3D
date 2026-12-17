using System;
using System.Collections.Generic;
using Conversations;
using GameModel;
using Quests;

namespace GameCore
{
    /// <summary>Whether the player turns to look at whoever is interrupting.</summary>
    public enum InterruptFacing
    {
        /// <summary>Turn toward the speaker when they are close (NearRadius). Farther away it is a voice from a distance, like a headset or a loudspeaker, and the player keeps their heading.</summary>
        IfNear,
        /// <summary>Always turn toward the speaker, as long as they are in the scene.</summary>
        Always,
        /// <summary>Never turn: a voice in the head, a narrator.</summary>
        Never
    }

    /// <summary>One forced conversation: who says it, and whether the player turns to look at them.</summary>
    public sealed class InterruptRequest
    {
        public readonly ConversationId Conversation;
        /// <summary>Who is talking. The default value (IsValid is false) means nobody in particular: a voice only.</summary>
        public readonly InteractableId Speaker;
        public readonly InterruptFacing Facing;
        /// <summary>For InterruptFacing.IfNear: how close (world units, on the ground plane) the speaker must be.</summary>
        public readonly float NearRadius;

        /// <summary>
        /// Decided when the conversation starts. True: the player turns to look at the speaker for as long as it lasts.
        /// False: it is a voice (too far away, not in the scene, no speaker, or Facing was Never), so a UI can show it
        /// as a radio or loudspeaker line instead of someone standing there.
        /// </summary>
        public bool FacesSpeaker { get; internal set; }

        public InterruptRequest(ConversationId conversation, InteractableId speaker, InterruptFacing facing, float nearRadius)
        {
            if (!conversation.IsValid) throw new ArgumentException("An interruption needs a conversation id.", "conversation");
            Conversation = conversation;
            Speaker = speaker;
            Facing = facing;
            NearRadius = nearRadius;
        }
    }

    /// <summary>"When this quest step reaches this state, interrupt with this conversation." Registered with InterruptWhen.</summary>
    internal sealed class InterruptTrigger
    {
        internal string NodeId;
        internal NodeState State;
        internal ConversationId Conversation;
        internal InteractableId Speaker;
        internal InterruptFacing Facing;
        internal float NearRadius;
        internal bool Once;

        /// <summary>The fact stored when a once-only trigger has fired, so loading a save never repeats it.</summary>
        internal string SeenFlag { get { return "interrupt:" + NodeId + ":" + State + ":" + Conversation.Value; } }
    }

    // ------------------------------------------------------------------ interruptions
    //
    // The "you picked up the sword, the game stops you and Dad talks" moment.
    //
    //   anything (quest step, your code)   ->  Interrupt(conversation, speaker)  /  InterruptWhen(node, state, conversation, speaker)
    //   at once                            ->  UiBlocking is true: the player stops moving, attacking and interacting
    //   next Tick with nothing else going  ->  the conversation starts, and the player turns toward the speaker if they are close
    //   the conversation ends              ->  InterruptEnded, and the player has control again
    //
    // It waits its turn behind a conversation already on screen, a cutscene, or an open menu, so it never talks over them.
    // The player controllers read TryGetInterruptFacing() every frame while the dialogue is up and turn the character with it.
    public sealed partial class GameEngine
    {
        /// <summary>How close the speaker has to be for the player to turn toward them (world units).</summary>
        public const float DefaultInterruptRadius = 8f;

        readonly Queue<InterruptRequest> interruptQueue = new Queue<InterruptRequest>();
        readonly List<InterruptTrigger> interruptTriggers = new List<InterruptTrigger>();
        InterruptRequest currentInterrupt;
        float lastPlayerX, lastPlayerY;   // ground plane, from the last Tick

        /// <summary>The interruption's conversation is about to show its first line. The view layer can prepare (hide the HUD, zoom in).</summary>
        public event Action<InterruptRequest> InterruptStarted;
        /// <summary>The interruption's conversation has ended and the player is free again.</summary>
        public event Action<InterruptRequest> InterruptEnded;

        /// <summary>The interruption on screen right now, or null. Check FacesSpeaker to style it as a nearby person or a distant voice.</summary>
        public InterruptRequest CurrentInterrupt { get { return currentInterrupt; } }

        /// <summary>True while an interruption's conversation is on screen.</summary>
        public bool Interrupting { get { return currentInterrupt != null; } }

        /// <summary>True while an interruption is queued, waiting for its turn.</summary>
        public bool InterruptPending { get { return interruptQueue.Count > 0; } }

        /// <summary>
        /// Queued and free to start on the next Tick: input is frozen from this moment. (While another conversation is still
        /// open it is NOT counted, so the player can still press the button to finish that one.)
        /// </summary>
        bool InterruptStarting { get { return interruptQueue.Count > 0 && !Conversation.Active; } }

        void InitInterrupts()
        {
            Quests.StateChanged += OnQuestStateInterrupts;
            Conversation.Ended += OnConversationEndedInterrupts;
        }

        /// <summary>
        /// Interrupts the player with a conversation: they stop, the dialogue opens, and they get control back when it ends.
        /// Say who is talking so the player can turn to look at them when they are close. With no speaker it is just a voice.
        /// </summary>
        public void Interrupt(ConversationId conversation, InteractableId speaker = default(InteractableId),
            InterruptFacing facing = InterruptFacing.IfNear, float nearRadius = DefaultInterruptRadius)
        {
            interruptQueue.Enqueue(new InterruptRequest(conversation, speaker, facing, nearRadius));
        }

        /// <summary>
        /// No-code trigger: interrupts when a quest step enters the given state. Picking up the sword is the step
        /// "get_starter_sword" becoming Completed. With once = true it fires only the first time, so loading a save never repeats it.
        /// </summary>
        public void InterruptWhen(QuestId questNode, NodeState state, ConversationId conversation,
            InteractableId speaker = default(InteractableId), bool once = true,
            InterruptFacing facing = InterruptFacing.IfNear, float nearRadius = DefaultInterruptRadius)
        {
            InterruptWhen(questNode.Value, state, conversation, speaker, once, facing, nearRadius);
        }

        /// <summary>The same by plain text (older content, tests).</summary>
        public void InterruptWhen(string questNodeId, NodeState state, ConversationId conversation,
            InteractableId speaker = default(InteractableId), bool once = true,
            InterruptFacing facing = InterruptFacing.IfNear, float nearRadius = DefaultInterruptRadius)
        {
            if (string.IsNullOrEmpty(questNodeId)) throw new ArgumentException("A quest node id is required.", "questNodeId");
            if (!conversation.IsValid) throw new ArgumentException("An interruption needs a conversation id.", "conversation");
            interruptTriggers.Add(new InterruptTrigger
            {
                NodeId = questNodeId,
                State = state,
                Conversation = conversation,
                Speaker = speaker,
                Facing = facing,
                NearRadius = nearRadius,
                Once = once
            });
        }

        /// <summary>
        /// While an interruption's dialogue is up and the speaker is close, the direction from the player to the speaker on the
        /// ground plane (the ICharacterCore convention: x/y in 2D, x/z in 3D). Player controllers call this every frame and
        /// pass it to Core.FaceToward. False means: don't turn.
        /// </summary>
        public bool TryGetInterruptFacing(out float dirX, out float dirY)
        {
            dirX = 0f;
            dirY = 0f;
            var request = currentInterrupt;
            if (request == null || !request.FacesSpeaker || !Conversation.Active || !request.Speaker.IsValid) return false;

            var speaker = Interactions.Get(request.Speaker);
            if (speaker == null) return false;   // their scene unloaded mid-conversation

            float dx = speaker.X - lastPlayerX, dy = speaker.Y - lastPlayerY;
            if (dx * dx + dy * dy < 0.0001f) return false;   // standing on top of them: keep the current heading
            dirX = dx;
            dirY = dy;
            return true;
        }

        void PumpInterrupts()
        {
            if (interruptQueue.Count == 0 || Conversation.Active || CutsceneBusy || uiBlocking || InteractionBusy) return;

            var request = interruptQueue.Dequeue();
            if (!HasConversation(request.Conversation))
            {
                ShowToast("[No conversation '" + request.Conversation + "' for the interruption]");
                return;   // dropped, so a typo can't freeze the player forever
            }

            request.FacesSpeaker = DecideFacing(request);
            currentInterrupt = request;   // set first: the conversation's own events (NodeShown, even Ended) can see it
            if (InterruptStarted != null) InterruptStarted(request);

            if (!StartConversation(request.Conversation) && currentInterrupt == request)
            {
                currentInterrupt = null;
                if (InterruptEnded != null) InterruptEnded(request);
            }
        }

        bool DecideFacing(InterruptRequest request)
        {
            if (request.Facing == InterruptFacing.Never || !request.Speaker.IsValid) return false;
            var speaker = Interactions.Get(request.Speaker);
            if (speaker == null) return false;   // not in the scene right now: a voice
            if (request.Facing == InterruptFacing.Always) return true;

            float dx = speaker.X - lastPlayerX, dy = speaker.Y - lastPlayerY;
            return dx * dx + dy * dy <= request.NearRadius * request.NearRadius;
        }

        void OnConversationEndedInterrupts(ConversationDef def)
        {
            var finished = currentInterrupt;
            if (finished == null || finished.Conversation != def.Id) return;
            currentInterrupt = null;
            if (InterruptEnded != null) InterruptEnded(finished);
        }

        void OnQuestStateInterrupts(QuestNode node, NodeState oldState, NodeState now)
        {
            for (int i = 0; i < interruptTriggers.Count; i++)
            {
                var trigger = interruptTriggers[i];
                if (trigger.NodeId != node.Id || trigger.State != now) continue;
                if (trigger.Once)
                {
                    if (Facts.HasFlag(trigger.SeenFlag)) continue;
                    Facts.SetFlag(trigger.SeenFlag);
                }
                Interrupt(trigger.Conversation, trigger.Speaker, trigger.Facing, trigger.NearRadius);
            }
        }

        /// <summary>For ContentValidator: the registered triggers, so typos in node ids and conversation ids show up before play.</summary>
        internal IList<InterruptTrigger> InterruptTriggers { get { return interruptTriggers; } }
    }
}
