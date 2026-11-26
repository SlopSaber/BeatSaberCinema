using System;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

// ReSharper disable InconsistentNaming

namespace BeatSaberCinema.Patches
{
#if LEGATO_BEFORE_MULTIPLAYER
	[HarmonyPatch(typeof(SongPreviewPlayer), nameof(SongPreviewPlayer.CrossfadeTo), typeof(AudioClip), typeof(float), typeof(float), typeof(float))]
#else
	[HarmonyPatch(typeof(SongPreviewPlayer), nameof(SongPreviewPlayer.CrossfadeTo), typeof(AudioClip), typeof(float), typeof(float), typeof(float), typeof(bool), typeof(Action))]
#endif
	[UsedImplicitly]
	public class SongPreviewPatch
	{
		[UsedImplicitly]
#if LEGATO_BEFORE_MULTIPLAYER
		public static void Postfix(SongPreviewPlayer __instance, AudioClip audioClip, float startTime)
#else
		public static void Postfix(SongPreviewPlayer __instance, AudioClip audioClip, float startTime, bool isDefault)
#endif
		{
			try
			{
#if LEGATO_BEFORE_MULTIPLAYER
				SongPreviewPlayerController.SetFields(__instance._audioSources, __instance._channelsCount, __instance._activeChannel, audioClip, startTime, __instance._timeToDefaultAudioTransition, audioClip == __instance._defaultAudioClip);
#else
				SongPreviewPlayerController.SetFields(__instance._audioSourceControllers, __instance._channelsCount, __instance._activeChannel, audioClip, startTime, __instance._timeToDefaultAudioTransition, isDefault);
#endif
			}
			catch (Exception e)
			{
				Log.Error(e);
			}
		}
	}
}