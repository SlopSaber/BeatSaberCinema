using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace BeatSaberCinema.Patches
{
	[HarmonyPatch]
	[UsedImplicitly]
	// ReSharper disable once InconsistentNaming
	internal static class StandardLevelScenesTransitionSetupDataInit
	{
		private static IEnumerable<MethodBase> TargetMethods() =>
			AccessTools.GetDeclaredMethods(typeof(StandardLevelScenesTransitionSetupData))
				.Where(method => method.Name == nameof(StandardLevelScenesTransitionSetupData.Init)
					&& method.GetParameters().Any(parameter => parameter.Name == "overrideEnvironmentSettings"
						&& parameter.ParameterType == typeof(OverrideEnvironmentSettings)));

		[UsedImplicitly]
		private static void Prefix(
#if LEGATO_BEFORE_MULTIPLAYER
			BeatmapKey difficultyBeatmap, ref OverrideEnvironmentSettings overrideEnvironmentSettings) =>
			Apply(difficultyBeatmap.level, difficultyBeatmap, ref overrideEnvironmentSettings);
#elif BEAT_SABER_1_29_0
			BeatmapLevel previewBeatmapLevel, BeatmapKey difficultyBeatmap, ref OverrideEnvironmentSettings overrideEnvironmentSettings) =>
			Apply(previewBeatmapLevel, difficultyBeatmap, ref overrideEnvironmentSettings);
#else
			BeatmapLevel beatmapLevel, BeatmapKey beatmapKey, ref OverrideEnvironmentSettings overrideEnvironmentSettings) =>
			Apply(beatmapLevel, beatmapKey, ref overrideEnvironmentSettings);
