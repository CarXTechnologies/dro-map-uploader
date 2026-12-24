using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Editor
{
	[CustomEditor(typeof(CaptureCamera))]
	public class CaptureCameraEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			DrawDefaultInspector();

			EditorGUILayout.Space(6);

			if (GUILayout.Button("Capture", GUILayout.Height(24)))
			{
				Capture((CaptureCamera)target);
			}
		}

		private static void Capture(CaptureCamera capture)
		{
			var texture2D = RenderCapture(capture);
			var filepath = EditorUtility.SaveFilePanel("Save Capture", Application.dataPath, "", "png");

			if (!string.IsNullOrEmpty(filepath))
			{
				File.WriteAllBytes(filepath, texture2D.EncodeToPNG());

				// Import settings apply only to a file inside the project; a file saved elsewhere is just written.
				var fullPath = Path.GetFullPath(filepath).Replace('\\', '/');
				var assetsPath = Path.GetFullPath(Application.dataPath).Replace('\\', '/') + "/";
				if (fullPath.StartsWith(assetsPath, System.StringComparison.OrdinalIgnoreCase))
				{
					var assetPath = "Assets/" + fullPath.Substring(assetsPath.Length);
					AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
					if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
					{
						importer.isReadable = true;
						importer.alphaIsTransparency = capture.ClipBackground;
						// Icon 636x358 and Preview 1920x1080 aren't powers of two: by default Unity scales them and the game shows them distorted.
						importer.npotScale = TextureImporterNPOTScale.None;
						importer.SaveAndReimport();
					}
				}
				else
				{
					Debug.Log($"Capture saved outside the project: {fullPath}. Copy it into Assets to use it as an icon, preview or minimap.");
				}
			}

			Object.DestroyImmediate(texture2D);
		}

		// The image the Capture button saves; the camera is left as it was
		private static Texture2D RenderCapture(CaptureCamera capture)
		{
			var camera = capture.GetComponent<Camera>();
			// Occlusion data is baked for the gameplay cameras, so it is off for the capture and restored afterwards.
			var lastUseOcclusionCulling = camera.useOcclusionCulling;
			camera.useOcclusionCulling = false;

			var inWidth = capture.Width * capture.Samples;
			var inHeight = capture.Height * capture.Samples;

			var lastRenderTarget = RenderTexture.active;
			var hdCameraData = camera.GetComponent<HDAdditionalCameraData>();
			var lastClearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
			var lastBackgroundColorHDR = Color.black;

			if (hdCameraData != null)
			{
				lastClearColorMode = hdCameraData.clearColorMode;
				lastBackgroundColorHDR = hdCameraData.backgroundColorHDR;
			}

			Texture2D texture2D;

			if (capture.ClipBackground && hdCameraData != null)
			{
				var lastCustomRenderingSettings = hdCameraData.customRenderingSettings;
				var lastCustomFrameSettings = hdCameraData.renderingPathCustomFrameSettings;
				var lastCustomFrameSettingsMask = hdCameraData.renderingPathCustomFrameSettingsOverrideMask;
				var lastAntialiasing = hdCameraData.antialiasing;

				// Taken before the frame settings change, so the exposure is the one the camera settles on as it is set up.
				var exposureLock = ExposureLock.Create(capture, camera, hdCameraData);

				// Tonemapping/bloom/vignette/color grading are non-linear w.r.t. the background color,
				// which breaks the black/white difference-matte math, so they're disabled for the two
				// capture passes. Exposure stays on - disabling it entirely skips HDR compression and blows
				// out highlights - but ExposureLock holds it at one value for both passes.
				var frameSettings = hdCameraData.renderingPathCustomFrameSettings;
				frameSettings.SetEnabled(FrameSettingsField.Postprocess, false);
				hdCameraData.renderingPathCustomFrameSettings = frameSettings;

				var overrideMask = hdCameraData.renderingPathCustomFrameSettingsOverrideMask;
				overrideMask.mask[(uint)FrameSettingsField.Postprocess] = true;
				hdCameraData.renderingPathCustomFrameSettingsOverrideMask = overrideMask;

				hdCameraData.customRenderingSettings = true;
				// TAA history from the previous pass would otherwise bleed into the next background pass.
				hdCameraData.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;

				try
				{
					var onBlack = RenderWithBackground(capture, camera, hdCameraData, Color.black, inWidth, inHeight);
					var onWhite = RenderWithBackground(capture, camera, hdCameraData, Color.white, inWidth, inHeight);
					texture2D = ComposeTransparent(onBlack, onWhite);
					Object.DestroyImmediate(onBlack);
					Object.DestroyImmediate(onWhite);
				}
				finally
				{
					exposureLock?.Dispose();
				}

				hdCameraData.customRenderingSettings = lastCustomRenderingSettings;
				hdCameraData.renderingPathCustomFrameSettings = lastCustomFrameSettings;
				hdCameraData.renderingPathCustomFrameSettingsOverrideMask = lastCustomFrameSettingsMask;
				hdCameraData.antialiasing = lastAntialiasing;
			}
			else
			{
				// Without Clip Background the camera keeps its own Background Type, so a Sky camera captures the sky.
				texture2D = RenderWithBackground(capture, camera, hdCameraData, null, inWidth, inHeight);
			}

			RenderTexture.active = lastRenderTarget;
			camera.targetTexture = null;
			camera.useOcclusionCulling = lastUseOcclusionCulling;

			if (hdCameraData != null)
			{
				hdCameraData.clearColorMode = lastClearColorMode;
				hdCameraData.backgroundColorHDR = lastBackgroundColorHDR;
			}

			return texture2D;
		}

		private static Texture2D RenderWithBackground(CaptureCamera capture, Camera camera,
			HDAdditionalCameraData hdCameraData, Color? background, int inWidth, int inHeight)
		{
			if (hdCameraData != null && background.HasValue)
			{
				hdCameraData.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
				hdCameraData.backgroundColorHDR = background.Value;
			}

			camera.targetTexture = RenderTexture.GetTemporary(inWidth, inHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

			camera.Render();
			RenderTexture.active = FilteredDownscale(camera.targetTexture, capture.Width, capture.Height);

			var texture2D = new Texture2D(capture.Width, capture.Height, TextureFormat.RGBA32, false, false);
			texture2D.ReadPixels(new Rect(0, 0, capture.Width, capture.Height), 0, 0);
			texture2D.Apply();

			RenderTexture.active.Release();
			camera.targetTexture = null;

			return texture2D;
		}

		private static Texture2D ComposeTransparent(Texture2D onBlack, Texture2D onWhite)
		{
			var width = onBlack.width;
			var height = onBlack.height;

			var blackPixels = onBlack.GetPixels();
			var whitePixels = onWhite.GetPixels();
			var result = new Color[blackPixels.Length];

			for (var i = 0; i < result.Length; i++)
			{
				var black = blackPixels[i];
				var white = whitePixels[i];

				var alpha = 1f - ((white.r - black.r) + (white.g - black.g) + (white.b - black.b)) / 3f;
				alpha = Mathf.Clamp01(alpha);

				var color = alpha > 0.05f ? black / alpha : (black + white) * 0.5f;
				result[i] = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), alpha);
			}

			var texture2D = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
			texture2D.SetPixels(result);
			texture2D.Apply();

			return texture2D;
		}

		private static RenderTexture FilteredDownscale(RenderTexture source,
			int width,
			int height)
		{
			RenderTexture activeRT = RenderTexture.active;

			int w = source.width / 2;
			int h = source.height / 2;

			if (w < width || h < height)
			{
				w = width;
				h = height;
			}

			var temp1 = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(source, temp1);
			source.Release();

			while (w > width && h > height)
			{
				w /= 2;
				h /= 2;

				if (w < width || h < height)
				{
					w = width;
					h = height;
				}

				RenderTexture temp2 = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
				Graphics.Blit(temp1, temp2);

				(temp1, temp2) = (temp2, temp1);
				RenderTexture.ReleaseTemporary(temp2);
			}

			RenderTexture.active = activeRT;

			return temp1;
		}

		// Automatic exposure meters each frame from the frame before it, so the black pass and the white pass came out
		// at different exposures, and the difference matte read that change in brightness as transparency: a whole map
		// at alpha ~0.85. The exposure the camera settles on is read back and held by a temporary global volume.
		private sealed class ExposureLock : System.IDisposable
		{
			// With materials not animated, as in the editor outside Play mode, HDRP adapts at once from the previous frame
			private const int SettleRenders = 3;
			private const float LockPriority = 1000000f;

			// HDRP 17 has no public accessor for the exposure a camera uses
			private static readonly MethodInfo s_getExposureTexture = typeof(HDRenderPipeline).GetMethod(
				"GetExposureTexture", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(HDCamera) }, null);

			private GameObject m_volumeObject;
			private VolumeProfile m_profile;

			public static ExposureLock Create(CaptureCamera capture, Camera camera, HDAdditionalCameraData hdCameraData)
			{
				var layer = LowestLayer(hdCameraData.volumeLayerMask);

				if (layer < 0)
				{
					// No volume reaches this camera, so its exposure doesn't adapt to the scene either
					return null;
				}

				if (!TryReadSettledEv100(capture, camera, out var ev100))
				{
					Debug.LogWarning("Capture: could not read the camera exposure, so it is not held for Clip Background. " +
						"With automatic exposure the image can come out partly transparent: set Exposure to Fixed in the scene's volume.");
					return null;
				}

				var exposureLock = new ExposureLock
				{
					m_volumeObject = new GameObject("CaptureExposureLock") { hideFlags = HideFlags.HideAndDontSave, layer = layer },
					m_profile = ScriptableObject.CreateInstance<VolumeProfile>(),
				};

				exposureLock.m_profile.hideFlags = HideFlags.HideAndDontSave;
				var exposure = exposureLock.m_profile.Add<Exposure>();
				exposure.mode.Override(ExposureMode.Fixed);
				exposure.fixedExposure.Override(ev100);
				// The value read back already includes the compensation, and Fixed mode would apply it again
				exposure.compensation.Override(0f);

				var volume = exposureLock.m_volumeObject.AddComponent<Volume>();
				volume.isGlobal = true;
				volume.priority = LockPriority;
				volume.sharedProfile = exposureLock.m_profile;

				return exposureLock;
			}

			public void Dispose()
			{
				Object.DestroyImmediate(m_volumeObject);
				Object.DestroyImmediate(m_profile);
			}

			private static bool TryReadSettledEv100(CaptureCamera capture, Camera camera, out float ev100)
			{
				ev100 = 0f;

				if (s_getExposureTexture == null || !(RenderPipelineManager.currentPipeline is HDRenderPipeline pipeline))
				{
					return false;
				}

				var lastTarget = camera.targetTexture;
				var target = RenderTexture.GetTemporary(capture.Width, capture.Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
				camera.targetTexture = target;

				for (var i = 0; i < SettleRenders; i++)
				{
					camera.Render();
				}

				camera.targetTexture = lastTarget;
				RenderTexture.ReleaseTemporary(target);

				if (!(s_getExposureTexture.Invoke(pipeline, new object[] { HDCamera.GetOrCreate(camera) }) is RTHandle exposureTexture) ||
					exposureTexture.rt == null)
				{
					return false;
				}

				// A 1x1 texture: the exposure multiplier, then EV100
				var request = AsyncGPUReadback.Request(exposureTexture.rt);
				request.WaitForCompletion();

				if (request.hasError)
				{
					return false;
				}

				var multiplier = request.GetData<float>()[0];

				if (!(multiplier > 0f) || float.IsInfinity(multiplier))
				{
					return false;
				}

				ev100 = ColorUtils.ConvertExposureToEV100(multiplier);
				return true;
			}

			private static int LowestLayer(LayerMask mask)
			{
				for (var layer = 0; layer < 32; layer++)
				{
					if ((mask.value & (1 << layer)) != 0)
					{
						return layer;
					}
				}

				return -1;
			}
		}
	}
}
