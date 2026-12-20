#pragma once

// Centimetres, degrees, seconds. Independent of UObject lifetime and client input.
#include <cmath>

namespace FracturedCombat
{
    constexpr int FullHealth = 200;
    constexpr int FullShield = 50;
    constexpr int Magazine = 24;
    constexpr int ReserveRounds = 72;
    constexpr float Range = 6000.f;
    constexpr double Interval = 60.0 / 600.0;
    constexpr float ReloadSeconds = 2.1f;
    constexpr float AimSeconds = .24f;
    constexpr float SlowSeconds = .35f;
    constexpr float RespawnSeconds = 3.f;

    inline float Clamp01(float X) { return X < 0.f ? 0.f : X > 1.f ? 1.f : X; }
    inline float Slow(float Remaining, bool Shielded)
    {
        return (Shielded ? .14f : .28f) * Clamp01(2.f * Remaining / SlowSeconds);
    }
    inline float Speed(bool Sprint, bool Aim, bool Crouched, float Penalty)
    {
        return .95f * (Aim || Crouched ? 180.f : Sprint ? 700.f : 400.f) * (1.f - Penalty);
    }
    inline int Absorb(int Damage, int& Body, int& Armor)
    {
        if (Damage <= 0 || Body <= 0) return 0;
        const int Saved = Armor < Damage ? Armor : Damage;
        Armor -= Saved;
        Body = Damage - Saved >= Body ? 0 : Body - (Damage - Saved);
        return Saved;
    }

    struct FVesper
    {
        int Rounds = Magazine;
        int Stock = ReserveRounds;
        double ReloadFinish = 0;
        bool Burst = false;
        float Pitch = 0.f;
        float Yaw = 0.f;
        float Bloom = 0.f;

        void Trigger(bool Down)
        {
            // Preserve a quick press and release between two server ticks.
            if (Down && !Held && !ReloadFinish && !Pending) Pressed = true;
            Held = Down;
        }
        void Toggle()
        {
            if (!Held && !Pressed && !Pending && !ReloadFinish) Burst = !Burst;
        }
        void Reload(double Now)
        {
            if (ReloadFinish || !Stock || Rounds == Magazine) return;
            Pending = 0;
            Pressed = false;
            ReloadFinish = Now + ReloadSeconds;
        }
        float Cone(float Focus, float SpeedCm, bool Airborne) const
        {
            return 1.65f + (.065f - 1.65f) * Focus + .0026f * SpeedCm
                + (Airborne ? 1.2f : 0.f) + .11f * Bloom;
        }
        void Advance(double Now, float Dt)
        {
            if (ReloadFinish && Now >= ReloadFinish)
            {
                const int Need = Magazine - Rounds;
                const int Transfer = Stock < Need ? Stock : Need;
                Rounds += Transfer;
                Stock -= Transfer;
                ReloadFinish = 0;
            }
            if (!Rounds && Now >= Next) Reload(Now);
            if (Now > Next + .05) Bloom = std::fmax(0.f, Bloom - Dt * 10.f);
            Recover(Pitch, Yaw, Dt);
        }
        static void Recover(float& Vertical, float& Horizontal, float Dt)
        {
            const float Length = std::sqrt(Vertical * Vertical + Horizontal * Horizontal);
            const float Scale = Length > 0.f ? Clamp01(1.f - Dt * 4.3f / Length) : 0.f;
            Vertical *= Scale;
            Horizontal *= Scale;
        }
        // Capture the current view before calling Fire. The kick affects subsequent shots.
        bool Fire(double Now, float Focus)
        {
            if (!Rounds || ReloadFinish || Now + 1e-6 < Next) return false;
            if (Burst && !Pending && Pressed) Pending = Rounds < 3 ? Rounds : 3;
            if (Burst ? !Pending : !(Held || Pressed)) return false;
            const bool Chain = Burst ? !Pressed : !Pressed && Held;
            Pressed = false;
            Next = (Chain ? std::fmax(Next, Now - Interval * .75) : Now) + Interval;
            if (Burst && --Pending == 0) Next += .18;
            --Rounds;
            if (Now - LastShot > .3) Pattern = 0;
            LastShot = Now;
            constexpr float Drift[] = {0.f, .25f, .5f, .75f, .45f, -.3f, -.7f, -.9f, -.45f, .2f};
            const float Gain = (1.f - .32f * Focus) * (1.f + .065f * Bloom);
            Pitch += .68f * Gain;
            Yaw += .29f * Drift[Pattern++ % 10] * Gain;
            const float Size = std::sqrt(Pitch * Pitch + Yaw * Yaw);
            if (Size > 7.f) { Pitch *= 7.f / Size; Yaw *= 7.f / Size; }
            Bloom = std::fmin(8.f, Bloom + 1.f);
            return true;
        }

    private:
        bool Held = false;
        bool Pressed = false;
        int Pending = 0;
        int Pattern = 0;
        double Next = 0;
        double LastShot = -1;
    };
}
