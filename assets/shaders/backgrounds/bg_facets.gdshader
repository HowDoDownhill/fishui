shader_type canvas_item;

// Facets: cut glass seen close up. Each facet keeps its own tilt to the light as the cuts drift.

#include "res://addons/fishui/assets/shaders/backgrounds/bg_common.gdshaderinc"
#include "res://addons/fishui/assets/shaders/backgrounds/bg_shapes.gdshaderinc"

void fragment() {
    float light = light_palette();
    vec2 window = window_shape(UV);
    vec2 p = vec2(UV.x * window.x, UV.y) * scale;
    float t = shape_time(TIME);

    vec2 q = p * 4.4;
    vec2 cell = floor(q);
    vec2 at = fract(q);
    float first = 9.0;
    float second = 9.0;
    vec2 to_first = vec2(0.0);
    vec2 to_second = vec2(0.0);
    vec2 id = vec2(0.0);
    for (int y = -1; y <= 1; y++) {
        for (int x = -1; x <= 1; x++) {
            vec2 step_to = vec2(float(x), float(y));
            vec3 h = hash32(cell + step_to);
            vec2 away = step_to + 0.5 + 0.40 * sin(t * 0.13 + 6.2832 * h.xy) - at;
            float d = dot(away, away);
            if (d < first) {
                second = first;
                to_second = to_first;
                first = d;
                to_first = away;
                id = cell + step_to;
            } else if (d < second) {
                second = d;
                to_second = away;
            }
        }
    }
    vec3 h = hash32(id + 5.0);
    // The true distance to the cut between this facet and the next.
    float cut = dot((to_first + to_second) * 0.5, normalize(to_second - to_first + 0.00001));

    vec3 tone = mix(primary_color.rgb, secondary_color.rgb, clamp(UV.x * 0.6 + h.x * 0.6 - 0.1, 0.0, 1.0));
    vec3 col = mix(bg_color.rgb, tone, 0.22 + 0.55 * h.y);
    // A facet is flat, so its light changes evenly from one side to the other, along its own tilt.
    vec2 tilt = normalize(h.xz - 0.5 + 0.00001);
    float sheen = dot(to_first, tilt);
    col *= 1.0 + sheen * mix(0.45, 0.07, light);
    col = settle(col, light);

    float pixel = window.y * scale * 4.4;
    float lit = dot(normalize(to_second - to_first + 0.00001), vec2(-0.6, -0.8));
    float edge = 1.0 - smoothstep(pixel, pixel * 2.5 + 0.012, cut);
    vec3 glint = mix(mix(accent_color.rgb, vec3(1.0), 0.3), vec3(1.0), light);
    col = mix(col, glint, edge * (0.10 + 0.22 * max(lit, 0.0)) * mix(1.0, 2.2, light));
    // Now and then a facet turns through the light.
    float flash = pow(0.5 + 0.5 * sin(t * (0.18 + 0.2 * h.y) + h.z * 6.2832), 24.0);
    col = mix(col, glint, flash * mix(0.12, 0.25, light) * (0.6 + sheen));

    COLOR = vec4(finish(col, UV, FRAGCOORD.xy, TIME), 1.0);
}