#endif

		internal static void Apply(BeatmapLevel beatmapLevel, BeatmapKey beatmapKey, ref OverrideEnvironmentSettings overrideEnvironmentSettings)
		{
			//Wrap all of it in try/catch so an exception would not prevent the player from playing songs
			try
			{
				var playback = PlaybackController.Instance;
				if (playback == null) return;
				playback.SceneTransitionInitCalled();
				VideoMenu.Instance?.SetSelectedLevel(beatmapLevel);

				if (!SettingsStore.Instance.PluginEnabled || SettingsStore.Instance.ForceDisableEnvironmentOverrides)
				{
					Log.Info($"Cinema disabled: {!SettingsStore.Instance.PluginEnabled}, environment override force disabled: {SettingsStore.Instance.ForceDisableEnvironmentOverrides}");
					return;
				}

				var video = playback.VideoConfig;
				if (video == null || (!video.IsPlayable && video.forceEnvironmentModifications != true))
				{
					Log.Debug($"No video or not playable, DownloadState: {video?.DownloadState}");
					return;
				}

				if (video.environmentName != null)
				{
					var overrideSettings = GetOverrideEnvironmentSettingsFor(video.environmentName);
					if (overrideSettings != null)
					{
						overrideEnvironmentSettings = overrideSettings;
						Log.Debug($"Overriding environment to {video.environmentName} as configured");
						return;
					}
				}

				if (video.EnvironmentModified)
				{
					Log.Debug("Environment is modified, disabling environment override");
					overrideEnvironmentSettings = null!;
					return;
				}

				var overrideEnvironmentEnabled = SettingsStore.Instance.OverrideEnvironment;
				if (!overrideEnvironmentEnabled)
				{
					Log.Debug("Cinema's environment override disallowed by user");
					return;
				}

				var environmentWhitelist = new[]
				{
					"BigMirrorEnvironment",
					"OriginsEnvironment",
					"BTSEnvironment",
					"KDAEnvironment",
					"RocketEnvironment",
					"DragonsEnvironment",
					"Dragons2Environment",
					"LinkinParkEnvironment",
					"KaleidoscopeEnvironment",
					"GlassDesertEnvironment",
					"MonstercatEnvironment",
					"CrabRaveEnvironment",
					"SkrillexEnvironment",
					"WeaveEnvironment",
					"PyroEnvironment",
					"EDMEnvironment",
					"LizzoEnvironment",
				};

				var environmentName = Legato.BeatmapKeyExtensions.GetEnvironmentName(beatmapLevel, in beatmapKey);
				// Kind of ugly way to get the EnvironmentsListModel but it's either that or changing both patches.
				var customLevelLoader = (CustomLevelLoader)VideoLoader.BeatmapLevelsModel._customLevelLoader;
				var mapEnvironmentInfoSo = Legato.Rendering.EnvironmentAccess.FromLoader(customLevelLoader, environmentName);
				if (overrideEnvironmentSettings is { overrideEnvironments: true })
				{
					var overrideEnvironmentInfo = overrideEnvironmentSettings.GetOverrideEnvironmentInfoForType(mapEnvironmentInfoSo.environmentType);
					if (environmentWhitelist.Contains(overrideEnvironmentInfo.serializedName))
					{
						Log.Debug("Environment override by user is in whitelist, allowing override");
						return;
					}
				}

				if (environmentWhitelist.Contains(mapEnvironmentInfoSo.serializedName))
				{
					Log.Debug("Environment chosen by mapper is in whitelist");
					overrideEnvironmentSettings = null!;
					return;
				}

				var bigMirrorOverrideSettings = GetOverrideEnvironmentSettingsFor("BigMirrorEnvironment");
				if (bigMirrorOverrideSettings == null)
				{
					return;
				}

				overrideEnvironmentSettings = bigMirrorOverrideSettings;
				Log.Info("Overwriting environment to Big Mirror");
			}
			catch (Exception e)
			{
				Log.Warn(e);
			}
		}

		private static OverrideEnvironmentSettings? GetOverrideEnvironmentSettingsFor(string serializedName)
		{
			var environmentInfo = GetEnvironmentInfoFor(serializedName);
			if (environmentInfo == null)
			{
				Log.Error($"Could not find environment environment info for {serializedName}");
				return null;
			}

			var overrideSettings = new OverrideEnvironmentSettings {overrideEnvironments = true};
			overrideSettings.SetEnvironmentInfoForType(environmentInfo.environmentType, environmentInfo);
			return overrideSettings;
		}

		private static EnvironmentInfoSO? GetEnvironmentInfoFor(string serializedName)
		{
			return Legato.Unity.ObjectDiscovery.FindLoaded<EnvironmentInfoSO>().FirstOrDefault(x => x.serializedName == serializedName);
		}
	}

	[HarmonyPatch]
	[UsedImplicitly]
	// ReSharper disable once InconsistentNaming
	internal static class MissionLevelScenesTransitionSetupDataInit
	{
		private static IEnumerable<MethodBase> TargetMethods() =>
			AccessTools.GetDeclaredMethods(typeof(MissionLevelScenesTransitionSetupData))
				.Where(method => method.Name == nameof(MissionLevelScenesTransitionSetupData.Init));

		[UsedImplicitly]
		private static void Prefix(
#if LEGATO_BEFORE_MULTIPLAYER
			BeatmapKey difficultyBeatmap, ref OverrideEnvironmentSettings overrideEnvironmentSettings) =>
			StandardLevelScenesTransitionSetupDataInit.Apply(difficultyBeatmap.level, difficultyBeatmap, ref overrideEnvironmentSettings);
#elif BEAT_SABER_1_29_0
			BeatmapLevel previewBeatmapLevel, BeatmapKey difficultyBeatmap) => Prepare(previewBeatmapLevel, difficultyBeatmap);
#else
			BeatmapLevel beatmapLevel, BeatmapKey beatmapKey) => Prepare(beatmapLevel, beatmapKey);
#endif

#if !LEGATO_BEFORE_MULTIPLAYER
		private static void Prepare(BeatmapLevel beatmapLevel, BeatmapKey beatmapKey)
		{
			try
			{
				var overrideSettings = new OverrideEnvironmentSettings();
				StandardLevelScenesTransitionSetupDataInit.Apply(beatmapLevel, beatmapKey, ref overrideSettings);
			}
			catch (Exception e)
			{
				Log.Warn(e);
			}
		}
#endif
	}
}
