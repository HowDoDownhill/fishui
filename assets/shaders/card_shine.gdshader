shader_type canvas_item;

// Light on a glass card: a slanted glint that crosses once, and a faint gloss that stays while the
// card is selected or under the mouse. It only draws white over what is there, so it reads no screen
// texture and costs next to nothing.

// Where the glint is, from 0 (off the top left corner) to 1 (off the bottom right corner).
uniform float sweep : hint_range(0.0, 1.0) = 0.0;
// How much of the resting gloss shows.
uniform float gloss : hint_range(0.0, 1.0) = 0.0;
// The card's size and corner radius in canvas units.
uniform vec2 card_size = vec2(300.0, 450.0);
uniform float corner_radius = 12.0;
uniform float glint_strength : hint_range(0.0, 1.0) = 0.62;
uniform float gloss_strength : hint_range(0.0, 1.0) = 0.10;

// Distance inwards from the card's rounded edge.
float edge_distance(vec2 p) {
    vec2 q = abs(p - card_size * 0.5) - card_size * 0.5 + corner_radius;
    return corner_radius - length(max(q, 0.0)) - min(max(q.x, q.y), 0.0);
}

float band(float at, float center, float width) {
    float d = (at - center) / width;
    return exp(-d * d);
}

void fragment() {
    vec2 p = UV * card_size;
    // The same slant on every card shape: measured in canvas units, then scaled to 0..1.
    float slant = 0.45;
    float at = (p.x + p.y * slant) / (card_size.x + card_size.y * slant);
    float center = mix(-0.35, 1.35, sweep);

    // A broad soft band with a thin bright line trailing it, as a bevelled pane reflects.
    float glint = band(at, center, 0.11) * 0.75 + band(at, center - 0.19, 0.025) * 0.45;

    float rim = 1.0 - smoothstep(0.5, 3.0, edge_distance(p));
    float rest = (1.0 - smoothstep(0.0, 0.62, at)) * gloss_strength + rim * 0.22 * (1.0 - at * 0.7);

    float light = glint * glint_strength * (1.0 + rim * 0.9) + rest * gloss;
    COLOR = vec4(1.0, 1.0, 1.0, clamp(light, 0.0, 0.85) * COLOR.a);
}
