using System;

// Original game rules. Hit points and resources are integers, time is in seconds.
// Pass a fresh RelicState for each duel. Keep a single cooldown across equipment changes.
[Serializable] public sealed class RelicDef
{
    public int id, cost, damage, shape;
    public string name, ability, description, color, effect;
    public float power, cd, duration;
}
[Serializable] public sealed class RelicState
{
    public int hp = 100, maxHp = 100, foe = 200, maxFoe = 200, energy = 100, ward = 0;
    public int active = 0, power = 0, count = 0, bank = 0, pulse = 0;
    public float cd = 0, remaining = 0;
    public double carry = 0;
    public int recharge = 0, clock = 0, life = 0, cooldown = 0;
}

public static class RelicRuntime
{
    public static RelicState state() { return new RelicState(); }
    static int min(int a, int b) { return a < b ? a : b; }
    static int max(int a, int b) { return a > b ? a : b; }
    static int floor(double n) { return (int)Math.Floor(n); }
    static float seconds(int ms) { return ms / 1000f; }
    static void heal(RelicState s, int n) { if (s.hp > 0) s.hp = min(s.maxHp, s.hp + n); }
    static void guard(RelicState s, int n) { s.ward = min(50, s.ward + n); }
    static void gain(RelicState s, int n) { s.energy = min(100, s.energy + n); }
    static void drain(RelicState s, int n) { s.foe = max(0, s.foe - n); }
    static bool alive(RelicState s) { return s.hp > 0 && s.foe > 0; }
    static void clear(RelicState s)
    {
        s.active = s.bank = s.power = s.pulse = s.count = s.clock = s.life = 0;
        s.remaining = 0;
    }
    public static bool cast(RelicState s, RelicDef d)
    {
        if (s == null || d == null || !alive(s) || s.cooldown > 0 || s.energy < d.cost ||
            d.id < 1 || d.id > 50 || d.cost < 0 || d.damage < 0 || d.power < 0 ||
            d.duration < 0 || d.cd < d.duration || d.cd <= 0 || (d.id == 3 && s.hp <= 7)) return false;
        clear(s);
        int p = floor(d.power), n = d.damage, a = 0;
        s.energy -= d.cost;
        s.cd = d.cd;
        s.cooldown = floor(d.cd * 1000 + 0.5);
        if (d.duration > 0)
        {
            s.active = d.id;
            s.power = p;
            s.remaining = d.duration;
            s.life = floor(d.duration * 1000 + 0.5);
        }
        switch (d.id)
        {
            case 1: heal(s,p); break;
            case 2: guard(s,p); break;
            case 3: s.hp -= 7; n += p; break;
            case 4: if (4*s.foe >= 3*s.maxFoe) n += p; break;
            case 5: if (3*s.foe <= s.maxFoe) n += p; break;
            case 6: a = min(p,s.ward); s.ward -= a; n += 2*a; break;
            case 7: n += min(p,floor((s.maxHp-s.hp)/4.0)); break;
            case 8: a = min(p,s.energy); s.energy -= a; n += 2*a; break;
            case 9: guard(s,max(0,s.hp+p-s.maxHp)); heal(s,p); break;
            case 10: if (2*s.foe > s.maxFoe) gain(s,p); else n += p; break;
            case 20: case 48: guard(s,p); break;
            case 43: guard(s,2*p); break;
        }
        drain(s,n);
        if (!alive(s)) clear(s);
        return true;
    }
    static void second(RelicState s)
    {
        int p = s.power, a = 0;
        s.pulse++;
        switch (s.active)
        {
            case 11: drain(s,p); break;
            case 12: heal(s,p); break;
            case 13: guard(s,p); break;
            case 14: gain(s,p); break;
            case 17: drain(s,p*s.pulse); break;
            case 18: if (s.pulse % 2 == 1) heal(s,p); else drain(s,p); break;
            case 19: a = min(p,min(s.maxHp-s.hp,s.foe)); drain(s,a); heal(s,a); break;
            case 49: s.bank = min(4*p,s.bank+p); break;
        }
    }
    static void finish(RelicState s)
    {
        int p = s.power, a = 0;
        switch (s.active)
        {
            case 15: drain(s,p); break;
            case 16: case 47: heal(s,p); break;
            case 20: a = min(s.ward,p); s.ward -= a; drain(s,a); break;
            case 38: drain(s,s.bank); break;
            case 48: a = min(s.maxHp-s.hp,min(s.ward,p)); s.ward -= a; heal(s,a); break;
        }
        clear(s);
    }
    public static void tick(RelicState s, double dt)
    {
        if (s == null || !alive(s) || !(dt > 0) || dt > 3600) return;
        // Carry sub-millisecond time rather than rounding each animation frame.
        double raw = s.carry + dt * 1000;
        int ms = floor(raw + 0.000001);
        s.carry = raw - ms;
        while (ms > 0 && alive(s))
        {
            int step = ms;
            if (s.active != 0) step = min(step,min(s.life,1000-s.clock));
            s.cooldown = max(0,s.cooldown-step);
            s.cd = seconds(s.cooldown);
            s.recharge += step;
            gain(s,floor(s.recharge/200.0));
            s.recharge %= 200;
            ms -= step;
            if (s.active == 0) continue;
            s.clock += step;
            s.life -= step;
            s.remaining = seconds(s.life);
            if (s.clock >= 1000) { s.clock = 0; second(s); }
            if (!alive(s)) clear(s);
            else if (s.life <= 0) finish(s);
        }
    }
    public static int hit(RelicState s, int amount)
    {
        if (s == null || !alive(s) || amount <= 0) return 0;
        int old = s.foe, p = s.power, a = 0, n = amount;
        switch (s.active)
        {
            case 21: n += p; clear(s); break;
            case 22: n += p; if (++s.count == 4) clear(s); break;
            case 23: heal(s,p); if (++s.count == 3) clear(s); break;
            case 24: gain(s,p); if (++s.count == 3) clear(s); break;
            case 25: guard(s,p); if (++s.count == 3) clear(s); break;
            case 26: if (++s.count == 3) { n += p; clear(s); } break;
            case 27: n += p*(++s.count); if (s.count == 3) clear(s); break;
            case 28: if (s.ward > 0) { n += p; if (++s.count == 2) clear(s); } break;
            case 29: if (2*s.hp <= s.maxHp) heal(s,p); else n += p; if (++s.count == 2) clear(s); break;
            case 30: if (s.energy >= 80) { n += p; clear(s); } break;
            case 40: if (s.bank > 0) { n += s.bank; s.bank = 0; if (++s.count == 2) clear(s); } break;
            case 41: if (s.energy >= 4) { s.energy -= 4; n += p; if (++s.count == 3) clear(s); } break;
            case 42: if (s.hp > 4) { s.hp -= 4; n += p; if (++s.count == 2) clear(s); } break;
            case 43: a = min(s.ward,p); s.ward -= a; n += 2*a; if (++s.count == 2) clear(s); break;
            case 44: n += p; if (++s.count == 3) clear(s); break;
            case 45: n += p; s.life -= 1000; if (s.life <= 0) clear(s); else s.remaining = seconds(s.life); break;
            case 46: if (s.life > 2000 && s.count == 0) { n += p; s.count = 1; } break;
            case 49: n += s.bank; clear(s); break;
            case 50: s.count++; if (s.count == 1) guard(s,p); else if (s.count == 2) heal(s,p); else { n += p; clear(s); } break;
        }
        drain(s,n);
        if (!alive(s)) clear(s);
        return old - s.foe;
    }
    public static int hurt(RelicState s, int amount)
    {
        if (s == null || !alive(s) || amount <= 0) return 0;
        int old = s.hp, p = s.power, a = 0, n = amount;
        switch (s.active)
        {
            case 31: n -= min(p,n); clear(s); break;
            case 32: n -= min(p,n); if (++s.count == 3) clear(s); break;
            case 33: drain(s,p); if (++s.count == 3) clear(s); break;
            case 34: gain(s,p); if (++s.count == 2) clear(s); break;
            case 39: a = min(n,min(s.energy,p-s.bank)); n -= a; s.energy -= a; s.bank += a; if (s.bank == p) clear(s); break;
            case 40: s.bank = p; break;
            case 44: case 47: clear(s); break;
            case 46: if (s.life <= 2000) { n -= min(p,n); clear(s); } break;
        }
        a = min(n,s.ward); s.ward -= a; n -= a;
        s.hp = max(0,s.hp-n);
        switch (s.active)
        {
            case 35: if (s.hp > 0) guard(s,p); if (++s.count == 3) clear(s); break;
            case 36: if (s.hp == 0) { s.hp = p; clear(s); } break;
            case 37: if (n > 0) { heal(s,min(n,p)); if (++s.count == 2) clear(s); } break;
            case 38: s.bank = min(p,s.bank+old-s.hp); break;
        }
        if (!alive(s)) clear(s);
        return old - s.hp;
    }
}

