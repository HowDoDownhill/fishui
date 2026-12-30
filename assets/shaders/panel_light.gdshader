shader_type canvas_item;

// Light on a glass panel. It only draws white and black over what is there, so it reads no screen
// texture and costs next to nothing.

// The panel's size and corner radius in canvas units.
uniform vec2 panel_size = vec2(800.0, 600.0);
uniform float corner_radius = 14.0;
uniform float wash_strength : hint_range(0.0, 1.0) = 1.0;
uniform float edge_strength : hint_range(0.0, 1.0) = 1.0;
uniform float top_light : hint_range(0.0, 1.0) = 0.045;
uniform float foot_shade : hint_range(0.0, 1.0) = 0.22;

const vec3 EDGE_COLOR = vec3(0.86, 0.94, 1.0);
// How far down a tall panel the light from above reaches.
const float WASH_HEIGHT = 180.0;

// Distance inwards from the panel's rounded edge.
float edge_distance(vec2 p) {
    vec2 q = abs(p - panel_size * 0.5) - panel_size * 0.5 + corner_radius;
    return corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
}

void fragment() {
    vec2 p = UV * panel_size;
    float inwards = edge_distance(p);
    float pixel = max(fwidth(p.x), 0.0001);
    float inside = clamp(inwards / pixel + 0.5, 0.0, 1.0);

    float wash = pow(clamp(1.0 - p.y / min(WASH_HEIGHT, panel_size.y), 0.0, 1.0), 1.5) * top_light * wash_strength;
    float shade = clamp(UV.y - 0.55, 0.0, 1.0) * foot_shade * wash_strength;

    // The edge is brightest at the top left and almost gone at the bottom right.
    float across = UV.x * 0.55 + UV.y * 0.45;
    float width = max(1.5, 1.25 * pixel);
    float line = 1.0 - smoothstep(width - 0.5 * pixel, width + 0.5 * pixel, inwards);
    float edge = line * (0.06 + 0.5 * pow(clamp(1.0 - across * 1.25, 0.0, 1.0), 1.6)) * edge_strength;

    // Shade first, then the wash, then the edge, folded into one colour and one alpha.
    float through = (1.0 - shade) * (1.0 - wash) * (1.0 - edge);
    float alpha = 1.0 - through;
    vec3 premultiplied = vec3(wash) * (1.0 - edge) + EDGE_COLOR * edge;
    COLOR = vec4(premultiplied / max(alpha, 0.0001), alpha * inside * COLOR.a);
}
