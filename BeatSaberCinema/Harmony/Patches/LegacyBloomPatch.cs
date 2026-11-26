#if LEGATO_BEFORE_MULTIPLAYER
using HarmonyLib;
using Legato.Rendering;
using UnityEngine;

namespace BeatSaberCinema.Patches
{
	[HarmonyPatch(typeof(BloomPrePassRendererSO), "RenderAllLights")]
	internal static class LegacyBloomPatch
	{
		private static void Postfix(Matrix4x4 viewMatrix, Matrix4x4 projectionMatrix) =>
			BloomMeshPass.RenderBeforeBlur(viewMatrix, projectionMatrix);
	}
}
#endif
