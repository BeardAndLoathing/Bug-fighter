using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// CPU opponent. It drives a Fighter through the same BufferCommand / SetBlockHeld calls
    /// the player UI uses, so a network brain can replace it later without touching combat.
    /// </summary>
    public sealed class AIBrain
    {
        Fighter self;
        float blockChance;
        float comboChance;
        int reactionFrames;
        int thinkMin;
        int thinkMax;

        int thinkTimer;
        int reactionTimer;
        bool reacting;
        bool willBlock;
        int blockHoldFrames;
        bool comboRolled;

        public void Bind(Fighter fighter, int level)
        {
            self = fighter;
            level = Mathf.Clamp(level, 0, 4);
            blockChance = 0.25f + level * 0.12f;
            comboChance = 0.2f + level * 0.15f;
            reactionFrames = 14 - level * 2;
            thinkMin = 34 - level * 5;
            thinkMax = 80 - level * 10;
            ResetForRound();
        }

        public void ResetForRound()
        {
            thinkTimer = 40;
            reactionTimer = 0;
            reacting = false;
            willBlock = false;
            blockHoldFrames = 0;
            comboRolled = false;
        }

        public void Tick()
        {
            Fighter opponent = self.Opponent;
            float distance = self.Distance;

            TickDefense(opponent, distance);

            if (self.StateId == FighterStateId.Attack)
            {
                // Follow up a connected hit with something stronger.
                if (!self.MoveHasHit)
                {
                    comboRolled = false;
                }
                else if (!comboRolled)
                {
                    comboRolled = true;
                    if (Random.value < comboChance) self.BufferCommand(NextTierCommand(self.CurrentMove.tier));
                }
                return;
            }

            if (!self.IsNeutral || self.BlockHeld) return;

            thinkTimer--;
            if (thinkTimer > 0) return;
            thinkTimer = Random.Range(thinkMin, thinkMax);

            if (opponent.IsInvulnerable) return;

            bool inRange = distance <= self.Data.preferredRange + 0.45f;
            if (inRange)
            {
                self.BufferCommand(ChooseCloseAttack());
            }
            else
            {
                FighterCommand ranged = ChooseRangedAttack();
                if (ranged != FighterCommand.None && Random.value < 0.6f)
                {
                    self.BufferCommand(ranged);
                }
            }
        }

        void TickDefense(Fighter opponent, float distance)
        {
            bool threat = opponent.IsAttackThreatening && distance < 3.2f;
            if (threat)
            {
                if (!reacting)
                {
                    reacting = true;
                    willBlock = Random.value < blockChance;
                    reactionTimer = reactionFrames;
                }
                if (willBlock)
                {
                    if (reactionTimer > 0) reactionTimer--;
                    else blockHoldFrames = 16;
                }
            }
            else
            {
                reacting = false;
            }

            if (blockHoldFrames > 0)
            {
                blockHoldFrames--;
                self.SetBlockHeld(true);
            }
            else if (self.StateId != FighterStateId.Blockstun)
            {
                self.SetBlockHeld(false);
            }
        }

        FighterCommand ChooseCloseAttack()
        {
            if (self.Meter >= Fighter.MaxMeter && Random.value < 0.6f) return FighterCommand.Super;
            float roll = Random.value;
            if (roll < 0.34f) return FighterCommand.PunchLight;
            if (roll < 0.52f) return FighterCommand.KickLight;
            if (roll < 0.68f) return FighterCommand.PunchHeavy;
            if (roll < 0.80f) return FighterCommand.KickHeavy;
            if (roll < 0.90f) return FighterCommand.SpecialA;
            return FighterCommand.SpecialB;
        }

        FighterCommand ChooseRangedAttack()
        {
            BugData data = self.Data;
            bool aReaches = data.specialA != null && (data.specialA.spawnsProjectile || data.specialA.lungeSpeed > 4f);
            bool bReaches = data.specialB != null && (data.specialB.spawnsProjectile || data.specialB.lungeSpeed > 4f);
            if (aReaches && bReaches) return Random.value < 0.5f ? FighterCommand.SpecialA : FighterCommand.SpecialB;
            if (aReaches) return FighterCommand.SpecialA;
            if (bReaches) return FighterCommand.SpecialB;
            return FighterCommand.None;
        }

        FighterCommand NextTierCommand(MoveTier tier)
        {
            switch (tier)
            {
                case MoveTier.Light:
                    return Random.value < 0.5f ? FighterCommand.PunchHeavy : FighterCommand.KickHeavy;
                case MoveTier.Heavy:
                    return Random.value < 0.5f ? FighterCommand.SpecialA : FighterCommand.SpecialB;
                case MoveTier.Special:
                    return self.Meter >= Fighter.MaxMeter ? FighterCommand.Super : FighterCommand.None;
                default:
                    return FighterCommand.None;
            }
        }
    }
}
