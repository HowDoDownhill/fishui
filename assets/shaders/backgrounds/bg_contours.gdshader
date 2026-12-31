shader_type canvas_item;

// Contours: the height lines of a map whose hills rise and sink slowly. Every fourth line is heavier.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

const float LINES = 13.0;

// Smooth to the second derivative, so the lines have no kinks where two noise cells meet.
float hills(vec2 x) {
    vec2 i = floor(x);
    vec2 f = fract(x);
    vec2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    return mix(mix(hash12(i), hash12(i + vec2(1.0, 0.0)), u.x),
               mix(hash12(i + vec2(0.0, 1.0)), hash12(i + vec2(1.0, 1.0)), u.x), u.y);
}

// The two layers of hills lie at an angle to the window and each other, which hides their square cells.
const mat2 TURN = mat2(vec2(0.848, 0.530), vec2(-0.530, 0.848));

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    float height = (hills(TURN * p * 1.9 + t * vec2(0.022, 0.013)) * 0.66 + hills(p * TURN * 3.6 + vec2(11.0, 4.0) - t * vec2(0.012, 0.02)) * 0.34) * LINES;
    float slope = max(fwidth(height), 0.0001);
    float nearest = floor(height + 0.5);
    float pixels = abs(height - nearest) / slope;
    float major = 1.0 - step(0.5, mod(nearest, 4.0));
    // The line's width in pixels follows the window, so it looks the same on every screen.
    float unit = max(1.0, 0.00093 / window.y);
    float half_width = (0.45 + 0.55 * major) * unit;
    // On a nearly flat top one line would spread into a blot.
    float line = (1.0 - smoothstep(half_width, half_width + 1.0, pixels)) * smoothstep(0.0, 0.012, slope / unit);

    float rise = clamp(height / LINES, 0.0, 1.0);
    vec3 ground = mix(primary_color.rgb, secondary_color.rgb, smoothstep(0.25, 0.75, rise));
    vec3 col = mix(bg_color.rgb, ground, mix(0.12, 0.62, floor(height) / LINES));
    col = settle(col, light);
    vec3 ink = mix(mix(ground * 1.5, accent_color.rgb, 0.45), accent_color.rgb * 0.85, light);
    col = mix(col, ink, line * (0.34 + 0.30 * major));

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
