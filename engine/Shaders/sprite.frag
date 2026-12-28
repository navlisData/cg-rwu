#version 330 core

out vec4 outputColor;

in vec2 texCoord;
flat in vec4 overrideColor;
flat in float blendFactor;

uniform sampler2D texture0;
uniform float uAlphaCutoff;

void main()
{
    vec4 texColor = texture(texture0, texCoord);
    if (texColor.a <= uAlphaCutoff)
    {
        discard;
    }

    outputColor = vec4(mix(texColor.rgb, overrideColor.rgb, blendFactor), texColor.a * overrideColor.a);
}
