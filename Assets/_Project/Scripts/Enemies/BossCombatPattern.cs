using System;

public enum BossCombatKind { ForgeHeart, IronWarden }
public enum BossAttackKind { Fan, Ring, Shockwave, Charge }

// Pure encounter rules shared by runtime combat and offline checks.
public static class BossCombatPattern
{
    public static BossAttackKind Select(BossCombatKind kind, bool phaseTwo, int turn)
    {
        int i = (int)((uint)turn % (phaseTwo ? 4u : 2u));
        if (kind == BossCombatKind.IronWarden)
            return phaseTwo
                ? new[]{BossAttackKind.Charge, BossAttackKind.Fan, BossAttackKind.Ring, BossAttackKind.Charge}[i]
                : (i == 0 ? BossAttackKind.Fan : BossAttackKind.Charge);
        return phaseTwo
            ? new[]{BossAttackKind.Ring, BossAttackKind.Shockwave, BossAttackKind.Fan, BossAttackKind.Shockwave}[i]
            : (i == 0 ? BossAttackKind.Fan : BossAttackKind.Shockwave);
    }

    public static float Windup(float configured, bool phaseTwo) => Math.Max(0.7f, configured * (phaseTwo ? 0.85f : 1f));
    public static float Recovery(float configured, bool phaseTwo) => Math.Max(1.3f, configured * (phaseTwo ? 0.58f : 0.8f));
    public static float[] Angles(BossAttackKind attack, bool phaseTwo)
    {
        // Ring leaves a 60-degree gap centred on the locked player direction.
        if (attack == BossAttackKind.Ring) return new[]{30f,60f,90f,120f,150f,180f,210f,240f,270f,300f,330f};
        return phaseTwo ? new[]{-36f,-18f,0f,18f,36f} : new[]{-18f,0f,18f};
    }
}
