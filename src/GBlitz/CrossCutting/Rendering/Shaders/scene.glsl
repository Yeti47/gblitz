// Shared by every shader that is lit by the scene. Colours are linear HDR.
layout(set = 3, binding = 0) uniform Scene {
    mat4 shadowMatrix;   // world -> shadow map clip space
    mat4 inverseViewProjection;
    vec4 eye;
    vec4 sunDirection;   // towards the sun
    vec4 sunColor;
    vec4 shadowTexel;    // x: 1 / shadow map size, y: world size of one shadow texel
    vec4 haze;           // x: density per metre, y: distance it starts at, z: how cloudy it is
    vec4 zenith;
    vec4 horizon;
    vec4 below;          // light from below
    vec4 ground;
    vec4 grid;
    vec4 cloud;             // a layer of clouds. x: its base, y: its top, z: density per metre (0: none), w: of the veil on it
    vec4 cloudColor;        // w: the share of the sun that comes through
    vec4 mist;              // likewise, a thin layer on the ground
    vec4 mistColor;         // w: height of the clouds' veil
    vec4 lampCount;      // x
    vec4 lampGroups[4];  // for every four lamps, a sphere around all they reach: centre and radius
    vec4 lamps[32];      // pairs: position and range, colour
} scene;

const float PI = 3.14159265;

// The sky without the ground. Roughness widens the transitions, standing in for a prefiltered cube map.
vec3 skyColor(vec3 dir, float roughness) {
    vec3 sky = mix(scene.horizon.rgb, scene.zenith.rgb, pow(clamp(dir.y, 0.0, 1.0), mix(0.55, 1.0, roughness)));
    float halo = max(dot(dir, scene.sunDirection.xyz), 0.0);
    return sky + scene.sunColor.rgb * pow(halo, mix(90.0, 4.0, roughness)) * mix(0.12, 0.02, roughness);
}

// How much of a layer lies between the eye and a place, or the sky if that is endless: 0 is nothing, 1 hides everything.
float layerCover(vec4 layer, vec3 view, bool isEndless) {
    if (layer.z <= 0.0) return 0.0;
    float from = scene.eye.y, to = isEndless ? (view.y > 0.0 ? 1e6 : -1e6) : from + view.y;
    float inside = abs(clamp(to, layer.x, layer.y) - clamp(from, layer.x, layer.y));
    float slope = abs(view.y) / max(length(view), 1e-4);
    // almost level views stay in the layer for as long as they are
    float way = slope > 1e-3 ? inside / slope : (from > layer.x && from < layer.y ? (isEndless ? 1e6 : length(view)) : 0.0);
    return 1.0 - exp(-way * layer.z);
}

// What is left of the light below them: less, and cooler, because the warm sun stays above.
const vec3 BelowClouds = vec3(0.36, 0.44, 0.56);

// Clouds are bright above, where the sun reaches them, and grey below.
vec3 cloudLight(float altitude) {
    return scene.cloudColor.rgb * mix(BelowClouds, vec3(1.0), smoothstep(scene.cloud.x - 20.0, scene.cloud.y, altitude));
}

// The thin mist on top of the clouds, between the eye and a place. It gets thinner with height, but never quite ends.
float veilCover(vec3 view) {
    if (scene.cloud.w <= 0.0) return 0.0;
    float size = scene.mistColor.w;
    float a = exp(-max(scene.eye.y - scene.cloud.y, 0.0) / size), b = exp(-max(scene.eye.y + view.y - scene.cloud.y, 0.0) / size);
    float way = length(view);
    float mean = abs(view.y) > 1.0 ? abs(a - b) * size / abs(view.y) : a;
    return 1.0 - exp(-min(mean, 1.0) * way * scene.cloud.w);
}

// White in the shade, and golden towards the sun.
vec3 veilColor(vec3 view) {
    float ahead = pow(max(dot(normalize(view), scene.sunDirection.xyz), 0.0), 4.0);
    return mix(scene.horizon.rgb, vec3(dot(scene.horizon.rgb, vec3(0.333))), 0.45) * 1.08 + scene.sunColor.rgb * 0.07 * ahead;
}

vec3 applyVeil(vec3 color, vec3 view) {
    // from inside or below, the clouds hide it
    float above = smoothstep(scene.cloud.y - 20.0, scene.cloud.y + 30.0, scene.eye.y);
    return mix(color, veilColor(view), veilCover(view) * above);
}

