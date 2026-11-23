using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Simulation side of a bug. All gameplay values change only inside SimTick, which the
    /// FightManager calls from FixedUpdate at a fixed 60 Hz.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BugVisual))]
    public sealed class Fighter : MonoBehaviour
    {
        public const float SimDelta = 1f / 60f;
        public const int MaxMeter = 100;
        public const float MaxGuard = 100f;

        const int CommandBufferFrames = 12;
        const int PoisonTickInterval = 30;
        const float GuardRegenPerFrame = 0.12f;
        const float KnockDecay = 0.86f;

        public BugData Data { get; private set; }
        public Fighter Opponent { get; private set; }
        public FightManager Manager { get; private set; }
        public bool IsPlayer { get; private set; }

        public float X;
        public int Facing = 1;
        public int Health;
        public int Meter;
        public float Guard;
        public FighterStateId StateId { get; private set; }
        public int StateFrame { get; private set; }
        public MoveData CurrentMove { get; private set; }
        public bool MoveHasHit;
        public int StunFrames { get; private set; }
        public float KnockVelocity;
        public int PoisonFrames { get; private set; }
        public int SlowFrames { get; private set; }
        public int ComboHits;
        public bool BlockHeld { get; private set; }

        FighterState[] states;
        BugVisual visual;
        Transform cachedTransform;
        int stateSerial;
        FighterCommand bufferedCommand;
        int bufferFramesLeft;
        int poisonDamagePerTick;
        int poisonClock;

        void Awake()
        {
            cachedTransform = transform;
            visual = GetComponent<BugVisual>();
            states = new FighterState[10];
            states[(int)FighterStateId.Idle] = new IdleState();
            states[(int)FighterStateId.Walk] = new WalkState();
            states[(int)FighterStateId.Block] = new BlockState();
            states[(int)FighterStateId.Attack] = new AttackState();
            states[(int)FighterStateId.Hitstun] = new HitstunState();
            states[(int)FighterStateId.Blockstun] = new BlockstunState();
            states[(int)FighterStateId.Knockdown] = new KnockdownState();
            states[(int)FighterStateId.GetUp] = new GetUpState();
            states[(int)FighterStateId.KO] = new RestState();
            states[(int)FighterStateId.Victory] = new RestState();
        }

        public void Setup(BugData data, FightManager manager, bool isPlayer)
        {
            Data = data;
            Manager = manager;
            IsPlayer = isPlayer;
            visual.Build(this, data);
        }

        public void SetOpponent(Fighter opponent)
        {
            Opponent = opponent;
        }

        public void ResetForRound(float startX, int facing)
        {
            X = startX;
            Facing = facing;
            Health = Data.maxHealth;
            Guard = MaxGuard;
            KnockVelocity = 0f;
            PoisonFrames = 0;
            SlowFrames = 0;
            ComboHits = 0;
            BlockHeld = false;
            bufferedCommand = FighterCommand.None;
            bufferFramesLeft = 0;
            CurrentMove = null;
            MoveHasHit = false;
            StateId = FighterStateId.Idle;
            StateFrame = 0;
            stateSerial++;
            SyncTransform();
        }

        public void ResetMeter()
        {
            Meter = 0;
        }

        // ---------- Queries ----------

        public float Distance
        {
            get { return Mathf.Abs(Opponent.X - X); }
        }

        public bool IsBlocking
        {
            get { return StateId == FighterStateId.Block || StateId == FighterStateId.Blockstun; }
        }

        public bool IsInvulnerable
        {
            get
            {
                return StateId == FighterStateId.Knockdown || StateId == FighterStateId.GetUp
                    || StateId == FighterStateId.KO || StateId == FighterStateId.Victory;
            }
        }

        public bool IsNeutral
        {
            get { return StateId == FighterStateId.Idle || StateId == FighterStateId.Walk || StateId == FighterStateId.Block; }
        }

        public int EffectiveStartup
        {
            get { return CurrentMove == null ? 0 : CurrentMove.startup + (SlowFrames > 0 ? 3 : 0); }
        }

        /// <summary>True while the current attack is winding up or live (used by the AI and armor).</summary>
        public bool IsAttackThreatening
        {
            get
            {
                return StateId == FighterStateId.Attack && CurrentMove != null
                    && StateFrame < EffectiveStartup + CurrentMove.active;
            }
        }

        public bool IsHitboxActive
        {
            get
            {
                if (StateId != FighterStateId.Attack || CurrentMove == null || MoveHasHit) return false;
                if (!CurrentMove.HasMeleeHitbox) return false;
                int startup = EffectiveStartup;
                return StateFrame >= startup && StateFrame < startup + CurrentMove.active;
            }
        }

        public bool HasArmor
        {
            get { return IsAttackThreatening && CurrentMove.armored; }
        }

        public CombatBox Hurtbox
        {
            get
            {
                Vector2 center = new Vector2(X + Facing * Data.hurtboxOffset.x, Data.hurtboxOffset.y + Data.hoverHeight);
                return new CombatBox(center, Data.hurtboxSize);
            }
        }

        public CombatBox Hitbox
        {
            get
            {
                MoveData move = CurrentMove;
                Vector2 center = new Vector2(X + Facing * move.hitboxOffset.x, move.hitboxOffset.y + Data.hoverHeight);
                return new CombatBox(center, move.hitboxSize);
            }
        }

        // ---------- Input (from the player UI or the AI) ----------

        public void BufferCommand(FighterCommand command)
        {
            if (command == FighterCommand.None) return;
            bufferedCommand = command;
            bufferFramesLeft = CommandBufferFrames;
        }

        public void SetBlockHeld(bool held)
        {
            BlockHeld = held;
        }

        // ---------- Simulation ----------

        public void SimTick()
        {
            TickStatus();

            if (bufferFramesLeft > 0)
            {
                bufferFramesLeft--;
                if (bufferFramesLeft == 0) bufferedCommand = FighterCommand.None;
            }

            int serialBefore = stateSerial;
            states[(int)StateId].Tick(this);
            if (serialBefore == stateSerial) StateFrame++;

            if (KnockVelocity != 0f)
            {
                X += KnockVelocity * SimDelta;
                KnockVelocity *= KnockDecay;
                if (Mathf.Abs(KnockVelocity) < 0.05f) KnockVelocity = 0f;
            }

            if (!IsBlocking && Guard < MaxGuard)
            {
                Guard = Mathf.Min(MaxGuard, Guard + GuardRegenPerFrame);
            }
        }

        void TickStatus()
        {
            if (SlowFrames > 0) SlowFrames--;
            if (PoisonFrames <= 0) return;
            PoisonFrames--;
            poisonClock++;
            if (poisonClock >= PoisonTickInterval)
            {
                poisonClock = 0;
                // Poison never scores the KO on its own; it leaves 1 HP.
                if (Health > 1 && StateId != FighterStateId.KO && StateId != FighterStateId.Victory)
                {
                    Health = Mathf.Max(1, Health - poisonDamagePerTick);
                }
            }
        }

        /// <summary>-1 back off, 0 hold, +1 advance. Movement is automatic for both sides.</summary>
        public int DesiredWalkDirection()
        {
            float distance = Distance;
            float preferred = Data.preferredRange;
            if (distance > preferred + 0.08f) return 1;
            if (distance < preferred - 0.3f) return -1;
            return 0;
        }

        /// <summary>Starts the buffered move if its tier is above minTierExclusive and the meter allows.</summary>
        public bool TryStartBufferedMove(int minTierExclusive)
        {
            if (bufferedCommand == FighterCommand.None) return false;
            MoveData move = Data.GetMove(bufferedCommand);
            if (move == null || move.meterCost > Meter)
            {
                bufferedCommand = FighterCommand.None;
                bufferFramesLeft = 0;
                return false;
            }
            if ((int)move.tier <= minTierExclusive) return false;

            bufferedCommand = FighterCommand.None;
            bufferFramesLeft = 0;
            Meter -= move.meterCost;
            CurrentMove = move;
            ChangeState(FighterStateId.Attack);
            return true;
        }

        public void ChangeState(FighterStateId next)
        {
            states[(int)StateId].Exit(this);
            StateId = next;
            StateFrame = 0;
            stateSerial++;
            states[(int)next].Enter(this);
        }

        public void EnterHitstun(int frames, float knockback)
        {
            StunFrames = frames;
            KnockVelocity = -Facing * knockback;
            ChangeState(FighterStateId.Hitstun);
        }

        public void EnterBlockstun(int frames, float knockback)
        {
            StunFrames = frames;
            KnockVelocity = -Facing * knockback;
            ChangeState(FighterStateId.Blockstun);
        }

        public void EnterKnockdown(float knockback)
        {
            KnockVelocity = -Facing * knockback;
            ChangeState(FighterStateId.Knockdown);
        }

        public void EnterKO(float knockback)
        {
            Health = 0;
            KnockVelocity = -Facing * knockback;
            ChangeState(FighterStateId.KO);
        }

        public void EnterVictory()
        {
            BlockHeld = false;
            ChangeState(FighterStateId.Victory);
        }

        public void ApplyPoison(int frames, int damagePerTick)
        {
            if (frames <= 0) return;
            PoisonFrames = Mathf.Max(PoisonFrames, frames);
            poisonDamagePerTick = Mathf.Max(1, damagePerTick);
        }

        public void ApplySlow(int frames)
        {
            if (frames > SlowFrames) SlowFrames = frames;
        }

        public void AddMeter(int amount)
        {
            Meter = Mathf.Clamp(Meter + amount, 0, MaxMeter);
        }

        void Update()
        {
            SyncTransform();
        }

        void SyncTransform()
        {
            cachedTransform.position = new Vector3(X, 0f, 0f);
        }
    }
}
