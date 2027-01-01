using System;
namespace PMW
{
    /// An engine you can hear: every cylinder fires in its order, the gas goes down the pipes and the pipes ring. Plain maths, no recordings,
    /// so it revs smoothly from idle to the limiter. Runs on the audio thread; the game only sets Rpm, Load and the rest.
    public class Motor
    {
        public class Kind
        {
            public string id; public float idle, red; public float[] fire; public int[] bank; public float pulse = 16, pipe = 3, bright = 1, bass = 1, rough = .1f, growl = .5f, turbo, whine, crackle = .5f, level = 1; public float[] ring = { 95, 210, 430 };
            public Kind Copy() => (Kind)MemberwiseClone();
        }
        static float[] Even(int n) { var a = new float[n]; for (var i = 0; i < n; i++) a[i] = i / (float)n; return a; } static int[] Turns(int n) { var a = new int[n]; for (var i = 0; i < n; i++) a[i] = i % 2; return a; } static float[] Deg(params float[] d) { for (var i = 0; i < d.Length; i++) d[i] /= 720; return d; }
        public static readonly Kind[] All = {
            new() { id = "v8", level = 1.11f, idle = 780, red = 6900, fire = Even(8), bank = new[] { 0, 1, 1, 0, 1, 0, 0, 1 }, pulse = 20, pipe = 3.4f, bright = .8f, bass = 1.35f, rough = .16f, growl = .7f, crackle = .8f, ring = new[] { 78f, 165, 340 } },
            new() { id = "flat8", level = 0.55f, idle = 950, red = 8800, fire = Even(8), bank = Turns(8), pulse = 15, pipe = 2.5f, bright = 1.25f, bass = .85f, rough = .09f, growl = .75f, crackle = .7f, ring = new[] { 120f, 290, 620 } },
            new() { id = "v10", level = 0.64f, idle = 1000, red = 9200, fire = Even(10), bank = Turns(10), pulse = 14, pipe = 2.2f, bright = 1.4f, bass = .8f, rough = .08f, growl = .8f, whine = .12f, crackle = .7f, ring = new[] { 130f, 330, 760 } },
            new() { id = "six", level = 0.47f, idle = 800, red = 7600, fire = Even(6), bank = new int[6], pulse = 18, pipe = 2.9f, bright = 1, bass = 1, rough = .1f, growl = .65f, turbo = .55f, crackle = .8f, ring = new[] { 98f, 235, 480 } },
            new() { id = "four", level = 0.27f, idle = 850, red = 7400, fire = Even(4), bank = new int[4], pulse = 21, pipe = 2.6f, bright = 1.25f, bass = 1.05f, rough = .13f, growl = .6f, turbo = 1, crackle = 1, ring = new[] { 105f, 260, 560 } },
            new() { id = "bike4", level = 0.16f, idle = 1300, red = 14000, fire = Even(4), bank = new int[4], pulse = 17, pipe = 1.5f, bright = 1.35f, bass = .75f, rough = .1f, growl = .9f, whine = .07f, crackle = .4f, ring = new[] { 160f, 420, 950 } },
            new() { id = "twin", level = 0.16f, idle = 1150, red = 9800, fire = Deg(0, 270), bank = new int[2], pulse = 24, pipe = 1.8f, bright = 1.5f, bass = 1.15f, rough = .16f, growl = .7f, crackle = .8f, ring = new[] { 110f, 280, 640 } },
            new() { id = "vtwin", level = 0.36f, idle = 820, red = 5900, fire = Deg(0, 315), bank = new[] { 0, 1 }, pulse = 27, pipe = 2.1f, bright = 1.5f, bass = 1.5f, rough = .2f, growl = .5f, crackle = .9f, ring = new[] { 82f, 190, 420 } },
            new() { id = "single", level = 0.14f, idle = 1500, red = 10500, fire = Even(1), bank = new int[1], pulse = 26, pipe = 1.4f, bright = 1.7f, bass = 1, rough = .17f, growl = .7f, crackle = .8f, ring = new[] { 130f, 330, 720 } },
            new() { id = "small", level = 0.21f, idle = 800, red = 6200, fire = Even(4), bank = new int[4], pulse = 26, pipe = 3.6f, bright = .7f, bass = .9f, rough = .08f, growl = .3f, crackle = 0, ring = new[] { 90f, 190, 380 } },
            new() { id = "diesel", level = 0.58f, idle = 650, red = 2700, fire = Even(6), bank = new int[6], pulse = 15, pipe = 4.4f, bright = .75f, bass = 1.4f, rough = .14f, growl = .2f, turbo = .5f, whine = .05f, crackle = 0, ring = new[] { 62f, 140, 320 } },
            new() { id = "v12", level = 0.78f, idle = 750, red = 8500, fire = Even(12), bank = Turns(12), pulse = 12, pipe = 2.4f, bright = 1.35f, bass = 1.15f, rough = 0.035f, growl = 0.9f, turbo = 0, whine = 0.16f, crackle = 0.65f, ring = new[] { 145f, 360, 850 } },
        };
        public static Kind Of(string id) { foreach (var k in All) if (k.id == id) return k; return All[0]; }

