shader_type canvas_item;

// Washes a panel with the average colour of an artwork. The artwork is read in the vertex stage, a
// few dozen taps at each corner of the panel, so the wash itself costs one flat colour per pixel.

uniform vec2 panel_size = vec2(800.0, 600.0);
uniform float corner_radius = 14.0;
uniform sampler2D from_art : source_color, filter_linear, repeat_disable;
uniform sampler2D to_art : source_color, filter_linear, repeat_disable;
uniform float from_amount : hint_range(0.0, 1.0) = 0.0;
uniform float to_amount : hint_range(0.0, 1.0) = 0.0;
uniform float blend : hint_range(0.0, 1.0) = 1.0;
uniform float strength : hint_range(0.0, 1.0) = 0.11;

const int TAPS = 6;

varying flat vec4 wash;

float edge_distance(vec2 p) {
    vec2 q = abs(p - panel_size * 0.5) - panel_size * 0.5 + corner_radius;
    return corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
}

// The hue at full brightness, with an alpha that fades out for artwork that is close to grey.
vec4 hue_of(vec3 average) {
    float high = max(average.r, max(average.g, average.b));
    float low = min(average.r, min(average.g, average.b));
    float saturation = (high - low) / max(high, 0.001);
    return vec4(average / max(high, 0.001), smoothstep(0.03, 0.3, saturation));
}

void vertex() {
    vec3 from_sum = vec3(0.0);
    vec3 to_sum = vec3(0.0);
    for (int y = 0; y < TAPS; y++) {
        for (int x = 0; x < TAPS; x++) {
            vec2 at = (vec2(float(x), float(y)) + 0.5) / float(TAPS);
            from_sum += textureLod(from_art, at, 0.0).rgb;
            to_sum += textureLod(to_art, at, 0.0).rgb;
        }
    }
    float count = float(TAPS * TAPS);
    vec4 from_hue = hue_of(from_sum / count);
    vec4 to_hue = hue_of(to_sum / count);
    from_hue.a *= from_amount;
    to_hue.a *= to_amount;
    float amount = mix(from_hue.a, to_hue.a, blend);
    vec3 tint = mix(from_hue.rgb * from_hue.a, to_hue.rgb * to_hue.a, blend) / max(amount, 0.0001);
    wash = vec4(tint, amount);
}

void fragment() {
    vec2 p = UV * panel_size;
    float inside = clamp(edge_distance(p) / max(fwidth(p.x), 0.0001) + 0.5, 0.0, 1.0);
    COLOR = vec4(wash.rgb, wash.a * strength * (1.0 - 0.6 * UV.y) * inside * COLOR.a);
}
