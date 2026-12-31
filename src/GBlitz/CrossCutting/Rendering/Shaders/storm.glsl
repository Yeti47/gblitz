// A thunderstorm that covers the whole sky, except for a gap above the horizon towards the sun. It is computed instead of
// painted, so that its clouds move, and so that calm water can mirror the very same sky. Needs scene.glsl.

const float FlashEvery = 3.7;  // seconds. Rare, soft, and never the whole sky: large areas that flash can be harmful.
const float FlashFades = 3.2;  // per second
const float BoltTop = 0.30;    // sine of the elevation where bolts leave the clouds

// How bright the lightning is that began last, from 0 to 1. It has a number (n), which everything else about it follows from.
float flash(out float n) {
    float t = scene.haze.w / FlashEvery;
    n = floor(t);
    float since = fract(t) * FlashEvery - hash(vec2(n, 3.0)) * 1.5;
    return since < 0.0 ? 0.0 : smoothstep(0.0, 0.05, since) * exp(-since * FlashFades);
}

// How far a bolt is off its straight way at a height.
float jag(float y, float seed) {
    float sum = 0.0, size = 0.045;
    for (int i = 0; i < 4; i++) {
        float x = y * 14.0 * exp2(float(i));
        float a = hash(vec2(floor(x), seed + float(i) * 7.0)), b = hash(vec2(floor(x) + 1.0, seed + float(i) * 7.0));
        sum += (mix(a, b, fract(x)) - 0.5) * size;
        size *= 0.5;
    }
    return sum;
}

vec3 storm(vec3 dir) {
    float y = max(dir.y, 0.0);
    vec2 level = normalize(dir.xz + 1e-5), sun = normalize(scene.sunDirection.xz);
    // 1 is towards the sun. Right above, every direction meets in one point, which must not show
    float facing = clamp(0.5 + 0.5 * dot(level, sun) * smoothstep(0.0, 0.6, length(dir.xz)), 0.0, 1.0);
    vec3 haze = skyColor(vec3(level.x, 0.0, level.y), 0.0);

    // behind the storm, the evening is clear
    float glare = pow(facing, 14.0);
    vec3 clear = mix(vec3(0.95, 0.88, 0.66), vec3(0.20, 0.36, 0.46), smoothstep(0.0, 0.22, y)) * (0.35 + 1.25 * glare);

    // the clouds are a ceiling, which gets closer together towards the horizon
    vec2 p = dir.xz / (y + 0.13) * 0.95 + scene.haze.w * vec2(0.006, 0.011);
    float warp = billows(p * 0.7 + 11.0, 2);
    vec2 q = p + (warp - 0.5) * vec2(2.2, 1.6);
    float thick = billows(q, 5);
    float towards = billows(q + sun * 0.22, 3);
    float relief = clamp(0.5 + (towards - thick) * 2.6, 0.0, 1.0); // the side that faces the gap is brighter

    vec3 dark = mix(vec3(0.022, 0.026, 0.045), vec3(0.060, 0.070, 0.105), facing);
    vec3 light = mix(vec3(0.095, 0.105, 0.155), vec3(0.34, 0.35, 0.40), facing * facing);
    vec3 cloud = mix(dark, light, relief * (0.45 + 0.55 * thick) * mix(1.0, 0.55, smoothstep(0.2, 0.9, y)));
    // light from the gap reaches the bellies close to it
    cloud += vec3(0.62, 0.50, 0.30) * glare * relief * exp(-y * 5.0) * 0.8;

    // their edge: ragged, and highest towards the sun
    float edge = mix(-0.12, 0.17, smoothstep(0.72, 1.0, facing));
    float cover = smoothstep(edge - 0.035, edge + 0.05, y + (thick - 0.5) * 0.22);
    vec3 color = mix(clear, cloud, cover);

    // rain below the clouds, in shafts. They go by the direction instead of its angle, which jumps once around
    float shafts = billows(level * 9.0 + vec2(y * 1.6, 4.0 + scene.haze.w * 0.01), 3);
    float rain = smoothstep(0.50, 0.72, shafts) * (1.0 - smoothstep(0.05, 0.24, y)) * (1.0 - smoothstep(0.80, 0.97, facing));
    color = mix(color, haze * 0.62, rain * 0.75);

    float n, bright = flash(n);
    if (bright > 0.002) {
        // away from the sun, where it is dark
        float turn = atan(sun.x, sun.y) + PI + (hash(vec2(n, 1.0)) - 0.5) * 4.2;
        float across = atan(level.x, level.y) - turn;
        across -= 2.0 * PI * round(across / (2.0 * PI));
        color += vec3(0.42, 0.46, 0.85) * bright * exp(-across * across * 7.0 - (y - 0.22) * (y - 0.22) * 22.0) * (0.25 + relief) * 0.9;
        // a bolt, and a branch that leaves it halfway down
        float width = 0.0016 + min(fwidth(across), 0.01); // the angle jumps once around
        float bolt = (1.0 - smoothstep(width * 0.3, width * 1.6, abs(across - jag(y, n)))) * step(y, BoltTop);
        float fork = 0.10 + 0.12 * hash(vec2(n, 5.0));
        float side = (hash(vec2(n, 6.0)) - 0.5) * 1.6;
        bolt += 0.6 * (1.0 - smoothstep(width * 0.2, width * 1.4, abs(across - jag(fork, n) - (fork - y) * side - jag(y, n + 40.0) + jag(fork, n + 40.0))))
            * step(y, fork) * smoothstep(0.0, 0.05, y);
        color += vec3(3.2, 3.6, 6.0) * bolt * bright;
    }

    // whatever stands on the ground fades into this haze, so it also lies in front of the horizon
    return mix(haze, color, smoothstep(-0.002, 0.050, y));
}
