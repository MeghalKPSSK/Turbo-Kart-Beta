using UnityEngine;
namespace PMW
{
    /// Where the wheels have been: a sheet of ground 64 metres square that goes along with you, a quarter of a metre to a square. Grass pressed flat gets up again; tracks in the mud stay.
    /// The picture on the screen and the grip under the tyres are both read from here, so what you see is what you feel.
    public static class Tread
    {
        const int N = 256; const float Cell = .25f; static byte[] on; static Texture2D sheet; static bool dirty; static int cx, cz, row; static float upAt; static bool set; public static bool Use = true;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { on = null; sheet = null; set = false; Use = true; }
        static int At(int x, int z) => ((z & N - 1) * N + (x & N - 1)) * 2;
        public static void Tick(Vector3 me, float dt)
        {
            if (on == null) { on = new byte[N * N * 2]; sheet = new Texture2D(N, N, TextureFormat.RG16, false, true) { name = "tread", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; dirty = true; Shader.SetGlobalTexture("_Tread", sheet); }
            int x = Mathf.FloorToInt(me.x / Cell), z = Mathf.FloorToInt(me.z / Cell); if (!set || Mathf.Abs(x - cx) >= N || Mathf.Abs(z - cz) >= N) { System.Array.Clear(on, 0, on.Length); set = true; cx = x; cz = z; dirty = true; }
            // ground that comes into the sheet has nobody's tracks on it yet
            while (cx != x) { var s = x > cx ? 1 : -1; cx += s; var edge = cx + s * N / 2 - (s > 0 ? 1 : 0); for (var k = 0; k < N; k++) { var i = At(edge, k); on[i] = on[i + 1] = 0; } } while (cz != z) { var s = z > cz ? 1 : -1; cz += s; var edge = cz + s * N / 2 - (s > 0 ? 1 : 0); for (var k = 0; k < N; k++) { var i = At(k, edge); on[i] = on[i + 1] = 0; } }
            if (dt > 0) for (var k = 0; k < 8; k++) { row = row + 1 & N - 1; var o = row * N * 2; for (var i = 0; i < N; i++) { var q = on[o + i * 2]; if (q > 0) { on[o + i * 2] = (byte)Mathf.Max(0, q - Mathf.Max(1, Mathf.CeilToInt(N / 8f * dt * 255 / 9f))); dirty = true; } } }
            Shader.SetGlobalVector("_TreadAt", new Vector4(me.x, me.y, me.z, Use ? 1 : 0)); if (!dirty || Time.unscaledTime < upAt) return; upAt = Time.unscaledTime + .05f; dirty = false; sheet.LoadRawTextureData(on); sheet.Apply(false);
        }
        /// A tyre rolling from one place to another: presses the grass, and digs into mud a little deeper each time.
        public static void Roll(Vector3 a, Vector3 b, float half, float press, float dig)
        {
            if (!set || !Use) return; var d = b - a; d.y = 0; var len = d.magnitude; if (len > 6) return; var n = Mathf.Max(1, Mathf.CeilToInt(len / Cell)); var r = Mathf.CeilToInt(half / Cell); var hit = false;
            for (var k = 1; k <= n; k++) { var p = Vector3.Lerp(a, b, k / (float)n); int x = Mathf.FloorToInt(p.x / Cell), z = Mathf.FloorToInt(p.z / Cell); if (Mathf.Abs(x - cx) > N / 2 - 3 || Mathf.Abs(z - cz) > N / 2 - 3) continue; for (var i = -r; i <= r; i++) for (var j = -r; j <= r; j++) { float ex = (x + i + .5f) * Cell - p.x, ez = (z + j + .5f) * Cell - p.z; var w = Mathf.Clamp01(1.35f - Mathf.Sqrt(ex * ex + ez * ez) / half); if (w <= 0) continue; var at = At(x + i, z + j); if (press > 0) on[at] = (byte)Mathf.Max(on[at], Mathf.Min(255, w * press * 255)); if (dig > 0) on[at + 1] = (byte)Mathf.Min(255, on[at + 1] + Mathf.CeilToInt(w * dig * 255 * Mathf.Min(1, len / Cell / n + .05f))); hit = true; } } if (hit) dirty = true;
        }
        /// How far the ground here has been driven into a track, nought to one.
        public static float Track(Vector3 p) { if (!set || !Use) return 0; int x = Mathf.FloorToInt(p.x / Cell), z = Mathf.FloorToInt(p.z / Cell); return Mathf.Abs(x - cx) < N / 2 && Mathf.Abs(z - cz) < N / 2 ? on[At(x, z) + 1] / 255f : 0; }
    }
}
