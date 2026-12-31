shader_type canvas_item;

// Light on crystal: a bright rim all the way round, brightest along the top, a glow gathered along the
// foot, and on cards and buttons a reflection that slides over as they lift. It only draws white and
// black over what is there, so it reads no screen texture.

uniform vec2 box_size = vec2(800.0, 600.0);
uniform float corner_radius = 22.0;
uniform float wash_strength : hint_range(0.0, 1.0) = 1.0;
uniform float edge_strength : hint_range(0.0, 1.0) = 1.0;
uniform float rim : hint_range(0.0, 1.0) = 0.30;
uniform float top_edge : hint_range(0.0, 1.0) = 0.55;
uniform float foot_glow : hint_range(0.0, 1.0) = 0.16;
// The height of the glow along the foot, in canvas units.
uniform float foot_height = 46.0;
uniform float shine : hint_range(0.0, 1.0) = 0.0;
uniform float lift : hint_range(0.0, 1.0) = 1.0;
// A dark hairline outside the rim, which a white rim needs on a light palette.
uniform float hairline : hint_range(0.0, 1.0) = 0.0;

float edge_distance(vec2 p) {
    vec2 q = abs(p - box_size * 0.5) - box_size * 0.5 + corner_radius;
    return corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
}

void fragment() {
    vec2 p = UV * box_size;
    float inwards = edge_distance(p);
    float pixel = max(fwidth(p.x), 0.0001);
    float inside = clamp(inwards / pixel + 0.5, 0.0, 1.0);

    // Where the edge faces: 1 along the top, 0 along the foot.
    float up = 1.0 - UV.y;
    float line = 1.0 - smoothstep(0.6, 2.2, inwards);
    // Light spills in from the edge a little, as it does in a thick pane.
    float spill = exp(-max(inwards, 0.0) / 5.0);
    float edge = line * (rim + top_edge * smoothstep(0.55, 1.0, up) * smoothstep(-0.1, 0.25, 1.0 - abs(UV.x - 0.42) * 1.6));
    edge += spill * rim * 0.32;

    float height = min(foot_height, box_size.y * 0.6);
    float foot = pow(clamp(1.0 - (box_size.y - p.y) / height, 0.0, 1.0), 2.0) * foot_glow;
    foot *= 1.0 - 0.75 * pow(abs(UV.x - 0.5) * 2.0, 2.0);
    float crown = pow(clamp(1.0 - p.y / min(150.0, box_size.y), 0.0, 1.0), 2.0) * foot_glow * 0.45;

    float reach = min(box_size.x, box_size.y * 3.2);
    float at = (p.x + p.y * 0.55) / reach;
    float end = mix(0.45, 0.95, lift);
    float slide = (1.0 - smoothstep(end - 0.05, end + 0.05, at)) * mix(1.0, 0.3, clamp(at / end, 0.0, 1.0)) * shine * mix(0.65, 1.0, lift);

    float dark = hairline * (1.0 - smoothstep(0.0, 1.2, inwards)) * edge_strength;
    float light = 1.0 - (1.0 - clamp(edge, 0.0, 1.0) * edge_strength) * (1.0 - (foot + crown) * wash_strength) * (1.0 - slide * wash_strength);
    float alpha = 1.0 - (1.0 - dark) * (1.0 - light);
    COLOR = vec4(vec3(light / max(alpha, 0.0001)), alpha * inside * COLOR.a);
}
