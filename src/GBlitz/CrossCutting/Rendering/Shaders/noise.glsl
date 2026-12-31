// Random patterns, for every kind of shader.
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
