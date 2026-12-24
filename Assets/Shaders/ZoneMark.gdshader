shader_type spatial;
render_mode unshaded, blend_premul_alpha, depth_draw_never, depth_test_disabled, cull_front, shadows_disabled, fog_disabled;

#include "res://Assets/Shaders/Effects.gdshaderinc"

// The warning a spell writes on the ground before it strikes: a rim that marks how far it reaches, a band of runes that turns, a figure inside, and a ring that closes in from the rim to the middle as the strike comes near, leaving the ground it has crossed alight. It is drawn as a box and laid onto whatever ground the eye finds inside it.
uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
instance uniform vec4 tint = vec4(1.0, 1.0, 1.0, 0.0);
// How near the strike is, from 0 when the mark appears to 1 when it falls.
instance uniform float age = 0.0;
// The sides of the figure inside (none below three), how far its lines twist into arms, the flash of a strike that just fell, and how much of the mark is left while it goes out.
instance uniform vec4 look = vec4(0.0, 0.0, 0.0, 1.0);

float rune(float turn, float across) {
	float cells = 30.0;
	float cell = floor(turn * cells);
	vec2 inner = vec2((fract(turn * cells) - 0.16) / 0.68, across);

	if (inner.x < 0.0 || inner.x > 1.0 || inner.y < 0.0 || inner.y > 1.0) {
		return 0.0;
	}

	vec2 part = floor(inner * 3.0);
	vec2 within = fract(inner * 3.0) - 0.5;
	float drawn = step(0.4, fx_chance(cell * 7.31 + part.x * 3.17 + part.y * 11.7));
	float upright = step(0.5, fx_chance(cell * 3.77 + part.x * 13.1 + part.y * 5.3));
	float off = mix(abs(within.y), abs(within.x), upright);
	return drawn * (1.0 - smoothstep(0.1, 0.2, off));
}

void fragment() {
	vec3 place = fx_behind(texture(depth_tex, SCREEN_UV).r, SCREEN_UV, INV_PROJECTION_MATRIX, INV_VIEW_MATRIX);
	vec3 local = fx_within(place, MODEL_MATRIX);
	vec2 plane = local.xz * 1.12;
	float reach = length(plane);
	float inside = step(length(local.xz), 1.0) * (1.0 - smoothstep(0.6, 1.0, abs(local.y))) * fx_level(place);
	float haze = exp(-distance(place, CAMERA_POSITION_WORLD) * 0.012);
	float angle = atan(plane.y, plane.x);
	float turn = angle / TAU + 0.5;
	float near = clamp(age, 0.0, 1.0);
	float closing = 1.0 - near;

	float rim = fx_stroke(reach - 1.0, 0.014) * step(reach, 1.1);
	float crossed = smoothstep(closing - 0.02, closing + 0.02, reach) * step(reach, 1.0);
	float closer = fx_stroke(reach - closing, 0.022) * step(reach, 1.0) * mix(0.7, 1.6, near);

	float drift = texture(noise_tex, plane * 0.3 + vec2(TIME * 0.02, -TIME * 0.015)).r;
	float veins = pow(max(1.0 - abs(texture(noise_tex, plane * 0.55 - vec2(TIME * 0.03, 0.0)).r - 0.5) * 2.0, 0.0), 4.0);
	float fill = (mix(0.035, 0.2, crossed) * (0.5 + drift) + veins * mix(0.03, 0.22, crossed)) * step(reach, 1.0);

	float band = rune(fract(turn + TIME * 0.012), (reach - 0.79) / 0.12);
	float bounds = fx_stroke(reach - 0.76, 0.006) + fx_stroke(reach - 0.94, 0.006);

	float figure = 0.0;

	if (look.x >= 3.0) {
		float sector = TAU / look.x;
		float spin = angle + TIME * 0.1;
		float first = reach * cos(mod(spin, sector) - sector * 0.5) / cos(sector * 0.5);
		float second = reach * cos(mod(spin + sector * 0.5, sector) - sector * 0.5) / cos(sector * 0.5);
		figure = (fx_stroke(first - 0.7, 0.01) * step(first, 0.75) + fx_stroke(second - 0.7, 0.01) * step(second, 0.75)) * 0.8
			+ fx_stroke(reach - 0.34, 0.008) * 0.8;
	}

	float arms = 0.0;

	if (look.y != 0.0) {
		float arm = fract((turn + reach * look.y - TIME * 0.22) * 3.0);
		arms = (1.0 - smoothstep(0.0, 0.2, abs(arm - 0.5))) * smoothstep(0.05, 0.3, reach) * (1.0 - smoothstep(0.6, 0.76, reach))
			* (0.4 + drift);
	}

	float pulse = 0.82 + 0.18 * sin(TIME * mix(5.0, 34.0, near * near));
	float strike = look.z * ((1.0 - smoothstep(0.0, 1.0, reach)) * 1.6 + rim * 1.5);
	float glow = ((rim * 1.3 + closer + band * 0.8 + bounds * 0.45 + figure + arms * 0.5) * mix(0.6, 1.25, near) * pulse + fill) * look.w
		+ strike;
	ALBEDO = tint.rgb * glow * inside * haze;
	ALPHA = clamp(tint.a * (0.35 + 0.65 * crossed) * step(reach, 1.0) * inside * haze * look.w, 0.0, 1.0);
}
