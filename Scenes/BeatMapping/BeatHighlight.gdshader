shader_type canvas_item;

uniform sampler2D gradient : repeat_disable;
uniform float maxAlpha = 0.5f;

float GaussianApproximation(float x) {
	return 2.0*x*x*x - 3.0*x*x + 1.0;
}

void fragment() {
	float x = abs(UV.x * 2.0 - 1.0);
	COLOR.rgb = texture(gradient, vec2(GaussianApproximation(x), 0.0)).rgb;
	COLOR.a = GaussianApproximation(x*x);
}
