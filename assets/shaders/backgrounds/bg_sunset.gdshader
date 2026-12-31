shader_type canvas_item;

// Sunset: a banded sun going down over a lattice that runs to the horizon.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const float HORIZON = 0.56;
const float SUN_RADIUS = 0.2;

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec2 at = vec2(p.x / scale - window.x * 0.5, UV.y);
    vec3 hot = mix(secondary_color.rgb, accent_color.rgb, 0.5);

    // The sky warms toward the horizon.
    float down = clamp(at.y / HORIZON, 0.0, 1.0);
    vec3 col = mix(bg_color.rgb, mix(primary_color.rgb * 1.35, secondary_color.rgb, light * 0.7), down * down);
    vec2 to_sun = vec2(at.x, at.y - 0.38);
    float reach = length(to_sun);
    col = mix(col, hot, exp(-reach * reach * 11.0) * mix(0.42, 0.35, light));

    // The bands grow toward the foot of the sun and drift down.
    float sink = to_sun.y / SUN_RADIUS;
    float band = fract(to_sun.y * 25.0 - t * 0.09);
    float open = clamp(sink * 0.62 + 0.12, 0.0, 0.8);
    float soft = window.y * 25.0;
    float bars = smoothstep(open - soft, open + soft, band) * (1.0 - smoothstep(1.0 - soft * 2.0, 1.0, band) * step(0.001, open));
    float sun = (1.0 - smoothstep(SUN_RADIUS - window.y, SUN_RADIUS + window.y, reach)) * mix(1.0, bars, step(-0.15, sink));
    vec3 vivid = primary_color.rgb / max(max(primary_color.r, max(primary_color.g, primary_color.b)), 0.001);
    vec3 top = mix(mix(vivid, vec3(1.0, 0.84, 0.52), 0.6), mix(accent_color.rgb, vec3(1.0), 0.45), light);
    vec3 foot = mix(mix(vivid * 0.8, vec3(0.80, 0.18, 0.36), 0.45), mix(accent_color.rgb, vec3(0.96, 0.62, 0.66), 0.45), light);
    col = mix(col, mix(top, foot, smoothstep(-0.9, 0.9, sink)) * mix(0.74, 1.0, light), sun);

    if (at.y > HORIZON) {
        // The lattice in perspective. Its lines fade out before they are thinner than a pixel.
        float z = 1.0 / (at.y - HORIZON + 0.012);
        vec2 g = vec2(at.x * z * 0.75 + 0.5, z * 0.55 + t * 0.22) * scale;
        vec2 wide = vec2(z * 0.75, z * z * 0.55) * window.y * scale;
        vec2 e = 0.5 - abs(fract(g) - 0.5);
        vec2 lines = 1.0 - smoothstep(wide * 0.5 + 0.008, wide * 1.6 + 0.016, e);
        lines *= 1.0 - smoothstep(0.08, 0.28, wide);
        vec2 bloom = exp(-e * 9.0) * 0.16 * (1.0 - smoothstep(0.08, 0.28, wide));
        float lattice = max(max(lines.x, lines.y), max(bloom.x, bloom.y));
        vec3 ground = bg_color.rgb * mix(0.7, 0.97, light);
        // The sun's light lies on the ground below it.
        ground = mix(ground, hot, exp(-at.x * at.x * 14.0) * exp(-(at.y - HORIZON) * 9.0) * mix(0.35, 0.3, light));
        vec3 wire = mix(mix(secondary_color.rgb * 1.6, accent_color.rgb, 0.45), mix(accent_color.rgb, secondary_color.rgb, 0.45), light);
        col = mix(ground, wire, lattice * exp(-z * 0.03) * mix(0.72, 0.8, light));
    }
    col = mix(col, mix(accent_color.rgb, vec3(1.0), light), exp(-abs(at.y - HORIZON) * 70.0) * 0.4);

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
