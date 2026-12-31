shader_type canvas_item;

// Nebula: lit clouds of gas folding into each other, with dark dust and a few stars.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec2 fold = texture(noise_map, p * 0.20 + vec2(t * 0.0016, -t * 0.0011)).rg - 0.5;
    float gas = texture(noise_map, p * 0.21 + fold * 0.24 + vec2(0.0, t * 0.0012)).r;
    float glow = texture(noise_map, p * 0.26 - fold.yx * 0.30 + vec2(0.37, 0.61)).g;
    float dust = texture(noise_map, p * 0.42 + fold * 0.45 + vec2(0.71, 0.13)).r;

    vec3 first = primary_color.rgb * mix(1.6, 0.86, light);
    vec3 second = secondary_color.rgb * mix(1.4, 0.92, light);
    vec3 col = mix(bg_color.rgb, first, smoothstep(0.24, 0.90, gas));
    col = mix(col, second, smoothstep(0.36, 0.92, glow) * 0.9);
    // Where both are bright the gas glows in the accent.
    float heart = smoothstep(0.42, 0.88, gas) * smoothstep(0.42, 0.88, glow);
    col = mix(col, mix(accent_color.rgb, vec3(1.0), light * 0.75), heart * mix(0.35, 0.6, light));
    col = mix(col, bg_color.rgb * mix(0.55, 1.03, light), smoothstep(0.44, 0.88, dust) * 0.7);
    col = settle(col, light);

    float cells = 24.0;
    vec2 g = p * cells + vec2(t * 0.012, 0.0);
    vec3 h = hash32(floor(g));
    float pixel = window.y * scale * cells;
    float core = max(0.05, pixel);
    float star = 1.0 - smoothstep(core * 0.3, core * 1.5, length(fract(g) - 0.2 - 0.6 * h.xy));
    col = mix(col, spark_color(light), star * step(0.88, h.z) * (0.6 + 0.4 * sin(t * (0.4 + h.x) + h.y * 40.0)) * 0.85);

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
