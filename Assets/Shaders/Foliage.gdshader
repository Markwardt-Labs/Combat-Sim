shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, alpha_to_coverage;

// Leaves, needles, blossoms and grass: pictures with holes on thin cards, seen from both sides, that lean and tremble in the wind, let light through and shine when wet.
#include "res://Assets/Shaders/Wind.gdshaderinc"

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap, repeat_disable;
uniform bool has_normal = false;
uniform vec3 tint : source_color = vec3(1.0);
uniform float cut = 0.33;
uniform float lean = 0.01;
uniform float flutter = 0.03;
uniform float rough = 0.55;
uniform float through = 0.3;
uniform float vary = 0.14;
uniform float reach = 0.0;
uniform float sharp = 1.0;
uniform float lift = 0.4;
global uniform float wetness;

varying float shade;

void vertex() {
	vec3 anchor = MODEL_MATRIX[3].xyz;
	shade = fract(sin(dot(anchor.xz, vec2(12.9898, 78.233))) * 43758.5453);
	if (reach > 0.0) {
		// Ground cover shrinks into the ground at the edge of where it is drawn, instead of popping.
		VERTEX *= 1.0 - smoothstep(reach * 0.72, reach, distance(CAMERA_POSITION_WORLD, anchor));
	}
	float away = clamp((length(VERTEX.xz) - 0.25) * 0.6, 0.0, 1.0);
	float beat = TIME * 3.4 + anchor.x + VERTEX.x * 1.9 + VERTEX.y * 2.3 + VERTEX.z * 1.6;
	float strength = clamp(length(wind), 0.0, 2.0);
	VERTEX += wind_lean(VERTEX, MODEL_MATRIX, lean);
	VERTEX += vec3(sin(beat * 0.83 + 1.3), sin(beat), cos(beat * 0.91)) * flutter * away * strength;
}

void fragment() {
	vec4 base = texture(albedo_tex, UV);
	// The holes are read from a sharper copy of the picture than the color is, or the leaves melt into blocks in the distance, and what the smaller copies lose of the thin parts is made up for by counting what is left for more.
	float level = clamp(textureQueryLod(albedo_tex, UV).x, 0.0, 6.0);
	float open = textureLod(albedo_tex, UV, max(level - sharp, 0.0)).a * (1.0 + level * 0.07);
	vec3 color = base.rgb * tint * mix(1.0 - vary, 1.0 + vary, shade);
	ALBEDO = color * mix(1.0, 0.82, wetness);
	ROUGHNESS = mix(rough, rough * 0.72, wetness);
	SPECULAR = 0.18;
	BACKLIGHT = color * through;
	// Both sides of a card share the normal it was given, which points out of the crown it belongs to. It is turned toward the sky as well, since the light of an overcast day reaches the underside of a crown through its gaps.
	vec3 out_of_crown = FRONT_FACING ? NORMAL : -NORMAL;
	NORMAL = normalize(mix(out_of_crown, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, lift));
	if (has_normal) {
		NORMAL_MAP = texture(normal_tex, UV).rgb;
	}
	// The edge is one pixel wide, which coverage then smooths.
	ALPHA = clamp((open - cut) / max(fwidth(open), 0.0001) + 0.5, 0.0, 1.0);
	ALPHA_SCISSOR_THRESHOLD = 0.04;
}
