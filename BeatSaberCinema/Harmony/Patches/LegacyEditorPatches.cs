#if LEGATO_BEFORE_MULTIPLAYER
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BeatmapEditor;
using HarmonyLib;
using UnityEngine;

namespace BeatSaberCinema.Patches
{
	[HarmonyPatch(typeof(EditorStandardLevelProjectSO))]
	internal static class LegacyEditorProjectPatches
	{
		[HarmonyPrefix]
		[HarmonyPatch(nameof(EditorStandardLevelProjectSO.OpenProjectCoroutine))]
		private static void OpenProject(string projectDirectoryPath, ref Action<string> finishCallback)
		{
			var finish = finishCallback;
			finishCallback = error =>
			{
				finish?.Invoke(error);
				if (error == null) Events.SetSelectedEditorProject(projectDirectoryPath);
			};
		}

		[HarmonyPrefix]
		[HarmonyPatch(nameof(EditorStandardLevelProjectSO.SaveProjectCoroutine))]
		private static void SaveProject(string projectDirectoryPath, ref Action<bool, string> finishCallback)
		{
			var finish = finishCallback;
			finishCallback = (saved, message) =>
			{
				finish?.Invoke(saved, message);
				if (saved) Events.SetSelectedEditorProject(projectDirectoryPath);
			};
		}

		[HarmonyPostfix]
		[HarmonyPatch(nameof(EditorStandardLevelProjectSO.InitNewProject))]
		private static void NewProject() => Events.SetSelectedLevel(null);
	}

	[HarmonyPatch]
	internal static class LegacyEditorPlayPatch
	{
		private static IEnumerable<MethodBase> TargetMethods() =>
			AccessTools.GetDeclaredMethods(typeof(BeatmapEditorSongController))
				.Where(method => method.Name == nameof(BeatmapEditorSongController.PlaySong));

		private static void Postfix(BeatmapEditorSongController __instance) =>
			PlaybackController.Instance?.StartEditorPlayback(__instance._audioSource);
	}

	[HarmonyPatch]
	internal static class LegacyEditorStopPatch
	{
		private static IEnumerable<MethodBase> TargetMethods() =>
			AccessTools.GetDeclaredMethods(typeof(BeatmapEditorSongController)).Where(method => method.Name is
				nameof(BeatmapEditorSongController.PauseSong) or nameof(BeatmapEditorSongController.StopSong) or
				nameof(BeatmapEditorSongController.RewindSong) or nameof(BeatmapEditorSongController.GoToSongEnd));

		private static void Postfix(BeatmapEditorSongController __instance)
		{
			var playback = PlaybackController.Instance;
			if (playback == null || playback.VideoConfig == null) return;
			playback.PauseVideo();
			if (playback.VideoPlayer.IsPrepared)
				playback.ResyncVideo(Mathf.Max(0, __instance._audioSource.time));
		}
	}
}
#endif
