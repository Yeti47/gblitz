#version 450
#extension GL_GOOGLE_include_directive : require
#include "scene.glsl"
#include "storm.glsl"
layout(set = 2, binding = 0) uniform sampler2D baseColorMap;
layout(set = 2, binding = 1) uniform sampler2D normalMap;
layout(set = 2, binding = 2) uniform sampler2D ormMap;
layout(set = 2, binding = 3) uniform sampler2D lightMap;
layout(set = 3, binding = 1) uniform Material {
    vec4 baseColor;
    vec4 emissive;          // w: 1 if there is an image of what shines
    vec4 metallicRoughness; // x: metallic, y: roughness, z: metres that the images cover where nothing is painted, or 0 for a road,
                            // w: how wet it is, from 0 to 1
} material;
layout(set = 2, binding = 4) uniform sampler2DShadow shadowMap;
layout(location = 0) centroid in vec3 inPosition;
layout(location = 1) centroid in vec3 inNormal;
layout(location = 2) centroid in vec4 inTrack; // x: half the track's width, y: 1 where a jump is coming up,
                                               // z, w: centre and half width of a recharge strip, w is 0 without one,
                                               // and negative under snow: -1 where that covers everything.
                                               // With a y of -1, the strip burns instead, and with -2 it is magnetic.
                                               // With a w of 0, z is how much of a rainbow the road is
layout(location = 3) centroid in vec2 inUv;    // metres from the centre line, metres from the start line
layout(location = 0) out vec4 outColor;

// 1 inside a line of this half width around 0, with its edge blurred over one pixel
float line(float d, float halfWidth, float pixel) {
    return clamp((halfWidth - abs(d)) / pixel + 0.5, 0.0, 1.0) * min(1.0, 2.0 * halfWidth / pixel);
}

// distance to the nearest multiple of the period
float repeat(float x, float period) { return abs(fract(x / period - 0.5) - 0.5) * period; }

// All colours of a rainbow, from red (0) to violet (1), in equal shares: by hue alone, a third of it would be green.
vec3 spectrum(float t) {
    const vec3 Colors[7] = vec3[](vec3(0.90, 0.07, 0.06), vec3(1.00, 0.30, 0.05), vec3(0.95, 0.68, 0.12),
        vec3(0.20, 0.68, 0.22), vec3(0.08, 0.55, 0.80), vec3(0.14, 0.20, 0.88), vec3(0.52, 0.12, 0.80));
    float at = clamp(t, 0.0, 1.0) * 6.0;
    int first = min(int(at), 5);
    return mix(Colors[first], Colors[first + 1], smoothstep(0.0, 1.0, at - float(first)));
}