vec3 applyLayers(vec3 color, vec3 view, bool isEndless) {
    color = mix(color, scene.mistColor.rgb, layerCover(scene.mist, view, isEndless));
    return mix(color, cloudLight(scene.eye.y), layerCover(scene.cloud, view, isEndless));
}

// Whether the eye is below the clouds: 1 is below, 0 above, or there are none.
float eyeBelowClouds() {
    return scene.cloud.z > 0.0 ? 1.0 - smoothstep(scene.cloud.x, scene.cloud.y, scene.eye.y) : 0.0;
}

// What distant things fade into: the sky at the horizon.
vec3 airColor(vec3 view) {
    return mix(vec3(1.0), BelowClouds * 0.62, eyeBelowClouds()) * skyColor(normalize(vec3(view.x, 0.0, view.z) + 1e-5), 0.0);
}

// Below the clouds, nothing can be seen farther away than this (m). The land has to be larger.
const float SightStart = 700.0, SightEnd = 3300.0;

// How much that limit counts. Inside of the clouds, these already hide everything.
float sightLimit() {
    return scene.cloud.z > 0.0 ? 1.0 - smoothstep(scene.cloud.x - 110.0, scene.cloud.x, scene.eye.y) : 0.0;
}

// Fades distant things into the sky at the horizon.
vec3 applyAir(vec3 color, vec3 position) {
    vec3 view = position - scene.eye.xyz;
    float amount = 1.0 - exp(-max(length(view) - scene.haze.y, 0.0) * scene.haze.x);
    amount = max(amount, sightLimit() * smoothstep(SightStart, SightEnd, length(view.xz)));
    return mix(color, airColor(view), amount);
}

// The sky as seen through a layer of clouds. Below them, it ends in the same air as the land and the clouds do.
vec3 applyLayersToSky(vec3 color, vec3 dir) {
    return mix(applyLayers(color, dir, true), airColor(dir), sightLimit() * smoothstep(0.30, 0.10, dir.y));
}

// Everything that lies between the eye and a place: clouds, mist, and air.
vec3 applyHaze(vec3 color, vec3 position) {
    vec3 view = position - scene.eye.xyz;
    return applyAir(applyVeil(applyLayers(color, view, false), view), position);
}

// What a surface reflects: the sky, and the ground below it.
vec3 environment(vec3 dir, float roughness) {
    float blur = mix(0.02, 0.9, roughness);
    return mix(scene.below.rgb, skyColor(dir, roughness), smoothstep(-blur, blur, dir.y));
}

float hash(vec2 p) { return fract(sin(dot(mod(p, 289.0), vec2(127.1, 311.7))) * 43758.5453); }

// Billows, from 0 to 1. Fewer layers are coarser, and cheaper.
float billows(vec2 p, int layers) {
    float sum = 0.0, weight = 0.5;
    for (int i = 0; i < layers; i++) {
        vec2 cell = floor(p), t = fract(p);
        t = t * t * (3.0 - 2.0 * t);
        sum += weight * mix(mix(hash(cell), hash(cell + vec2(1, 0)), t.x), mix(hash(cell + vec2(0, 1)), hash(cell + 1.0), t.x), t.y);
        p = mat2(1.6, 1.2, -1.2, 1.6) * p; // turned, so that the cells don't show
        weight *= 0.5;
    }
    return sum + weight - 0.015625; // what the layers missing from five would add on average
}
float billows(vec2 p) { return billows(p, 5); }

// Below the clouds, the sun only comes through the gaps between them: pools of light on the land.
float sunBelowClouds(vec3 position) {
    if (scene.cloud.z <= 0.0 || position.y >= scene.cloud.y) return 1.0;
    float up = (scene.cloud.x + scene.cloud.y) * 0.5 - position.y;
    vec2 gap = (position.xz + scene.sunDirection.xz / scene.sunDirection.y * max(up, 0.0)) * 0.0021;
    float light = mix(scene.cloudColor.w, 1.0, smoothstep(0.42, 0.56, billows(gap, 3)));
    return mix(light, 1.0, smoothstep(scene.cloud.x, scene.cloud.y, position.y));
}