        /// The same engine through a different exhaust: 1 sport, 2 straight pipe, 3 quiet.
        public static Kind Tuned(Kind k, int note) { if (note == 0) return k; var t = k.Copy(); if (note == 1) { t.bright *= 1.3f; t.crackle = Math.Min(1.3f, t.crackle + .35f); t.growl *= 1.15f; } else if (note == 2) { t.bright *= 1.65f; t.bass *= 1.2f; t.rough *= 1.35f; t.crackle = 1.5f; t.level *= 1.15f; t.pipe *= .82f; } else { t.bright *= .55f; t.crackle = 0; t.level *= .72f; t.growl *= .7f; } return t; }
        public volatile int Pops;
        // Set from the game.
        public volatile float Rpm = 900, Load, Cabin, Volume = 1; public volatile bool Cut;

        readonly Kind k; readonly float rate, one; readonly float[] age, amp, gas; double phase; int next; float rpm, load, cabin, vol, wander, drift; uint seed = 22695477;
        readonly float[][] tube = new float[2][]; readonly int[] tubeAt = new int[2]; readonly float[] back = new float[2], flow = new float[2], slow = new float[2], soft = new float[2], soft2 = new float[2], bassL = new float[2], cab = new float[2], cab2 = new float[2], dc = new float[2];
        readonly float[,,] res = new float[2, 3, 2]; float dirt1, dirt2, airLow, airBand, tick, spool, whistle, whinePhase, valve, blow, blowPhase, hiss, lastLoad, overrun;

        public Motor(Kind kind, float sampleRate) { k = kind; rate = sampleRate; one = k.bank.Length > 1 && Array.IndexOf(k.bank, 1) >= 0 ? .18f : .5f; var n = k.fire.Length; age = new float[n]; amp = new float[n]; gas = new float[n]; for (var i = 0; i < n; i++) age[i] = 9; for (var b = 0; b < 2; b++) tube[b] = new float[(int)(rate * .06f)]; rpm = k.idle; }
        float Noise() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (int)seed / 2147483648f; }

