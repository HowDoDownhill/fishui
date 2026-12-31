shader_type canvas_item;

// The edge of the Neon, Outline and Retro styles: a crisp line inside a box, with an optional glow
// falling inwards from it. The line can draw itself around the box from the top left corner.

uniform vec2 box_size = vec2(800.0, 600.0);
uniform float corner_radius = 0.0;
uniform float wash_strength : hint_range(0.0, 1.0) = 1.0;
uniform float edge_strength : hint_range(0.0, 1.0) = 1.0;
uniform vec4 line_color : source_color = vec4(1.0);
uniform float line_width = 1.0;
// How far the middle of the line goes toward white, as in a lit tube.
uniform float core : hint_range(0.0, 1.0) = 0.0;
uniform vec4 glow_color : source_color = vec4(1.0, 1.0, 1.0, 0.0);
uniform float glow_reach = 14.0;
// How much of the line is drawn, and the brightness of its moving end.
uniform float drawn : hint_range(0.0, 1.0) = 1.0;
uniform float head : hint_range(0.0, 1.0) = 0.0;

float edge_distance(vec2 p) {
    vec2 q = abs(p - box_size * 0.5) - box_size * 0.5 + corner_radius;
    return corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
}

void fragment() {
    vec2 p = UV * box_size;
    float inwards = edge_distance(p);
    float pixel = max(fwidth(p.x), 0.0001);
    float inside = clamp(inwards / pixel + 0.5, 0.0, 1.0);

    // Never thinner than a pixel, so a fine line survives a small interface size.
    float width = max(line_width, pixel);
    float line = clamp((width - inwards) / pixel + 0.5, 0.0, 1.0) * edge_strength;

    // Both ways round from the top left corner, meeting at the bottom right.
    float around = (UV.x * box_size.x + UV.y * box_size.y) / (box_size.x + box_size.y);
    float shown = 1.0 - smoothstep(drawn * 1.04 - 0.02, drawn * 1.04, around);
    float spot = exp(-abs(around - drawn) * 14.0) * head * (1.0 - drawn);

    float middle = 1.0 - abs(inwards / width * 2.0 - 1.0);
    vec3 color = mix(line_color.rgb, vec3(1.0), clamp(core * smoothstep(0.0, 1.0, middle) + spot, 0.0, 1.0));
    float line_alpha = line * line_color.a * shown;

    float glow = exp(-max(inwards, 0.0) / max(glow_reach, 0.001) * 2.2) * glow_color.a * wash_strength * mix(0.35, 1.0, shown);
    float alpha = 1.0 - (1.0 - line_alpha) * (1.0 - glow);
    vec3 mixed = (color * line_alpha + glow_color.rgb * glow * (1.0 - line_alpha)) / max(alpha, 0.0001);
    COLOR = vec4(mixed, alpha * inside * COLOR.a);
}
