#version 330 core

out vec4 outputColor;

in vec2 texCoord;
in vec3 shadowPosition;
flat in vec4 overrideColor;
flat in float blendFactor;

uniform sampler2D texture0;
uniform float uAlphaCutoff;
uniform sampler2D uShadowMap;
uniform float uShadowBias;
uniform float uShadowStrength;

void main()
{
    vec4 texColor = texture(texture0, texCoord);
    if (texColor.a <= uAlphaCutoff)
    {
        discard;
    }

    outputColor = vec4(mix(texColor.rgb, overrideColor.rgb, blendFactor), texColor.a * overrideColor.a);

    if (uShadowStrength > 0.0 && texture(uShadowMap, shadowPosition.xy).r + uShadowBias < shadowPosition.z)
    {
        outputColor.rgb *= 1.0 - uShadowStrength;
    }
}
