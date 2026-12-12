using Godot;
using System;
public partial class Main
{
    AudioStreamPlayer brook, shower, birds, hearth, foot, work;
    AudioStreamPlayer Track(int kind, float seconds, bool loop = true)
    {
        const int rate = 22050;
        int n = (int)(seconds * rate);
        var bytes = new byte[n * 2];
        Random rand = new(274 + kind);
        double slow = 0, mid = 0, fast = 0, pop = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)rate, noise = rand.NextDouble() * 2 - 1;
            slow += .013 * (noise - slow); mid += .11 * (noise - mid); fast += .47 * (noise - fast);
            pop = rand.NextDouble() < .0009 ? 1 : pop * .97;
            double v = kind switch
            {
                0 => slow * (1.9 + .68 * Math.Sin(t * 2) + .32 * Math.Cos(t * 4.3)),
                1 => (mid - slow) * .79 + noise * .049 + .023 * Math.Sin(t * 1600 + 11 * Math.Sin(t * 19)) * Math.Pow(Math.Max(0, Math.Sin(t * 7)), 11),
                2 => noise * .24 + mid * .48 + pop * fast,
                3 => 0,
                4 => slow * 1.6 + noise * pop * .81,
                5 => (slow * 4 + mid * .82) * Math.Exp(-t * 15),
                _ => (Math.Sin(542 * t) * .46 + mid) * Math.Exp(-t * 19)
            };
            if (kind == 3)
            {
                double q = t % 4.37;
                if (q < .62 && t < 12)
                {
                    double x = q % .21;
                    v = .24 * Math.Sin(Math.PI * x / .21) * Math.Sin(6.283 * (1720 * x + 2600 * x * x + 90 * x * Math.Sin(t * 20) + Math.Floor(t / 4) * 270 * x));
                }
            }
            short value = (short)(Math.Clamp(v, -1, 1) * 28000 * Math.Min(1, (n - i) / 1100d) * Math.Min(1, i / (loop ? 1100d : 40)));
            bytes[i * 2] = (byte)value; bytes[i * 2 + 1] = (byte)(value >> 8);
        }
        var player = Add(this, new AudioStreamPlayer { Stream = new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, LoopEnd = n, LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled }, VolumeDb = loop ? -45 : -12 });
        if (loop) player.Play(); return player;
    }
    void Sound()
    {
        // The constant wind loop (kind 0) was removed on 12 Dec 2026 at Tom's request: it read as noise.
        brook = Track(1, 6); shower = Track(2, 7); birds = Track(3, 14); hearth = Track(4, 5); foot = Track(5, .35f, false); work = Track(6, .32f, false);
    }
    float step;
    void Listen(float dt)
    {
        float bank = (float)Math.Max(0, land.Bank(data.X, data.Z));
        float rush = land.Water(data.X, data.Z, true).Rapids;
        brook.VolumeDb = -10 + 5 * rush - Math.Min(55, bank * .98f);
        brook.PitchScale = .94f + .33f * rush;
        shower.VolumeDb = -68 + storm * 55;
        birds.VolumeDb = data.Hour > 5 && data.Hour < 18 ? -25 - 24 * storm : -70;
        hearth.VolumeDb = close?.Tier is 0 or >= 2 ? -11 : -64;
        step -= dt;
        if (!Flying && mode == "play" && lift == 0 && step < 0 && anim.CurrentAnimation.ToString() is "Run" or "Walk")
        {
            foot.PitchScale = (float)GD.RandRange(.8, 1.14); foot.Play(); step = anim.CurrentAnimation == "Run" ? .26f : .42f;
        }
    }
}
