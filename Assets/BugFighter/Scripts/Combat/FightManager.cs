using System;
using System.Collections.Generic;
using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Owns the fixed-step simulation: ticks both fighters and projectiles, resolves
    /// hitbox-vs-hurtbox contacts, hit-stop, rounds and the match.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FightManager : MonoBehaviour
    {
        public const float StageHalfWidth = 3.6f;
        const float MinSeparation = 0.95f;
        const float StartOffset = 1.6f;
        const int RoundSeconds = 60;
        const int RoundsToWin = 2;
        const int IntroFrames = 110;
        const int RoundEndFrames = 150;

        public event Action<bool> MatchEnded;

        public FightPhase Phase { get; private set; }
        public Fighter Player { get; private set; }
        public Fighter Cpu { get; private set; }

        HudView hud;
        FightCamera fightCamera;
        readonly AIBrain ai = new AIBrain();
        readonly List<Projectile> projectiles = new List<Projectile>(16);
        ComponentPool<Projectile> projectilePool;
        ComponentPool<HitSpark> sparkPool;
        ComponentPool<DamageNumber> numberPool;
        Transform poolRoot;

        int phaseFrame;
        int hitstopFrames;
        int framesLeft;
        int shownSeconds = -1;
        int round;
        int playerWins;
        int cpuWins;
        bool fightBannerShown;

        public void Initialize(HudView hudView, FightCamera cameraRig)
        {
            hud = hudView;
            fightCamera = cameraRig;
            poolRoot = new GameObject("Pools").transform;
            poolRoot.SetParent(transform, false);
            projectilePool = new ComponentPool<Projectile>(CreateProjectile, 8);
            sparkPool = new ComponentPool<HitSpark>(CreateSpark, 10);
            numberPool = new ComponentPool<DamageNumber>(CreateNumber, 10);
        }

        Projectile CreateProjectile()
        {
            GameObject go = new GameObject("Projectile");
            go.transform.SetParent(poolRoot, false);
            return go.AddComponent<Projectile>();
        }

        HitSpark CreateSpark()
        {
            GameObject go = new GameObject("HitSpark");
            go.transform.SetParent(poolRoot, false);
            return go.AddComponent<HitSpark>();
        }

        DamageNumber CreateNumber()
        {
            GameObject go = new GameObject("DamageNumber");
            go.transform.SetParent(poolRoot, false);
            return go.AddComponent<DamageNumber>();
        }

        // ---------- Match flow ----------

        public void StartMatch(BugData playerBug, BugData cpuBug)
        {
            ClearProjectiles();
            if (Player != null) Destroy(Player.gameObject);
            if (Cpu != null) Destroy(Cpu.gameObject);

            Player = CreateFighter(playerBug, true);
            Cpu = CreateFighter(cpuBug, false);
            Player.SetOpponent(Cpu);
            Cpu.SetOpponent(Player);
            Player.ResetMeter();
            Cpu.ResetMeter();

            ai.Bind(Cpu, Progress.Wins / 2);
            fightCamera.SetTargets(Player, Cpu);
            hud.Bind(Player, Cpu);

            round = 0;
            playerWins = 0;
            cpuWins = 0;
            StartRound();
        }

        Fighter CreateFighter(BugData bug, bool isPlayer)
        {
            GameObject go = new GameObject(isPlayer ? "Player_" + bug.displayName : "Cpu_" + bug.displayName);
            go.transform.SetParent(transform, false);
            Fighter fighter = go.AddComponent<Fighter>();
            fighter.Setup(bug, this, isPlayer);
            return fighter;
        }

        void StartRound()
        {
            round++;
            ClearProjectiles();
            Player.ResetForRound(-StartOffset, 1);
            Cpu.ResetForRound(StartOffset, -1);
            ai.ResetForRound();
            framesLeft = RoundSeconds * 60;
            shownSeconds = -1;
            hitstopFrames = 0;
            fightBannerShown = false;
            hud.SetRoundWins(playerWins, cpuWins);
            hud.SetTimer(RoundSeconds);
            hud.ShowBanner(round == 1 ? "ROUND 1" : (round == 2 ? "ROUND 2" : "FINAL ROUND"), 1.2f);
            SetPhase(FightPhase.Intro);
        }

        public void StopMatch()
        {
            ClearProjectiles();
            SetPhase(FightPhase.Inactive);
        }

        void SetPhase(FightPhase next)
        {
            Phase = next;
            phaseFrame = 0;
        }

        void FixedUpdate()
        {
            switch (Phase)
            {
                case FightPhase.Intro:
                    phaseFrame++;
                    if (!fightBannerShown && phaseFrame >= IntroFrames - 35)
                    {
                        fightBannerShown = true;
                        hud.ShowBanner("FIGHT!", 0.7f);
                    }
                    if (phaseFrame >= IntroFrames) SetPhase(FightPhase.Fighting);
                    break;

                case FightPhase.Fighting:
                    TickFight();
                    break;

                case FightPhase.RoundEnd:
                    phaseFrame++;
                    Player.SimTick();
                    Cpu.SimTick();
                    ClampToStage(Player);
                    ClampToStage(Cpu);
                    if (phaseFrame >= RoundEndFrames) FinishRound();
                    break;
            }
        }

        void TickFight()
        {
            if (hitstopFrames > 0)
            {
                hitstopFrames--;
                return;
            }

            ai.Tick();
            Player.SimTick();
            Cpu.SimTick();
            ResolvePush();

            ResolveMelee(Player, Cpu);
            ResolveMelee(Cpu, Player);
            TickProjectiles();

            framesLeft--;
            int seconds = (framesLeft + 59) / 60;
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                hud.SetTimer(seconds);
            }

            if (Phase != FightPhase.Fighting) return;
            if (framesLeft <= 0) EndRoundByTime();
        }

        // ---------- Collision ----------

        void ResolvePush()
        {
            ClampToStage(Player);
            ClampToStage(Cpu);
            float gap = Cpu.X - Player.X;
            if (gap < MinSeparation)
            {
                float push = (MinSeparation - gap) * 0.5f;
                Player.X -= push;
                Cpu.X += push;
                if (Player.X < -StageHalfWidth)
                {
                    Player.X = -StageHalfWidth;
                    Cpu.X = Player.X + MinSeparation;
                }
                if (Cpu.X > StageHalfWidth)
                {
                    Cpu.X = StageHalfWidth;
                    Player.X = Cpu.X - MinSeparation;
                }
            }
        }

        static void ClampToStage(Fighter fighter)
        {
            fighter.X = Mathf.Clamp(fighter.X, -StageHalfWidth, StageHalfWidth);
        }

        void ResolveMelee(Fighter attacker, Fighter defender)
        {
            if (!attacker.IsHitboxActive || defender.IsInvulnerable) return;
            CombatBox hitbox = attacker.Hitbox;
            CombatBox hurtbox = defender.Hurtbox;
            if (!hitbox.Overlaps(hurtbox)) return;
            attacker.MoveHasHit = true;
            ApplyHit(attacker, defender, attacker.CurrentMove, hitbox.ContactPoint(hurtbox));
        }

        public void SpawnProjectile(Fighter owner, MoveData move)
        {
            Projectile projectile = projectilePool.Get();
            projectile.Launch(owner, move);
            projectiles.Add(projectile);
        }

        void TickProjectiles()
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = projectiles[i];
                projectile.SimTick();
                Fighter target = projectile.Owner.Opponent;
                bool remove = projectile.FramesLeft <= 0 || Mathf.Abs(projectile.X) > StageHalfWidth + 1.5f;

                if (!remove && Phase == FightPhase.Fighting && !target.IsInvulnerable)
                {
                    CombatBox hitbox = projectile.Hitbox;
                    CombatBox hurtbox = target.Hurtbox;
                    if (hitbox.Overlaps(hurtbox))
                    {
                        ApplyHit(projectile.Owner, target, projectile.Move, hitbox.ContactPoint(hurtbox));
                        remove = true;
                    }
                }

                if (remove)
                {
                    int last = projectiles.Count - 1;
                    projectiles[i] = projectiles[last];
                    projectiles.RemoveAt(last);
                    projectilePool.Release(projectile);
                }
            }
        }

        void ClearProjectiles()
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                projectilePool.Release(projectiles[i]);
            }
            projectiles.Clear();
        }

        // ---------- Hit resolution ----------

        void ApplyHit(Fighter attacker, Fighter defender, MoveData move, Vector2 point)
        {
            bool heavy = move.tier != MoveTier.Light;
            bool cornered = Mathf.Abs(defender.X) > StageHalfWidth - 0.1f;

            if (defender.IsBlocking && !move.unblockable)
            {
                defender.Health = Mathf.Max(1, defender.Health - move.chipDamage);
                defender.Guard -= move.guardDamage;
                attacker.AddMeter(move.meterGain / 2);
                defender.AddMeter(move.meterGain / 3);

                if (defender.Guard <= 0f)
                {
                    defender.Guard = Fighter.MaxGuard;
                    defender.SetBlockHeld(false);
                    defender.EnterHitstun(55, move.knockback * 0.4f);
                    hud.ShowBanner("GUARD BREAK", 0.8f);
                    fightCamera.Shake(0.25f);
                    Haptics.Heavy();
                }
                else
                {
                    defender.EnterBlockstun(move.blockstun, move.knockback * 0.6f);
                    Haptics.Light();
                }

                if (cornered) attacker.KnockVelocity = -attacker.Facing * move.knockback * 0.6f;
                hitstopFrames = 4;
                sparkPool.Get().Play(sparkPool, point, new Color(0.6f, 0.85f, 1f), 0.5f);
                return;
            }

            bool comboContinues = defender.StateId == FighterStateId.Hitstun;
            attacker.ComboHits = comboContinues ? attacker.ComboHits + 1 : 1;
            float scale = Mathf.Max(0.4f, 1f - 0.1f * (attacker.ComboHits - 1));
            int damage = Mathf.Max(1, Mathf.RoundToInt(move.damage * scale));

            bool armored = defender.HasArmor;
            defender.Health -= damage;
            attacker.AddMeter(move.meterGain);
            defender.AddMeter(move.meterGain / 2);
            defender.ApplyPoison(move.poisonFrames, move.poisonDamagePerTick);
            defender.ApplySlow(move.slowFrames);

            numberPool.Get().Play(numberPool, point + new Vector2(0f, 0.35f), damage, heavy);
            sparkPool.Get().Play(sparkPool, point, heavy ? new Color(1f, 0.75f, 0.2f) : Color.white, heavy ? 1f : 0.65f);
            if (attacker.ComboHits >= 2) hud.ShowCombo(attacker.IsPlayer, attacker.ComboHits);

            if (defender.Health <= 0)
            {
                defender.EnterKO(move.knockback + 2f);
                hitstopFrames = 0;
                fightCamera.Shake(0.45f);
                Haptics.Heavy();
                EndRound(attacker, "K.O.");
                return;
            }

            if (!armored)
            {
                if (move.knockdown) defender.EnterKnockdown(move.knockback);
                else defender.EnterHitstun(move.hitstun, move.knockback);
            }

            if (cornered) attacker.KnockVelocity = -attacker.Facing * move.knockback * 0.6f;
            hitstopFrames = heavy ? 9 : 5;
            fightCamera.Shake(heavy ? 0.22f : 0.08f);
            if (heavy) Haptics.Heavy(); else Haptics.Light();
        }

        // ---------- Round / match end ----------

        void EndRoundByTime()
        {
            float playerRatio = (float)Player.Health / Player.Data.maxHealth;
            float cpuRatio = (float)Cpu.Health / Cpu.Data.maxHealth;
            if (Mathf.Approximately(playerRatio, cpuRatio))
            {
                hud.ShowBanner("DRAW", 1.6f);
                SetPhase(FightPhase.RoundEnd);
                round--;
                return;
            }
            EndRound(playerRatio > cpuRatio ? Player : Cpu, "TIME UP");
        }

        void EndRound(Fighter winner, string banner)
        {
            if (winner == Player) playerWins++; else cpuWins++;
            if (winner.StateId != FighterStateId.KO) winner.EnterVictory();
            hud.SetRoundWins(playerWins, cpuWins);
            hud.ShowBanner(banner, 1.6f);
            SetPhase(FightPhase.RoundEnd);
        }

        void FinishRound()
        {
            if (playerWins >= RoundsToWin || cpuWins >= RoundsToWin)
            {
                bool playerWon = playerWins > cpuWins;
                if (playerWon) Progress.RecordWin();
                SetPhase(FightPhase.MatchEnd);
                Action<bool> handler = MatchEnded;
                if (handler != null) handler(playerWon);
                return;
            }
            StartRound();
        }
    }
}