        /// Adds nothing, replaces the buffer: interleaved, any number of channels.
        public void Render(float[] data, int channels)
        {
            var n = data.Length / channels; if (n == 0) return; float wantRpm = Math.Max(200, Rpm), wantLoad = Cut ? 0 : Load, dt = 1 / rate; float f0 = 6.28318f * dt; var cyl = k.fire.Length; var size = (float)Math.Pow(4f / cyl, .55f);
            // Pipe ringing: two-pole resonators, fixed for the engine.
            Span<float> a1 = stackalloc float[3], a2 = stackalloc float[3], ga = stackalloc float[3]; for (var q = 0; q < 3; q++) { var w = f0 * k.ring[q]; var r = 1 - w / (q == 0 ? 3.2f : 5f) * .5f; a1[q] = 2 * r * (float)Math.Cos(w); a2[q] = -r * r; ga[q] = (1 - r) * 2 * (float)Math.Sin(w) * (q == 0 ? 1.1f * k.bass : q == 1 ? 1.2f : 1.1f * k.bright); }
            for (var s = 0; s < n; s++)
            {
                rpm += (wantRpm - rpm) * Math.Min(1, dt * 38); load += (wantLoad - load) * Math.Min(1, dt * (wantLoad > load ? 45 : 60)); cabin += (Cabin - cabin) * dt * 8; vol += (Volume - vol) * dt * 12;
                if ((s & 63) == 0) { drift += (Noise() * .5f - drift) * .04f; wander = 1 + drift * (rpm < k.idle * 1.4f ? .05f : .008f); if (lastLoad > .45f && load < .3f) { overrun = 1.5f; if (k.turbo > 0 && spool > .35f) { blow = spool; blowPhase = 0; } lastLoad = 0; } else lastLoad = Math.Max(load, lastLoad * .995f); overrun = Math.Max(0, overrun - 64 * dt); }
                var hz = rpm * wander / 120; phase += hz * dt; if (phase >= 1) { phase -= 1; next = 0; } var high = Math.Min(1, rpm / k.red); var step = 720 * hz * dt; // degrees a sample
                while (next < cyl && phase >= k.fire[next])
                {
                    // Bang: a stronger one with the throttle open, uneven when it idles.
                    var j = 1 + Noise() * k.rough * (1.5f - high) * (load < .15f ? 1.7f : 1); var a = (.36f + .64f * load) * (.62f + .38f * high) * j; if (load < .12f) a *= .62f + .3f * (1 - high); gas[next] = .16f + .55f * load;
                    if (overrun > 0 && load < .15f && high > .38f && k.crackle > 0 && Noise() > 1.02f - .3f * k.crackle * overrun) { Pops++; a = .55f + .6f * Math.Abs(Noise()); gas[next] = 1.7f; } amp[next] = a * size; age[next] = 0; next++; valve = 1;
                }
                flow[0] = flow[1] = 0; var air = 0f; dirt1 += (Noise() - dirt1) * f0 * 1500; dirt2 += (dirt1 - dirt2) * f0 * 2600; var dirtyAir = dirt2 * 2.4f; var fixedDeg = 1.15e-3f * hz * 720; var width = .62f * k.pulse + .38f * fixedDeg; // the valve opens by angle, the gas leaves in its own time
                for (var c = 0; c < cyl; c++)
                {
                    var x = age[c]; if (x > 700) continue; age[c] = x + step; var t = x / width; if (t < 14) { var p = t * (float)Math.Exp(1 - t) * amp[c]; var sharp = t * 4.6f; p += (.3f + .85f * load) * sharp * (float)Math.Exp(1 - sharp) * amp[c]; p += p * dirtyAir * gas[c] * 1.5f; if (x < 190) p += .16f * amp[c] * (float)Math.Sin(x * .016535f); flow[k.bank[c]] += p; } else if (x < 190) flow[k.bank[c]] += .16f * amp[c] * (float)Math.Sin(x * .016535f);
                    if (x > 330 && x < 520) air += (float)Math.Sin((x - 330) * .016535f) * amp[c];
                }
                // Down the pipe and back: the open end turns the wave over.
                float left = 0, right = 0; for (var b = 0; b < 2; b++)
                {
                    var L = tube[b]; var len = 2 * k.pipe * (b == 0 ? 1 : 1.07f) / 505 * rate; var at = tubeAt[b]; var rd = at - len; if (rd < 0) rd += L.Length; var i0 = (int)rd; var fr = rd - i0; var e = L[i0] + (L[(i0 + 1) % L.Length] - L[i0]) * fr; back[b] += (e - back[b]) * Math.Min(1, f0 * (1100 + 1900 * load)); var y = flow[b] + flow[1 - b] * .12f - .56f * back[b]; L[at] = y; tubeAt[b] = (at + 1) % L.Length;
                    // What leaves the tip is the change in flow, so the slow part goes and the crack stays.
                    slow[b] += (y - slow[b]) * f0 * 95; var z = y - slow[b]; var ringing = 0f; for (var q = 0; q < 3; q++) { var o = ga[q] * z + a1[q] * res[b, q, 0] + a2[q] * res[b, q, 1]; res[b, q, 1] = res[b, q, 0]; res[b, q, 0] = o; ringing += o; }
                    var open = f0 * k.bright * (2100 - 700 * high + 3300 * load * (.35f + .65f * high) + 900 * high + (overrun > 0 ? 1500 : 0)); open = Math.Min(.8f, open); var m = z * .62f + ringing * 1.15f; soft[b] += (m - soft[b]) * open; soft2[b] += (soft[b] - soft2[b]) * Math.Min(.9f, open * 1.9f); var v = soft2[b] + .1f * k.bright * load * (z - soft2[b]); if (b == 0) left = v; else right = v;
                }
                // The mouth of the engine: intake growl, valve gear, turbo.
                airLow += f0 * 260 * (1 + high) * airBand; var hp = air * load - airLow - .45f * airBand; airBand += f0 * 260 * (1 + high) * hp; var intake = airBand * k.growl * .5f; hiss = Noise(); valve *= 1 - dt * 900; tick += (hiss * valve - tick) * .45f; var clatter = (hiss * valve - tick) * (.012f + .02f * high) * (k.id == "diesel" ? 5 : 1);
                var extra = intake + clatter; if (k.turbo > 0) { spool += ((load * (.25f + .75f * high)) - spool) * dt * (load > spool ? 2.2f : 3.5f); whistle += f0 * (2200 + 6800 * spool); if (whistle > 6.28318f) whistle -= 6.28318f; extra += (float)Math.Sin(whistle) * spool * spool * .012f * k.turbo + hiss * spool * spool * .012f * k.turbo; if (blow > .01f) { blowPhase += dt; blow *= 1 - dt * 5.5f; extra += (hiss * .6f + tick) * blow * .13f * k.turbo * (.6f + .4f * (float)Math.Sin(blowPhase * 6.28318f * (27 - 20 * blowPhase))); } }
                if (k.whine > 0) { whinePhase += f0 * rpm / 60 * 11.3f; if (whinePhase > 6.28318f) whinePhase -= 6.28318f; extra += ((float)Math.Sin(whinePhase) + .4f * (float)Math.Sin(2 * whinePhase)) * k.whine * (.15f + .85f * high) * (.3f + .7f * load) * .22f; }
                float l = left * (1 - one) + right * one + extra, r2 = right * (1 - one) + left * one + extra; if (one == .5f) l = r2 = left + extra;
                var push = 1.5f * k.level * (1 + 2.2f * (1 - load) * (1 - high) * (1 - high)); l = Tanh(l * push); r2 = Tanh(r2 * push);
                // Through the glass: the top goes, the boom stays.
                if (cabin > .001f) { cab[0] += (l - cab[0]) * f0 * 900; cab2[0] += (cab[0] - cab2[0]) * f0 * 1500; cab[1] += (r2 - cab[1]) * f0 * 900; cab2[1] += (cab[1] - cab2[1]) * f0 * 1500; l += (cab2[0] * 1.15f + extra * .5f - l) * cabin; r2 += (cab2[1] * 1.15f + extra * .5f - r2) * cabin; }
                dc[0] += (l - dc[0]) * f0 * 18; dc[1] += (r2 - dc[1]) * f0 * 18; l = (l - dc[0]) * vol; r2 = (r2 - dc[1]) * vol; if (float.IsNaN(l) || float.IsNaN(r2)) { l = r2 = 0; Clear(); }
                var o_ = s * channels; if (channels == 1) data[o_] = (l + r2) / 2; else { data[o_] = l; data[o_ + 1] = r2; for (var c = 2; c < channels; c++) data[o_ + c] = 0; }
            }
        }
        void Clear() { for (var b = 0; b < 2; b++) { Array.Clear(tube[b], 0, tube[b].Length); back[b] = slow[b] = soft[b] = soft2[b] = cab[b] = cab2[b] = dc[b] = 0; for (var q = 0; q < 3; q++) res[b, q, 0] = res[b, q, 1] = 0; } airLow = airBand = tick = 0; rpm = k.idle; }
        static float Tanh(float x) { if (x > 3) return 1; if (x < -3) return -1; var y = x * x; return x * (27 + y) / (27 + 9 * y); }
    }
}
