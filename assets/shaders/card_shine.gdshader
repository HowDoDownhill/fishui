shader_type canvas_item;

// Light resting on a glass card's top left corner. When the card lifts, the reflection slides
// further over the card and brightens a little, as if the card had tilted. It only draws white over
// what is there, so it reads no screen texture and costs next to nothing.

// 0 while the card rests, 1 while it is selected or under the mouse.
uniform float lift : hint_range(0.0, 1.0) = 0.0;
// The card's size and corner radius in canvas units.
uniform vec2 card_size = vec2(300.0, 450.0);
uniform float corner_radius = 12.0;
uniform float rest_strength : hint_range(0.0, 1.0) = 0.24;
uniform float lifted_strength : hint_range(0.0, 1.0) = 0.44;

// Distance inwards from the card's rounded edge.
float edge_distance(vec2 p) {
    vec2 q = abs(p - card_size * 0.5) - card_size * 0.5 + corner_radius;
    return corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
}

void fragment() {
    vec2 p = UV * card_size;
    // The same slant on every card shape: measured in canvas units, then scaled by the width.
    float at = (p.x + p.y * 0.55) / card_size.x;
    float edge = mix(0.62, 0.92, lift);

    // The reflection is brightest at the corner and ends at a slanted line.
    float inside = 1.0 - smoothstep(edge - 0.03, edge + 0.03, at);
    float falloff = mix(1.0, 0.45, clamp(at / edge, 0.0, 1.0));
    float light = inside * falloff * mix(rest_strength, lifted_strength, lift);

    // A thin bright line along the card's edge, fading away from the lit corner.
    float rim = 1.0 - smoothstep(0.5, 2.5, edge_distance(p));
    light += rim * (1.0 - smoothstep(0.0, 1.4, at)) * mix(0.18, 0.38, lift);

    COLOR = vec4(1.0, 1.0, 1.0, clamp(light, 0.0, 0.85) * COLOR.a);
}
