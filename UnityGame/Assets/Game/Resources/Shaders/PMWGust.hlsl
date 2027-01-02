// A gust that crosses the country instead of swaying it all at once: every place bends when the wind gets to it. Gust.cs works out the same for what the processor moves.
#ifndef PMW_GUST
#define PMW_GUST
float4 _GustWind, _GustNow;      // wind: which way (x,z), metres a second, seconds from one gust to the next. now: the clock, where it is counted from, on or off, how hard
float gustOwn(float2 p) { return sin(p.x * .21 + sin(p.y * .17) * 1.3) * .5 + sin(p.y * .33 - p.x * .09) * .5; }
float gustAt(float2 p)
{
    float own = gustOwn(p), u = (_GustNow.x - (dot(p, _GustWind.xy) - _GustNow.y) / max(_GustWind.z, 1) - own * .16) / max(_GustWind.w, 1), k = floor(u), s = (u - k) * _GustWind.w, after = max(0, s - .75);
    return smoothstep(0, .55, s) * exp(-after * 1.15) * (.75 + .25 * cos(after * 2.4)) * (.62 + .38 * frac(sin(k * 12.9898) * 43758.5453)) * (1 + .15 * own) * _GustNow.w;
}
#endif