void main() {
    float across = inUv.x, along = inUv.y, side = inTrack.x - abs(across);
    vec2 pixel = max(fwidth(inUv), 1e-4);
    // patterns fade out where they get smaller than a pixel
    float fine = clamp(2.0 - pixel.y, 0.0, 1.0), coarse = clamp(2.0 - pixel.y / 6.0, 0.0, 1.0);

    // the panels end exactly at the rails and in the middle. Their size is that of a 26 m wide track, or they would be
    // smeared where a tube widens the surface
    const float panel = 13.0;
    bool isRoad = material.metallicRoughness.z == 0.0;
    vec2 uv = isRoad ? vec2(across, -along) / panel : vec2(across, -along) / material.metallicRoughness.z;
    vec3 surface = texture(baseColorMap, uv).rgb, orm = texture(ormMap, uv).rgb;
    // long sections of different age keep the panels from looking all the same
    float section = fract(sin(dot(floor(vec2(across / panel, along / (panel * 3.0))), vec2(12.9898, 78.233))) * 43758.5);
    vec3 albedo = surface * material.baseColor.rgb * (isRoad ? 0.85 + 0.3 * section : 1.0);
    float roughness = orm.g * material.metallicRoughness.y;
    // paint is worn where the surface below is dark
    float paint = isRoad ? 0.55 + 0.45 * smoothstep(0.02, 0.045, surface.g) : 0.0;

    float dash = line(across, 0.14, pixel.x) * line(repeat(along, 20.0), 3.0, pixel.y) * coarse;
    float edge = isRoad ? line(side - 1.0, 0.16, pixel.x) : 0.0;
    albedo = mix(albedo, vec3(0.75, 0.82, 0.90), dash * paint);

    vec3 glow = material.emissive.rgb * edge * 2.2;
    float metallic = orm.b * material.metallicRoughness.x;
    if (material.emissive.w > 0.0) glow += material.emissive.rgb * texture(lightMap, uv).r * 0.55;
    // snow drifts over the track, groomed into fine grooves like a ski run, with the marks of whoever came down before
    float snow = 0.0, groove = 0.0;
    if (inTrack.w < 0.0) {
        float drift = billows(inPosition.xz * 0.11);
        snow = smoothstep(0.0, 0.22, -inTrack.w * 1.25 - drift);
        float near = clamp(1.4 - pixel.x * 14.0, 0.0, 1.0);
        groove = cos(across * 2.0 * PI / 0.28) * 0.10 * near;
        float trail = across + 3.5 * sin(along * 0.021) + 5.0 * sin(along * 0.0083 + 1.0);
        float marks = 0.0;
        for (int i = -3; i <= 3; i++) marks += line(abs(trail - float(i) * 9.7 - 2.0 * sin(float(i) * 2.3 + along * 0.017)) - 0.7, 0.16, pixel.x);
        vec3 fresh = mix(vec3(0.66, 0.73, 0.84), vec3(0.80, 0.84, 0.90), drift) * (1.0 - 0.16 * clamp(marks, 0.0, 1.0)) * (1.0 + 0.10 * groove);
        albedo = mix(albedo, fresh, snow);
        roughness = mix(roughness, 0.7, snow);
        orm.r = mix(orm.r, 1.0, snow);
    }
    float rainbow = inTrack.w == 0.0 ? inTrack.z : 0.0;
    if (rainbow > 0.0) {
        // Glass with light inside: it shimmers, and pulses run ahead towards the edge.
        float time = scene.haze.w;
        float shimmer = 0.025 * sin(along * 0.11 - time * 2.3) + 0.03 * (billows(vec2(across, along) * 0.16 + time * 0.2) - 0.5);
        vec3 light = spectrum(across / (2.0 * inTrack.x) + 0.5 + shimmer);
        float pulse = pow(0.5 + 0.5 * cos((along / 70.0 - time * 1.6) * 2.0 * PI), 6.0) * coarse;
        float seam = material.emissive.w > 0.0 ? texture(lightMap, uv).r : 0.0;
        // it begins in the seams, and spreads from there
        float spread = clamp(rainbow * 1.6 - 0.6 * (1.0 - seam), 0.0, 1.0);
        albedo = mix(albedo, light * 0.45 + 0.05, spread);
        roughness = mix(roughness, 0.34, spread);
        metallic *= 1.0 - spread;
        glow = mix(glow, light * (0.30 + 0.45 * pulse) + (light + material.emissive.rgb) * seam * 0.45 + material.emissive.rgb * edge * 2.2, spread);
    }
    // orange arrows ahead of a jump, pointing in driving direction
    float arrow = line(repeat(along + abs(across) * 0.9, 12.0), 1.1, pixel.x + pixel.y) * coarse * step(1.4, side);
    glow += vec3(1.0, 0.30, 0.03) * arrow * max(inTrack.y, 0.0) * 0.9;
    // ticks along both edges: something close by to see the speed against
    float tick = line(side - 2.3, 0.7, pixel.x) * line(repeat(along, 5.0), 0.13, pixel.y) * fine;
    albedo = mix(albedo, mix(vec3(0.55, 0.70, 0.85), vec3(0.10, 0.32, 0.55), snow), tick * paint);
    if (inTrack.w > 0.0 && inTrack.y < -1.5) {
        // Iron sand on a magnet: ridges along the lines of its field, from pole to pole. What shines between them creeps
        // against the driving direction, like something that holds on.
        float time = scene.haze.w;
        float beside = across - inTrack.z, inside = clamp((inTrack.w - abs(beside)) / pixel.x + 0.5, 0.0, 1.0);
        const float Pole = 26.0; // metres from one pole to the next
        vec2 cell = vec2(beside, mod(along, 2.0 * Pole) - Pole);
        vec2 toA = cell - vec2(0.0, -Pole * 0.5), toB = cell - vec2(0.0, Pole * 0.5);
        float field = atan(toA.x, toA.y) - atan(toB.x, toB.y); // the same all along a line of the field
        float grain = billows(vec2(across, along) * 1.7);
        float ridge = 0.5 + 0.5 * cos(field * 16.0 + (grain - 0.5) * 2.4);
        float crawl = 0.5 + 0.5 * sin((along / 9.0 + time * 1.5) * PI);
        float border = line(abs(beside) - inTrack.w + 0.3, 0.3, pixel.x);
        albedo = mix(albedo, vec3(0.020, 0.018, 0.024) * (0.5 + 1.2 * ridge * grain), inside);
        roughness = mix(roughness, 0.42 + 0.4 * (1.0 - ridge), inside);
        glow = mix(glow, vec3(0.85, 0.06, 0.75) * ((1.0 - smoothstep(0.0, 0.35, ridge)) * mix(0.35, 0.25 + 0.75 * crawl, coarse) + 1.3 * border), inside);
    } else if (inTrack.w > 0.0 && inTrack.y < 0.0) {
        // Fire below a crust that breaks up again and again. Bright edges and ends: where it starts must be clear from afar.
        float time = scene.haze.w;
        float inside = clamp((inTrack.w - abs(across - inTrack.z)) / pixel.x + 0.5, 0.0, 1.0) * -inTrack.y;
        vec2 place = vec2(across, along) * 0.24;
        vec2 push = vec2(billows(place * 0.6 + time * 0.13), billows(place * 0.6 + 5.2 - time * 0.11)) - 0.5;
        float veins = 1.0 - abs(2.0 * billows(place + push * 1.8 + vec2(0.0, time * 0.10)) - 1.0);
        float heat = smoothstep(0.80, 1.0, veins) * (0.4 + 0.9 * billows(place * 0.35 - time * 0.21));
        float rim = line(abs(across - inTrack.z) - inTrack.w + 0.35, 0.3, pixel.x) + line(inTrack.y + 0.5, 0.35, fwidth(inTrack.y) + 1e-4);
        albedo = mix(albedo, vec3(0.035, 0.012, 0.008), inside);
        roughness = mix(roughness, 0.9, inside);
        glow = mix(glow, vec3(0.16, 0.012, 0.003) + vec3(1.9, 0.62, 0.05) * heat + vec3(1.6, 0.50, 0.03) * min(rim, 1.0), inside);
    } else if (inTrack.w > 0.0) {
        // recharge strip: a green lane with chevrons in driving direction
        float beside = across - inTrack.z, inside = clamp((inTrack.w - abs(beside)) / pixel.x + 0.5, 0.0, 1.0);
        float chevron = line(repeat(along + abs(beside) * 0.8, 6.0), 0.8, pixel.x + pixel.y) * step(abs(beside), inTrack.w - 0.7);
        float border = line(abs(beside) - inTrack.w + 0.2, 0.2, pixel.x);
        albedo = mix(albedo, vec3(0.02, 0.10, 0.06), inside);
        glow = mix(glow, vec3(0.05, 1.0, 0.35) * (0.10 + 0.9 * mix(0.27, chevron, coarse) + 1.8 * border), inside);
    }
    // chequered start line
    float start = step(abs(along - 2.0), 2.0);
    float cheque = mod(floor(along) + floor(across + 100.0), 2.0);
    albedo = mix(albedo, vec3(mix(0.02, 0.85, cheque)), start * paint);

    vec3 up = normalize(inNormal);
    vec3 dx = dFdx(inPosition), dy = dFdy(inPosition);
    vec2 across2 = vec2(dFdx(across), dFdy(across)), along2 = vec2(dFdx(along), dFdy(along));
    vec3 right = normalize((dx * along2.y - dy * along2.x) * sign(across2.x * along2.y - across2.y * along2.x));
    vec2 tilt = mix(texture(normalMap, uv).xy * 2.0 - 1.0, vec2(groove, 0.0), snow);
    vec3 n = normalize(right * tilt.x + cross(right, up) * -tilt.y + up * sqrt(max(1.0 - dot(tilt, tilt), 0.0)));
    // paint, snow, and embers cover the metal
    metallic *= 1.0 - max(max(dash, tick) * paint, max(snow, inTrack.w > 0.0 ? 1.0 - smoothstep(inTrack.w - 0.1, inTrack.w, abs(across - inTrack.z)) : 0.0));
    // rain leaves a film of water, and puddles where the road is worn. Where it hangs upside down or leads below the ground,
    // it stays dry.
    float wet = material.metallicRoughness.w * smoothstep(0.35, 0.9, up.y) * smoothstep(-6.0, 0.0, inPosition.y), puddle = 0.0;
    if (wet > 0.0) {
        puddle = wet * smoothstep(0.46, 0.60, billows(vec2(across * 0.11, along * 0.035), 4));
        albedo *= 1.0 - 0.35 * wet;
        roughness = mix(roughness, 0.16, puddle);
        n = normalize(mix(n, up, puddle * 0.94));
    }
    // far away, there are no shadows, but a closed tube still is in its own
    float sun = sunVisibility(shadowMap, inPosition, up) * (isRoad ? 1.0 : shadowReach(inPosition));
    vec3 color = shade(inPosition, n, albedo, metallic, roughness, orm.r, sun);
    color += lampLight(inPosition, n, albedo, metallic, roughness);
    if (wet > 0.0) {
        vec3 v = normalize(scene.eye.xyz - inPosition), mirrored = reflect(-v, normalize(mix(n, up, 0.6)));
        float fresnel = 0.02 + 0.98 * pow(1.0 - max(dot(up, v), 0.0), 5.0);
        color = mix(color, storm(mirrored), fresnel * mix(0.30 * wet, 0.95, puddle) * smoothstep(-0.02, 0.04, mirrored.y));
    }
    outColor = vec4(applyHaze(color + glow, inPosition), nearness(inPosition));
}
