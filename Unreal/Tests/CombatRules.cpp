// c++ -std=c++17 -Wall -Wextra -pedantic Unreal/Tests/CombatRules.cpp -o /tmp/fractured-combat
#include "../Source/FracturedUE/CombatRules.h"
#include <cassert>
#include <cstdio>

using namespace FracturedCombat;

static bool Near(float A, float B) { return std::fabs(A - B) < .0001f; }

static void Cadence(int Fps)
{
    FVesper Gun;
    Gun.Trigger(true);
    int Shots = 0;
    for (int Frame = 0; Frame < Fps * 2; ++Frame)
    {
        const double Now = double(Frame) / Fps;
        Gun.Advance(Now, 1.f / Fps);
        if (Gun.Fire(Now, 0.f)) ++Shots;
        assert(std::hypot(Gun.Pitch, Gun.Yaw) <= 7.0001f);
    }
    assert(Shots == 20 && Gun.Rounds == 4);
}

static void TriggerAndReload()
{
    FVesper Gun;
    Gun.Trigger(true);
    Gun.Trigger(false);
    assert(Gun.Fire(0, 0));
    assert(!Gun.Fire(.2, 0));
    Gun.Reload(.25);
    assert(Gun.ReloadFinish > 2.34 && Gun.ReloadFinish < 2.36);
    Gun.Trigger(true);
    assert(!Gun.Fire(1.0, 0));
    Gun.Advance(Gun.ReloadFinish - .001, .01f);
    assert(Gun.Rounds == 23 && Gun.Stock == 72);
    Gun.Advance(Gun.ReloadFinish, .001f);
    assert(Gun.Rounds == 24 && Gun.Stock == 71 && !Gun.ReloadFinish);
    Gun.Rounds = 2;
    Gun.Stock = 1;
    Gun.Reload(3);
    Gun.Advance(6, 3);
    assert(Gun.Rounds == 3 && !Gun.Stock);
    for (int i = 0; i < 3; ++i) assert(Gun.Fire(6 + i * .1, 0));
    Gun.Advance(10, 4);
    assert(!Gun.Fire(10, 0) && !Gun.ReloadFinish);
}

static void BurstMode()
{
    FVesper Gun;
    Gun.Toggle();
    Gun.Trigger(true);
    assert(Gun.Fire(0, 1));
    Gun.Trigger(false);
    Gun.Toggle();
    assert(Gun.Burst);
    assert(!Gun.Fire(.05, 1));
    assert(Gun.Fire(.1, 1) && Gun.Fire(.2, 1));
    assert(!Gun.Fire(.6, 1) && Gun.Rounds == 21);
    Gun.Trigger(true);
    assert(Gun.Fire(.7, 1));
    Gun.Reload(.75);
    Gun.Advance(3, 2.25f);
    assert(!Gun.Fire(3, 1));
    Gun.Trigger(false);
    Gun.Trigger(true);
    Gun.Rounds = 2;
    assert(Gun.Fire(4, 1) && Gun.Fire(4.1, 1) && !Gun.Fire(4.2, 1));
    Gun.Advance(4.21, .01f);
    assert(Gun.ReloadFinish == 0);
    Gun.Advance(4.39, .18f);
    assert(Gun.ReloadFinish > 0);
}

int main()
{
    Cadence(30);
    Cadence(60);
    Cadence(120);
    Cadence(144);
    TriggerAndReload();
    BurstMode();
    int HP = FullHealth, Armor = FullShield;
    assert(Absorb(25, HP, Armor) == 25 && Armor == 25 && HP == 200);
    assert(Absorb(31, HP, Armor) == 25 && Armor == 0 && HP == 194);
    assert(Absorb(0, HP, Armor) == 0 && HP == 194);
    assert(Absorb(210, HP, Armor) == 0 && HP == 0);
    assert(Near(Slow(.35f, true), .14f) && Near(Slow(.35f, false), .28f));
    assert(Near(Slow(.0875f, false), .14f) && Near(Slow(-1.f, true), 0.f));
    assert(Near(Speed(true, false, false, 0), 665.f));
    assert(Near(Speed(true, true, false, 0), 171.f));
    assert(Near(Speed(false, false, true, 0), 171.f));
    assert(Near(Speed(false, false, false, .28f), 273.6f));
    FVesper Aim, Hip;
    assert(Near(Aim.Cone(1, 0, false), .065f));
    assert(Near(Hip.Cone(0, 0, false), 1.65f));
    assert(Hip.Cone(0, 400, true) > Hip.Cone(0, 400, false));
    Aim.Trigger(true);
    Hip.Trigger(true);
    assert(Aim.Fire(0, 1) && Hip.Fire(0, 0));
    assert(Aim.Pitch < Hip.Pitch && Near(Hip.Pitch, .68f));
    Hip.Advance(2, 2);
    assert(Hip.Pitch == 0 && Hip.Bloom == 0);
    std::puts("Vesper cadence, recoil, reload, burst, damage, shield and movement checks passed.");
}
