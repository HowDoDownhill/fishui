shader_type canvas_item;

// Snow: flakes at three depths, the nearest large and out of focus.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const int DEPTHS = 3;

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    float air = texture(noise_map, p * 0.2 + vec2(t * 0.003, -t * 0.002)).r;
    vec3 col = mix(mix(bg_color.rgb, secondary_color.rgb, mix(0.42, 0.55, light)), mix(bg_color.rgb, primary_color.rgb, 0.8), smoothstep(0.0, 1.0, UV.y));
    col = mix(col, bg_color.rgb, smoothstep(0.4, 0.8, air) * 0.4);
    col = settle(col, light);

    vec3 flake = mix(mix(accent_color.rgb, vec3(1.0), 0.72), vec3(1.0), light);
    for (int i = 0; i < DEPTHS; i++) {
        float z = float(i);
        float cells = 14.0 - z * 4.6;
        vec2 g = vec2(p.x + 0.03 * sin(t * 0.32 + z * 1.7 + p.y * 3.0) + t * 0.004 * z, p.y - t * (0.026 + 0.022 * z)) * cells;
        vec3 h = hash32(floor(g) + z * 19.0);
        float pixel = window.y * scale * cells;
        float radius = max(0.05 + 0.035 * h.x, pixel * 1.1);
        // The nearest flakes are soft discs, the far ones sharp points.
        float inner = radius * mix(0.35, 0.05, z / float(DEPTHS - 1));
        // Two flakes from one set of random numbers, in opposite corners of the cell.
        vec2 at = fract(g);
        float near = length(at - vec2(0.12, 0.12) - 0.36 * h.xy);
        float other = length(at - vec2(0.88, 0.88) + 0.36 * h.zx);
        float body = 1.0 - smoothstep(inner, radius, min(h.z > 0.42 ? near : 1.0, h.y > 0.42 ? other : 1.0));
        float strength = mix(0.72, 0.34, z / float(DEPTHS - 1));
        col = mix(col, flake, body * strength * mix(1.0, 1.25, light));
    }

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
