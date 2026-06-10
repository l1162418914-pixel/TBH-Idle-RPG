shader_type canvas_item;
render_mode unshaded;

uniform bool hovered = false;
uniform float outline_px : hint_range(0.0, 4.0, 1.0) = 1.0;
uniform vec4 outline_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);

void fragment() {
	vec4 base = COLOR * texture(TEXTURE, UV);
	if (!hovered) {
		COLOR = base;
		return;
	}

	vec2 px = TEXTURE_PIXEL_SIZE * outline_px;
	float a = texture(TEXTURE, UV).a;
	if (a < 0.05) {
		a = base.a;
	}
	float max_a = a;
	max_a = max(max_a, texture(TEXTURE, UV + vec2(px.x, 0.0)).a);
	max_a = max(max_a, texture(TEXTURE, UV + vec2(-px.x, 0.0)).a);
	max_a = max(max_a, texture(TEXTURE, UV + vec2(0.0, px.y)).a);
	max_a = max(max_a, texture(TEXTURE, UV + vec2(0.0, -px.y)).a);

	if (a < 0.5 && max_a > 0.5) {
		COLOR = outline_color;
	} else if (a < 0.05) {
		float edge = min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y));
		if (edge < outline_px * TEXTURE_PIXEL_SIZE.x * 2.0) {
			COLOR = outline_color;
		} else {
			COLOR = vec4(0.0);
		}
	} else {
		COLOR = base;
	}
}
