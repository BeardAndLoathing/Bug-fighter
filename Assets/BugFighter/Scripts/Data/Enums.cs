namespace BugFighter
{
    /// <summary>Everything a brain (player UI or AI) can ask a fighter to do.</summary>
    public enum FighterCommand
    {
        None = 0,
        PunchLight = 1,
        PunchHeavy = 2,
        KickLight = 3,
        KickHeavy = 4,
        SpecialA = 5,
        SpecialB = 6,
        Super = 7
    }

    /// <summary>Shapes the player can trace in the gesture zone.</summary>
    public enum GestureShape
    {
        None = 0,
        QuarterForward = 1,
        QuarterBack = 2,
        Semicircle = 3,
        Circle = 4,
        Cross = 5,
        Tee = 6,
        Vee = 7,
        Zed = 8,
        Star = 9
    }

    /// <summary>Strict FSM state ids. A fighter is in exactly one of these.</summary>
    public enum FighterStateId
    {
        Idle = 0,
        Walk = 1,
        Block = 2,
        Attack = 3,
        Hitstun = 4,
        Blockstun = 5,
        Knockdown = 6,
        GetUp = 7,
        KO = 8,
        Victory = 9
    }

    /// <summary>Cancel hierarchy: a move that connects can cancel into any higher tier.</summary>
    public enum MoveTier
    {
        Light = 1,
        Heavy = 2,
        Special = 3,
        Super = 4
    }

    public enum FightPhase
    {
        Inactive = 0,
        Intro = 1,
        Fighting = 2,
        RoundEnd = 3,
        MatchEnd = 4
    }
}
