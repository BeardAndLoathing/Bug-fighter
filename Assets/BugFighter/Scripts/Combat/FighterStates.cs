namespace BugFighter
{
    /// <summary>Base class for the fighter FSM. One instance of each state lives on each fighter.</summary>
    public abstract class FighterState
    {
        public virtual void Enter(Fighter fighter) { }
        public abstract void Tick(Fighter fighter);
        public virtual void Exit(Fighter fighter) { }
    }

    public sealed class IdleState : FighterState
    {
        public override void Tick(Fighter fighter)
        {
            if (fighter.TryStartBufferedMove(0)) return;
            if (fighter.BlockHeld)
            {
                fighter.ChangeState(FighterStateId.Block);
                return;
            }
            if (fighter.DesiredWalkDirection() != 0)
            {
                fighter.ChangeState(FighterStateId.Walk);
            }
        }
    }

    /// <summary>Automatic footsies: the bug closes to (or backs off to) its preferred range.</summary>
    public sealed class WalkState : FighterState
    {
        public override void Tick(Fighter fighter)
        {
            if (fighter.TryStartBufferedMove(0)) return;
            if (fighter.BlockHeld)
            {
                fighter.ChangeState(FighterStateId.Block);
                return;
            }
            int direction = fighter.DesiredWalkDirection();
            if (direction == 0)
            {
                fighter.ChangeState(FighterStateId.Idle);
                return;
            }
            float speed = fighter.Data.walkSpeed;
            if (direction < 0) speed *= 0.7f;
            if (fighter.SlowFrames > 0) speed *= 0.5f;
            fighter.X += fighter.Facing * direction * speed * Fighter.SimDelta;
        }
    }

    public sealed class BlockState : FighterState
    {
        public override void Tick(Fighter fighter)
        {
            if (!fighter.BlockHeld)
            {
                if (fighter.TryStartBufferedMove(0)) return;
                fighter.ChangeState(FighterStateId.Idle);
            }
        }
    }

    public sealed class AttackState : FighterState
    {
        public override void Enter(Fighter fighter)
        {
            fighter.MoveHasHit = false;
        }

        public override void Tick(Fighter fighter)
        {
            MoveData move = fighter.CurrentMove;
            int frame = fighter.StateFrame;
            int startup = fighter.EffectiveStartup;

            if (frame < startup + move.active && move.lungeSpeed != 0f)
            {
                fighter.X += fighter.Facing * move.lungeSpeed * Fighter.SimDelta;
            }

            if (frame == startup && move.spawnsProjectile)
            {
                fighter.Manager.SpawnProjectile(fighter, move);
            }

            // Cancel window: a move that connected can cancel into a higher tier.
            if (fighter.MoveHasHit && fighter.TryStartBufferedMove((int)move.tier)) return;

            if (frame >= startup + move.active + move.recovery - 1)
            {
                fighter.ChangeState(FighterStateId.Idle);
            }
        }

        public override void Exit(Fighter fighter)
        {
            fighter.MoveHasHit = false;
        }
    }

    public sealed class HitstunState : FighterState
    {
        public override void Tick(Fighter fighter)
        {
            if (fighter.StateFrame >= fighter.StunFrames)
            {
                fighter.ChangeState(FighterStateId.Idle);
            }
        }
    }

    public sealed class BlockstunState : FighterState
    {
        public override void Tick(Fighter fighter)
        {
            if (fighter.StateFrame >= fighter.StunFrames)
            {
                fighter.ChangeState(fighter.BlockHeld ? FighterStateId.Block : FighterStateId.Idle);
            }
        }
    }

    public sealed class KnockdownState : FighterState
    {
        public const int Frames = 45;

        public override void Tick(Fighter fighter)
        {
            if (fighter.StateFrame >= Frames)
            {
                fighter.ChangeState(FighterStateId.GetUp);
            }
        }
    }

    public sealed class GetUpState : FighterState
    {
        public const int Frames = 18;

        public override void Tick(Fighter fighter)
        {
            if (fighter.StateFrame >= Frames)
            {
                fighter.ChangeState(FighterStateId.Idle);
            }
        }
    }

    /// <summary>Terminal states for a round. The manager resets fighters out of them.</summary>
    public sealed class RestState : FighterState
    {
        public override void Tick(Fighter fighter) { }
    }
}
