Shader "Monster Mayhem/Atmosphere Sky"
{
    Properties
    {
        _Cycle ("Day and Night Phase", Range(0, 1)) = 0
        _LevelStyle ("Level Atmosphere", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Cycle;
            float _LevelStyle;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
#if defined(UNITY_REVERSED_Z)
                output.position.z = 0.0;
#else
                output.position.z = output.position.w;
#endif
                output.direction = input.vertex.xyz;
                return output;
            }

            float hash21(float2 uv)
            {
                return frac(sin(dot(uv, float2(127.1, 311.7))) * 43758.5453);
            }

            float noise21(float2 uv)
            {
                float2 cell = floor(uv);
                float2 local = frac(uv);
                float2 curve = local * local * (3.0 - 2.0 * local);
                float a = hash21(cell);
                float b = hash21(cell + float2(1.0, 0.0));
                float c = hash21(cell + float2(0.0, 1.0));
                float d = hash21(cell + float2(1.0, 1.0));
                return lerp(lerp(a, b, curve.x), lerp(c, d, curve.x), curve.y);
            }

            float clouds(float2 uv)
            {
                float value = 0.0;
                float amplitude = 0.55;
                for (int octave = 0; octave < 4; octave++)
                {
                    value += noise21(uv) * amplitude;
                    uv = uv * 2.03 + float2(11.7, 4.3);
                    amplitude *= 0.5;
                }
                return value;
            }

            void palette(float phase, out float3 top, out float3 horizon, out float3 farMountain, out float3 nearMountain)
            {
                float3 dawnTop = float3(0.30, 0.46, 0.78);
                float3 dayTop = float3(0.10, 0.48, 0.91);
                float3 sunsetTop = float3(0.25, 0.17, 0.48);
                float3 nightTop = float3(0.018, 0.030, 0.115);
                float3 dawnHorizon = float3(1.0, 0.63, 0.39);
                float3 dayHorizon = float3(0.52, 0.81, 0.98);
                float3 sunsetHorizon = float3(1.0, 0.38, 0.21);
                float3 nightHorizon = float3(0.12, 0.11, 0.25);
                float3 dawnFar = float3(0.31, 0.39, 0.51);
                float3 dayFar = float3(0.27, 0.55, 0.56);
                float3 sunsetFar = float3(0.39, 0.23, 0.43);
                float3 nightFar = float3(0.055, 0.09, 0.20);
                float3 dawnNear = float3(0.16, 0.27, 0.35);
                float3 dayNear = float3(0.10, 0.36, 0.35);
                float3 sunsetNear = float3(0.25, 0.13, 0.31);
                float3 nightNear = float3(0.027, 0.048, 0.12);

                if (_LevelStyle > 2.5)
                {
                    dawnTop = float3(0.18, 0.28, 0.55);
                    dayTop = float3(0.12, 0.34, 0.66);
                    sunsetTop = float3(0.17, 0.10, 0.36);
                    nightTop = float3(0.006, 0.012, 0.07);
                    dawnHorizon = float3(0.8, 0.55, 0.5);
                    dayHorizon = float3(0.37, 0.57, 0.78);
                    sunsetHorizon = float3(0.78, 0.3, 0.32);
                    nightHorizon = float3(0.04, 0.07, 0.19);
                    dawnFar = float3(0.19, 0.23, 0.40);
                    dayFar = float3(0.19, 0.34, 0.47);
                    sunsetFar = float3(0.26, 0.17, 0.38);
                    nightFar = float3(0.035, 0.055, 0.15);
                    dawnNear = float3(0.09, 0.15, 0.29);
                    dayNear = float3(0.085, 0.20, 0.33);
                    sunsetNear = float3(0.13, 0.09, 0.28);
                    nightNear = float3(0.015, 0.024, 0.085);
                }
                else if (_LevelStyle > 1.5)
                {
                    dawnTop = float3(0.38, 0.36, 0.72);
                    dayTop = float3(0.22, 0.43, 0.78);
                    sunsetTop = float3(0.27, 0.12, 0.42);
                    nightTop = float3(0.022, 0.025, 0.10);
                    dawnHorizon = float3(1.0, 0.57, 0.42);
                    dayHorizon = float3(0.71, 0.75, 0.91);
                    sunsetHorizon = float3(1.0, 0.34, 0.17);
                    nightHorizon = float3(0.14, 0.08, 0.23);
                    dawnFar = float3(0.36, 0.29, 0.52);
                    dayFar = float3(0.32, 0.38, 0.58);
                    sunsetFar = float3(0.42, 0.21, 0.42);
                    nightFar = float3(0.065, 0.055, 0.16);
                    dawnNear = float3(0.22, 0.17, 0.38);
                    dayNear = float3(0.19, 0.25, 0.43);
                    sunsetNear = float3(0.28, 0.12, 0.34);
                    nightNear = float3(0.035, 0.03, 0.10);
                }

                if (phase < 0.22)
                {
                    float blend = smoothstep(0.0, 0.22, phase);
                    top = lerp(dawnTop, dayTop, blend);
                    horizon = lerp(dawnHorizon, dayHorizon, blend);
                    farMountain = lerp(dawnFar, dayFar, blend);
                    nearMountain = lerp(dawnNear, dayNear, blend);
                }
                else if (phase < 0.54)
                {
                    float blend = smoothstep(0.22, 0.54, phase);
                    top = lerp(dayTop, sunsetTop, blend);
                    horizon = lerp(dayHorizon, sunsetHorizon, blend);
                    farMountain = lerp(dayFar, sunsetFar, blend);
                    nearMountain = lerp(dayNear, sunsetNear, blend);
                }
                else if (phase < 0.82)
                {
                    float blend = smoothstep(0.54, 0.82, phase);
                    top = lerp(sunsetTop, nightTop, blend);
                    horizon = lerp(sunsetHorizon, nightHorizon, blend);
                    farMountain = lerp(sunsetFar, nightFar, blend);
                    nearMountain = lerp(sunsetNear, nightNear, blend);
                }
                else if (phase < 0.90)
                {
                    top = nightTop;
                    horizon = nightHorizon;
                    farMountain = nightFar;
                    nearMountain = nightNear;
                }
                else
                {
                    float blend = smoothstep(0.90, 1.0, phase);
                    top = lerp(nightTop, dawnTop, blend);
                    horizon = lerp(nightHorizon, dawnHorizon, blend);
                    farMountain = lerp(nightFar, dawnFar, blend);
                    nearMountain = lerp(nightNear, dawnNear, blend);
                }
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float phase = saturate(_Cycle);
                float3 topColor;
                float3 horizonColor;
                float3 farMountainColor;
                float3 nearMountainColor;
                palette(phase, topColor, horizonColor, farMountainColor, nearMountainColor);

                float height = saturate((direction.y + 0.46) / 1.35);
                float3 skyColor = lerp(horizonColor, topColor, pow(height, 0.72));
                float azimuth = atan2(direction.x, direction.z);
                float ridgeNoise = noise21(float2(azimuth * 11.0 + 4.6, 3.7));
                float ridge = -0.51 + ridgeNoise * 0.14 + sin(azimuth * 3.1 + 1.4) * 0.025;
                float nearRidge = ridge - 0.15 - noise21(float2(azimuth * 5.4 + 12.0, 7.1)) * 0.07;
                float farMask = 1.0 - smoothstep(ridge - 0.025, ridge + 0.025, direction.y);
                float nearMask = 1.0 - smoothstep(nearRidge - 0.02, nearRidge + 0.02, direction.y);
                skyColor = lerp(skyColor, farMountainColor, farMask);
                skyColor = lerp(skyColor, nearMountainColor, nearMask * 0.92);

                float2 cloudPlane = direction.xz / max(0.28, direction.z + 0.68);
                float cloudField = clouds(cloudPlane * float2(3.2, 5.2) + float2(_Time.y * 0.012, 0.0));
                float cloudBand = smoothstep(ridge + 0.015, ridge + 0.23, direction.y) *
                                  (1.0 - smoothstep(0.30, 0.66, direction.y));
                float cloudCoverage = smoothstep(0.49, 0.72, cloudField) * cloudBand;
                float sunsetCloud = smoothstep(0.34, 0.54, phase) * (1.0 - smoothstep(0.62, 0.76, phase));
                float dawnCloud = max(1.0 - smoothstep(0.0, 0.18, phase), smoothstep(0.88, 1.0, phase));
                float warmCloud = saturate(max(sunsetCloud, dawnCloud));
                float3 cloudColor = lerp(float3(0.92, 0.97, 1.0), float3(1.0, 0.57, 0.39), warmCloud * 0.82);
                float night = smoothstep(0.56, 0.81, phase) * (1.0 - smoothstep(0.88, 0.995, phase));
                cloudColor = lerp(cloudColor, float3(0.18, 0.22, 0.38), night);
                skyColor = lerp(skyColor, cloudColor, cloudCoverage * 0.88);

                float cycleAngle = phase * 6.28318;
                float sunElevation = -0.30 + sin(cycleAngle) * 0.48;
                float sunAzimuth = -0.48 * cos(cycleAngle);
                float3 sunDirection = normalize(float3(sunAzimuth, sunElevation, 1.0));
                float sunDot = dot(direction, sunDirection);
                float sunrise = smoothstep(0.89, 0.99, phase);
                float sunVisibility = saturate((1.0 - smoothstep(0.54, 0.68, phase)) + sunrise);
                float sunDisk = smoothstep(0.99865, 0.99955, sunDot) * sunVisibility;
                float sunGlow = exp((sunDot - 1.0) * 38.0) * sunVisibility * 0.48;
                float3 warmSun = float3(1.0, 0.73, 0.34);
                skyColor += warmSun * (sunDisk * 1.25 + sunGlow);

                float2 starUv = float2(atan2(direction.x, direction.z) * 0.15915 + 0.5,
                                       asin(clamp(direction.y, -1.0, 1.0)) * 0.31831 + 0.5);
                float2 starCell = floor(starUv * float2(118.0, 58.0));
                float2 starLocal = frac(starUv * float2(118.0, 58.0));
                float starSeed = hash21(starCell);
                float2 starCenter = float2(hash21(starCell + 4.7), hash21(starCell + 9.2));
                float starSize = lerp(0.065, 0.19, hash21(starCell + 15.8));
                float starShape = (1.0 - smoothstep(starSize, starSize * 1.8, length(starLocal - starCenter))) * step(0.985, starSeed);
                float twinkle = 0.72 + 0.28 * sin(_Time.y * (1.8 + starSeed * 3.5) + starSeed * 50.0);
                float starMask = (1.0 - farMask) * (1.0 - nearMask);
                skyColor += float3(0.82, 0.93, 1.0) * starShape * twinkle * night * starMask * 1.25;

                float moonDot = dot(direction, normalize(float3(0.28, -0.40, 0.87)));
                float moonVisible = night;
                float moonDisk = smoothstep(0.9978, 0.99935, moonDot) * moonVisible;
                float moonShadow = smoothstep(0.9987, 0.99955,
                    dot(direction, normalize(float3(0.32, -0.35, 0.88)))) * moonVisible;
                float moonGlow = exp((moonDot - 1.0) * 58.0) * moonVisible * 0.3;
                skyColor = lerp(skyColor, float3(0.72, 0.86, 1.0), moonDisk);
                skyColor = lerp(skyColor, float3(0.18, 0.24, 0.43), moonShadow * (1.0 - moonDisk) * 0.9);
                skyColor += float3(0.31, 0.48, 0.88) * moonGlow;

                return fixed4(saturate(skyColor), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
