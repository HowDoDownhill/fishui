shader_type canvas_item;

// Panel of the Neon and Outline styles: one colour with the background showing through it. It reads no
// screen texture, so it is as cheap as a flat panel. The names match mica_panel.gdshader.

uniform vec4 mix_color : source_color = vec4(0.0, 0.0, 0.0, 0.5);
uniform float luminosity_floor : hint_range(0.0, 1.0) = 0.0;
// 1 for a panel over other content, which is nearly solid so the text under it does not show.
instance uniform float floating : hint_range(0.0, 1.0) = 0.0;

void fragment() {
    COLOR = vec4(mix_color.rgb, mix(mix_color.a, 0.97, floating) * COLOR.a);
}