float sunVisibility(sampler2DShadow shadowMap, vec3 position, vec3 normal) {
    // turned well away from the sun, a surface is in its own shadow: no need to look
    if (dot(normal, scene.sunDirection.xyz) < -0.2) return 0.0;
    // offset along the normal: hides self-shadowing without detaching contact shadows
    vec4 p = scene.shadowMatrix * vec4(position + normal * scene.shadowTexel.y * 1.5, 1.0);
    vec2 uv = vec2(p.x * 0.5 + 0.5, 0.5 - p.y * 0.5);
    if (any(lessThan(uv, vec2(0.0))) || any(greaterThan(uv, vec2(1.0))) || p.z >= 1.0) return 1.0;
    // four filtered comparisons, spread so that together they soften about as much as nine close ones
    float sum = 0.0;
    for (int y = 0; y <= 1; y++)
        for (int x = 0; x <= 1; x++)
            sum += texture(shadowMap, vec3(uv + (vec2(x, y) * 1.5 - 0.75) * scene.shadowTexel.x, p.z - 0.0005));
    return sum / 4.0;
}

vec3 shade(vec3 position, vec3 n, vec3 albedo, float metallic, float roughness, float ao, float visibility) {
    visibility *= sunBelowClouds(position);
    vec3 v = normalize(scene.eye.xyz - position);
    vec3 l = scene.sunDirection.xyz;
    vec3 h = normalize(v + l);
    float nv = max(dot(n, v), 1e-3), nl = max(dot(n, l), 0.0), nh = max(dot(n, h), 0.0), vh = max(dot(v, h), 0.0);
    vec3 f0 = mix(vec3(0.04), albedo, metallic);
    vec3 diffuse = albedo * (1.0 - metallic);

    // sun: GGX with Smith visibility
    float a = max(roughness * roughness, 0.002), a2 = a * a;
    float d = a2 / (PI * pow(nh * nh * (a2 - 1.0) + 1.0, 2.0));
    float g = 0.5 / (nl * sqrt(nv * nv * (1.0 - a2) + a2) + nv * sqrt(nl * nl * (1.0 - a2) + a2) + 1e-5);
    vec3 f = f0 + (1.0 - f0) * pow(1.0 - vh, 5.0);
    vec3 color = (diffuse / PI * (1.0 - f) + d * g * f) * scene.sunColor.rgb * nl * visibility;

    // sky: split-sum approximation (Karis, "Physically Based Shading on Mobile")
    vec4 r = roughness * vec4(-1.0, -0.0275, -0.572, 0.022) + vec4(1.0, 0.0425, 1.04, -0.04);
    float a004 = min(r.x * r.x, exp2(-9.28 * nv)) * r.x + r.y;
    vec2 ab = vec2(-1.04, 1.04) * a004 + r.zw;
    float specularAo = clamp(pow(nv + ao, exp2(-16.0 * roughness - 1.0)) - 1.0 + ao, 0.0, 1.0);
    color += diffuse * environment(n, 1.0) * ao;
    color += environment(reflect(-v, n), roughness) * (f0 * ab.x + ab.y) * specularAo;
    return color;
}

// Lamps close by. They have no shadows, and fade out completely at the end of their range.
vec3 lampLight(vec3 position, vec3 n, vec3 albedo, float metallic, float roughness) {
    vec3 v = normalize(scene.eye.xyz - position), sum = vec3(0.0);
    vec3 diffuse = albedo * (1.0 - metallic) / PI, f0 = mix(vec3(0.04), albedo, metallic);
    float gloss = 2.0 / max(pow(roughness, 4.0), 0.004);
    int count = int(scene.lampCount.x);
    for (int group = 0; group * 4 < count; group++) {
        vec4 bounds = scene.lampGroups[group];
        vec3 away = bounds.xyz - position;
        if (dot(away, away) >= bounds.w * bounds.w) continue; // none of the four reaches this far
        for (int i = group * 4; i < min(group * 4 + 4, count); i++) {
            vec4 lamp = scene.lamps[i * 2];
            vec3 way = lamp.xyz - position;
            float squared = dot(way, way), end = squared / (lamp.w * lamp.w);
            if (end >= 1.0) continue;
            vec3 l = way / sqrt(squared);
            float facing = dot(n, l);
            if (facing <= 0.0) continue;
            float fade = (1.0 - end) * (1.0 - end) / (1.0 + squared * 0.02);
            float shine = pow(max(dot(n, normalize(l + v)), 0.0), gloss) * (gloss + 8.0) / 25.0;
            sum += scene.lamps[i * 2 + 1].rgb * (diffuse + f0 * shine) * facing * fade;
        }
    }
    return sum;
}

// The scene's alpha channel stores how near a pixel is: 1 / distance, or 0 for the sky. Motion blur reads it. It is
// negative for things that move along with the camera, which have to stay sharp.
float nearness(vec3 position) { return 1.0 / length(position - scene.eye.xyz); }
