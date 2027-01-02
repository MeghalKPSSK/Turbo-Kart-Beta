using UnityEngine;
namespace PMW
{
    /// The wind comes in gusts that travel. One clock for the grass, the leaves, the flags and the dust, so that all of them answer the same gust as it goes by.
    public static class Gust
    {
        /// Seconds a gust needs to cross a clearing of Span metres. Two is a fresh wind, four a lazy one.
        public static float Cross = 2, Every = 7.5f, Hard = 1; public static bool On = true; public const float Span = 38; public static readonly Vector2 Way = new Vector2(.866f, .5f); static float from, at; static ParticleSystem.Particle[] some = new ParticleSystem.Particle[320];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { from = at = 0; Cross = 2; Hard = 1; On = true; }
        public static void Tick() { Shader.SetGlobalVector("_GustWind", new Vector4(Way.x, Way.y, Span / Cross, Every)); Shader.SetGlobalVector("_GustNow", new Vector4(Time.time - from, at, On ? 1 : 0, Hard * (1 + .5f * Sky.Drops))); }
        /// For looking at it: a fresh gust sets off from the windward side of this place now.
        public static void Replay(Vector3 p, float lead = 26) { at = p.x * Way.x + p.z * Way.y - lead; from = Time.time; Tick(); }
        static float Own(float x, float z) => Mathf.Sin(x * .21f + Mathf.Sin(z * .17f) * 1.3f) * .5f + Mathf.Sin(z * .33f - x * .09f) * .5f;
        public static float At(Vector3 p)
        {
            var own = Own(p.x, p.z); var u = (Time.time - from - (p.x * Way.x + p.z * Way.y - at) * Cross / Span - own * .16f) / Every; var k = Mathf.Floor(u); var s = (u - k) * Every; var after = Mathf.Max(0, s - .75f); var up = Mathf.Clamp01(s / .55f); var luck = Mathf.Sin(k * 12.9898f) * 43758.5453f; luck -= Mathf.Floor(luck);
            return up * up * (3 - 2 * up) * Mathf.Exp(-after * 1.15f) * (.75f + .25f * Mathf.Cos(after * 2.4f)) * (.62f + .38f * luck) * (1 + .15f * own) * Hard;
        }
        /// Carries what hangs in the air along, each piece when the gust reaches it.
        public static void Blow(ParticleSystem p, float speed) { if (!On || !p || Time.deltaTime <= 0) return; var n = p.particleCount; if (n == 0) return; if (some.Length < n) some = new ParticleSystem.Particle[n + 64]; n = p.GetParticles(some); var step = new Vector3(Way.x, .12f, Way.y) * (speed * Time.deltaTime); for (var i = 0; i < n; i++) some[i].position += step * At(some[i].position); p.SetParticles(some, n); }
    }
}
