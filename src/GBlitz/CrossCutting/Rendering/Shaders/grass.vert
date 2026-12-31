#version 450
#extension GL_GOOGLE_include_directive : require
#include "noise.glsl"
#include "prairie.glsl"
layout(location = 0) in vec3 inPosition; // where in its patch the blade grows (X, Z: 0 to 1), and how far up this corner is (Y: 0 or 1)
layout(location = 1) in vec3 inNormal;   // the way it leans by itself (X, Z)
layout(location = 2) in vec4 inTangent;  // width, height, a random number, and which side this corner is on: -1 to 1
layout(location = 3) in vec2 inUv;       // how far away it can be seen (X), and how much it turns away from the camera (Y)
// Not matrices, but patches of ground: [0] is a corner (X, Z) and the size, [1] the height at all four corners (none, X, Z,
// both), and the last number is 0 for unused ones.
layout(std430, set = 0, binding = 0) readonly buffer Instances { mat4 patches[]; };
layout(set = 1, binding = 0) uniform View {
    mat4 viewProjection;
    vec4 ground;
    vec4 eye; // w: seconds
};
layout(location = 0) centroid out vec3 outPosition;
layout(location = 1) flat out vec3 outNormal; // of the ground
layout(location = 2) flat out vec4 outGrowth; // where it grows (X, Z), how lush it is, and how much the wind bends it
layout(location = 3) centroid out vec3 outBlade; // how far up, a random number, how much it differs from the ground

void main() {
    mat4 ground = patches[gl_InstanceIndex];
    gl_Position = vec4(0.0, 0.0, 0.0, 1.0); // a blade without any size, unless there is more to it
    outPosition = outNormal = outBlade = vec3(0.0);
    outGrowth = vec4(0.0);
    if (ground[3].w == 0.0) return;

    // every patch is the same, so they are turned and mirrored
    vec2 low = ground[0].xy, at = inPosition.xz;
    float size = ground[0].z, turn = hash(floor(low / size + 0.5)) * 8.0;
    if (mod(turn, 2.0) >= 1.0) at.x = 1.0 - at.x;
    if (mod(turn, 4.0) >= 2.0) at.y = 1.0 - at.y;
    if (turn >= 4.0) at = at.yx;

    // the ground consists of two triangles
    vec4 h = ground[1];
    vec2 slope = at.y > at.x ? vec2(h.w - h.z, h.z - h.x) : vec2(h.y - h.x, h.w - h.y);
    vec3 root = vec3(low.x + at.x * size, h.x + dot(slope, at), low.y + at.y * size);
    float far = distance(root, eye.xyz), away = smoothstep(0.6 * inUv.x, inUv.x, far);
    if (away >= 1.0) return;

    float random = inTangent.z;
    vec3 n = normalize(vec3(-slope.x, size, -slope.y));
    float cover = (1.0 - 0.95 * bareAt(root.xz)) * (1.0 - puddleAt(root.xz)) * smoothstep(0.80, 0.93, n.y);
    float grown = smoothstep(random * 0.8, random * 0.8 + 0.2, cover) * (1.0 - away);
    if (grown <= 0.02) return;

    float lush = lushAt(root.xz), gust = gustAt(root.xz, eye.w);
    float up = inPosition.y, height = inTangent.y * grown * mix(0.75, 1.0, lush);
    float flutter = sin(eye.w * (5.0 + 3.0 * random) + random * 40.0 + root.x * 0.7) * (0.05 + 0.10 * gust);
    vec2 lean = inNormal.xz * 0.35 + WindWay * (0.15 + 0.75 * gust + flutter);
    // it turns towards the camera, but not quite: that needs far fewer blades than if some were only seen from their edge
    vec2 view = normalize(root.xz - eye.xz + 1e-3);
    vec2 side = normalize(vec2(-view.y, view.x) + view * inUv.y);
    // the fewer there are, the wider
    float width = inTangent.x * inTangent.w * (1.0 + far / 26.0) * min(grown * 2.0, 1.0);
    vec3 place = root + vec3(side.x * width, 0.0, side.y * width);
    place += up * height * vec3(lean.x, 1.0 - 0.35 * dot(lean, lean), lean.y);

    outPosition = place;
    outNormal = n;
    outGrowth = vec4(root.xz, lush, gust);
    outBlade = vec3(up, random, 1.0 - away);
    gl_Position = viewProjection * vec4(place, 1.0);
}
